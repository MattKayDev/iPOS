using System.Text.Json;
using iPOS.Shared.Enums;
using iPOS.Shared.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Supabase;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace iPOS.PrintAgent;

[Table("orders")]
public class PrintOrderRecord : BaseModel
{
    [PrimaryKey("id", false)] public Guid Id { get; set; }
    [Column("restaurant_id")] public Guid? RestaurantId { get; set; }
    [Column("order_number")] public int OrderNumber { get; set; }
    [Column("fulfillment_type")] public string FulfillmentType { get; set; } = "collection";
    [Column("status")] public string Status { get; set; } = "pending";
    [Column("payment_method")] public string PaymentMethod { get; set; } = "cash";
    [Column("payment_status")] public string PaymentStatus { get; set; } = "unpaid";
    [Column("customer_name")] public string? CustomerName { get; set; }
    [Column("customer_phone")] public string? CustomerPhone { get; set; }
    [Column("delivery_address")] public string? DeliveryAddress { get; set; }
    [Column("delivery_postcode")] public string? DeliveryPostcode { get; set; }
    [Column("subtotal")] public decimal Subtotal { get; set; }
    [Column("delivery_fee")] public decimal DeliveryFee { get; set; }
    [Column("discount_amount")] public decimal DiscountAmount { get; set; }
    [Column("total")] public decimal Total { get; set; }
    [Column("notes")] public string? Notes { get; set; }
    [Column("printed")] public bool Printed { get; set; }
    [Column("created_at")] public DateTimeOffset CreatedAt { get; set; }
}

[Table("order_items")]
public class PrintOrderItemRecord : BaseModel
{
    [PrimaryKey("id", false)] public Guid Id { get; set; }
    [Column("order_id")] public Guid OrderId { get; set; }
    [Column("item_name_snapshot")] public string ItemNameSnapshot { get; set; } = string.Empty;
    [Column("quantity")] public int Quantity { get; set; }
    [Column("unit_price")] public decimal UnitPrice { get; set; }
    [Column("selected_modifiers")] public object? SelectedModifiers { get; set; }
    [Column("line_total")] public decimal LineTotal { get; set; }
}

public sealed class PrintWorker : BackgroundService
{
    private readonly IConfiguration _config;
    private readonly PrinterSettings _printerSettings;
    private readonly EscPosPrinterService _printerService;
    private readonly ILogger<PrintWorker> _logger;
    private readonly SemaphoreSlim _printLock = new(1, 1);

    public PrintWorker(
        IConfiguration config,
        PrinterSettings printerSettings,
        EscPosPrinterService printerService,
        ILogger<PrintWorker> logger)
    {
        _config = config;
        _printerSettings = printerSettings;
        _printerService = printerService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var url = _config["Supabase:Url"];
        var key = _config["Supabase:ServiceRoleKey"];

        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(key))
        {
            _logger.LogWarning("Supabase:Url or Supabase:ServiceRoleKey is not configured. Running sample dry-run test print and standing by.");
            await _printerService.PrintOrderAsync(new Order
            {
                OrderNumber = 1001,
                FulfillmentType = FulfillmentType.Collection,
                PaymentMethod = PaymentMethod.Cash,
                PaymentStatus = PaymentStatus.Paid,
                CustomerName = "Test Print",
                Subtotal = 10.50m,
                Total = 10.50m,
                Items = [new OrderItem { ItemNameSnapshot = "Pepperoni Feast", Quantity = 1, UnitPrice = 10.50m, LineTotal = 10.50m }]
            }, stoppingToken);
            await Task.Delay(Timeout.Infinite, stoppingToken);
            return;
        }

        var supabase = new Supabase.Client(url, key, new SupabaseOptions
        {
            AutoRefreshToken = false,
            AutoConnectRealtime = true
        });
        await supabase.InitializeAsync();
        _logger.LogInformation("Connected to Supabase Realtime. Listening for unprinted pending orders...");

        await supabase.From<PrintOrderRecord>().On(
            Supabase.Realtime.PostgresChanges.PostgresChangesOptions.ListenType.All,
            async (_, change) =>
            {
                var rec = change.Model<PrintOrderRecord>();
                if (rec is not null && rec.Status == "pending" && !rec.Printed && MatchesRestaurantFilter(rec))
                {
                    await ProcessOrderAsync(supabase, rec, stoppingToken);
                }
            });

        // Safety-net polling loop in case a realtime event was missed while offline
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(3, _printerSettings.PollIntervalSeconds)));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var pending = await supabase.From<PrintOrderRecord>()
                    .Where(o => o.Status == "pending" && o.Printed == false)
                    .Get();

                foreach (var rec in pending.Models.Where(MatchesRestaurantFilter))
                {
                    await ProcessOrderAsync(supabase, rec, stoppingToken);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Error polling unprinted orders.");
            }

            await timer.WaitForNextTickAsync(stoppingToken);
        }
    }

    private bool MatchesRestaurantFilter(PrintOrderRecord rec)
    {
        if (string.IsNullOrWhiteSpace(_printerSettings.RestaurantId)) return true;
        return Guid.TryParse(_printerSettings.RestaurantId, out var targetId) && rec.RestaurantId == targetId;
    }

    private async Task ProcessOrderAsync(Supabase.Client supabase, PrintOrderRecord rec, CancellationToken ct)
    {
        await _printLock.WaitAsync(ct);
        try
        {
            var itemsResp = await supabase.From<PrintOrderItemRecord>()
                .Where(i => i.OrderId == rec.Id)
                .Get();

            var order = new Order
            {
                Id = rec.Id,
                OrderNumber = rec.OrderNumber,
                FulfillmentType = EnumDbExtensions.ParseFulfillmentType(rec.FulfillmentType),
                Status = EnumDbExtensions.ParseOrderStatus(rec.Status),
                PaymentMethod = EnumDbExtensions.ParsePaymentMethod(rec.PaymentMethod),
                PaymentStatus = EnumDbExtensions.ParsePaymentStatus(rec.PaymentStatus),
                CustomerName = rec.CustomerName,
                CustomerPhone = rec.CustomerPhone,
                DeliveryAddress = rec.DeliveryAddress,
                DeliveryPostcode = rec.DeliveryPostcode,
                Subtotal = rec.Subtotal,
                DeliveryFee = rec.DeliveryFee,
                DiscountAmount = rec.DiscountAmount,
                Total = rec.Total,
                Notes = rec.Notes,
                Printed = rec.Printed,
                CreatedAt = rec.CreatedAt,
                Items = itemsResp.Models.Select(i => new OrderItem
                {
                    Id = i.Id,
                    OrderId = i.OrderId,
                    ItemNameSnapshot = i.ItemNameSnapshot,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    LineTotal = i.LineTotal,
                    SelectedModifiers = ParseModifiers(i.SelectedModifiers)
                }).ToList()
            };

            await _printerService.PrintOrderAsync(order, ct);

            await supabase.From<PrintOrderRecord>()
                .Where(o => o.Id == rec.Id)
                .Set(o => o.Printed, true)
                .Update();

            _logger.LogInformation("Printed Order #{OrderNumber} and marked printed=true.", order.OrderNumber);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to print Order #{OrderNumber}.", rec.OrderNumber);
        }
        finally
        {
            _printLock.Release();
        }
    }

    private static List<SelectedModifier> ParseModifiers(object? raw)
    {
        if (raw is null) return new List<SelectedModifier>();
        try
        {
            var json = raw is string s ? s : JsonSerializer.Serialize(raw);
            return JsonSerializer.Deserialize<List<SelectedModifier>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new List<SelectedModifier>();
        }
        catch
        {
            return new List<SelectedModifier>();
        }
    }
}

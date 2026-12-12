using System.Net.Sockets;
using System.Text;
using ESCPOS_NET.Emitters;
using ESCPOS_NET.Utilities;
using iPOS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace iPOS.PrintAgent;

public sealed class PrinterSettings
{
    public string Mode { get; set; } = "Console"; // "Network" or "Console"
    public string? RestaurantId { get; set; } // Optional: scope thermal printer to a single restaurant tenant
    public string IpAddress { get; set; } = "192.168.1.200";
    public int Port { get; set; } = 9100;
    public bool PrintKitchenDocket { get; set; } = true;
    public bool PrintCustomerReceipt { get; set; } = true;
    public int PollIntervalSeconds { get; set; } = 10;
}

public sealed class EscPosPrinterService
{
    private readonly PrinterSettings _printer;
    private readonly StoreConfig _store;
    private readonly ILogger<EscPosPrinterService> _logger;
    private readonly EPSON _e = new();

    public EscPosPrinterService(PrinterSettings printer, StoreConfig store, ILogger<EscPosPrinterService> logger)
    {
        _printer = printer;
        _store = store;
        _logger = logger;
    }

    public async Task PrintOrderAsync(Order order, CancellationToken ct)
    {
        if (_printer.PrintKitchenDocket)
        {
            var docketBytes = BuildKitchenDocketBytes(order);
            await SendToPrinterAsync(docketBytes, BuildPlainPreview("KITCHEN DOCKET", order), ct);
        }

        if (_printer.PrintCustomerReceipt)
        {
            var receiptBytes = BuildCustomerReceiptBytes(order);
            await SendToPrinterAsync(receiptBytes, BuildPlainPreview("CUSTOMER RECEIPT", order), ct);
        }
    }

    private byte[] BuildKitchenDocketBytes(Order order)
    {
        var chunks = new List<byte[]>
        {
            _e.CenterAlign(),
            _e.SetStyles(PrintStyle.DoubleHeight | PrintStyle.DoubleWidth | PrintStyle.Bold),
            _e.PrintLine($"*** ORDER #{order.OrderNumber} ***"),
            _e.SetStyles(PrintStyle.Bold),
            _e.PrintLine($"{order.FulfillmentType.ToString().ToUpperInvariant()} | {order.CreatedAt.ToLocalTime():HH:mm:ss}"),
            _e.SetStyles(PrintStyle.None),
            _e.LeftAlign(),
            _e.PrintLine("--------------------------------")
        };

        foreach (var item in order.Items)
        {
            chunks.Add(_e.SetStyles(PrintStyle.DoubleHeight | PrintStyle.Bold));
            chunks.Add(_e.PrintLine($"{item.Quantity}x {item.ItemNameSnapshot}"));
            chunks.Add(_e.SetStyles(PrintStyle.None));

            foreach (var mod in item.SelectedModifiers)
            {
                chunks.Add(_e.PrintLine($"   + {mod.OptionName}"));
            }
        }

        if (!string.IsNullOrWhiteSpace(order.Notes))
        {
            chunks.Add(_e.PrintLine("--------------------------------"));
            chunks.Add(_e.SetStyles(PrintStyle.Bold));
            chunks.Add(_e.PrintLine($"NOTES: {order.Notes}"));
            chunks.Add(_e.SetStyles(PrintStyle.None));
        }

        chunks.Add(_e.FeedLines(3));
        chunks.Add(_e.FullCutAfterFeed(2));

        return ByteSplicer.Combine(chunks.ToArray());
    }

    private byte[] BuildCustomerReceiptBytes(Order order)
    {
        var chunks = new List<byte[]>
        {
            _e.CenterAlign(),
            _e.SetStyles(PrintStyle.DoubleHeight | PrintStyle.Bold),
            _e.PrintLine(_store.StoreName),
            _e.SetStyles(PrintStyle.None),
            _e.PrintLine(_store.AddressLine1),
            _e.PrintLine($"{_store.City} {_store.Postcode}"),
            _e.PrintLine($"Tel: {_store.Phone}"),
            _e.PrintLine("--------------------------------"),
            _e.LeftAlign(),
            _e.SetStyles(PrintStyle.Bold),
            _e.PrintLine($"Order #: {order.OrderNumber} ({order.FulfillmentType})"),
            _e.SetStyles(PrintStyle.None),
            _e.PrintLine($"Date: {order.CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm}")
        };

        if (!string.IsNullOrWhiteSpace(order.CustomerName))
            chunks.Add(_e.PrintLine($"Customer: {order.CustomerName}"));
        if (!string.IsNullOrWhiteSpace(order.CustomerPhone))
            chunks.Add(_e.PrintLine($"Phone: {order.CustomerPhone}"));
        if (!string.IsNullOrWhiteSpace(order.DeliveryAddress))
            chunks.Add(_e.PrintLine($"Addr: {order.DeliveryAddress} {order.DeliveryPostcode}"));

        chunks.Add(_e.PrintLine("--------------------------------"));

        foreach (var item in order.Items)
        {
            chunks.Add(_e.PrintLine($"{item.Quantity}x {item.ItemNameSnapshot,-20} {_store.CurrencySymbol}{item.LineTotal,6:0.00}"));
            foreach (var mod in item.SelectedModifiers)
            {
                chunks.Add(_e.PrintLine($"   + {mod.OptionName}"));
            }
        }

        chunks.Add(_e.PrintLine("--------------------------------"));
        chunks.Add(_e.PrintLine($"Subtotal:            {_store.CurrencySymbol}{order.Subtotal,8:0.00}"));
        if (order.DeliveryFee > 0)
            chunks.Add(_e.PrintLine($"Delivery:            {_store.CurrencySymbol}{order.DeliveryFee,8:0.00}"));
        if (order.DiscountAmount > 0)
            chunks.Add(_e.PrintLine($"Discount:           -{_store.CurrencySymbol}{order.DiscountAmount,8:0.00}"));

        chunks.Add(_e.SetStyles(PrintStyle.Bold | PrintStyle.DoubleHeight));
        chunks.Add(_e.PrintLine($"TOTAL:               {_store.CurrencySymbol}{order.Total,8:0.00}"));
        chunks.Add(_e.SetStyles(PrintStyle.None));
        chunks.Add(_e.PrintLine($"Payment: {order.PaymentMethod} ({order.PaymentStatus})"));
        chunks.Add(_e.CenterAlign());
        chunks.Add(_e.PrintLine("Thank you for your order!"));
        chunks.Add(_e.FeedLines(3));
        chunks.Add(_e.FullCutAfterFeed(2));

        return ByteSplicer.Combine(chunks.ToArray());
    }

    private async Task SendToPrinterAsync(byte[] escPosBytes, string previewText, CancellationToken ct)
    {
        if (string.Equals(_printer.Mode, "Network", StringComparison.OrdinalIgnoreCase))
        {
            using var tcp = new TcpClient();
            await tcp.ConnectAsync(_printer.IpAddress, _printer.Port, ct);
            await using var stream = tcp.GetStream();
            await stream.WriteAsync(escPosBytes, ct);
            await stream.FlushAsync(ct);
            _logger.LogInformation("Sent {Bytes} ESC/POS bytes to network printer {Ip}:{Port}.", escPosBytes.Length, _printer.IpAddress, _printer.Port);
            return;
        }

        _logger.LogInformation("[CONSOLE DRY-RUN PRINTER] ({Bytes} ESC/POS bytes)\n{Preview}", escPosBytes.Length, previewText);
    }

    private string BuildPlainPreview(string header, Order order)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"========== {header} ==========");
        sb.AppendLine($"{_store.StoreName} | Order #{order.OrderNumber} ({order.FulfillmentType})");
        foreach (var item in order.Items)
        {
            sb.AppendLine($"  {item.Quantity}x {item.ItemNameSnapshot} - {_store.CurrencySymbol}{item.LineTotal:0.00}");
            foreach (var mod in item.SelectedModifiers)
                sb.AppendLine($"     + {mod.OptionName}");
        }
        sb.AppendLine($"TOTAL: {_store.CurrencySymbol}{order.Total:0.00} [{order.PaymentMethod}/{order.PaymentStatus}]");
        sb.AppendLine("=====================================");
        return sb.ToString();
    }
}

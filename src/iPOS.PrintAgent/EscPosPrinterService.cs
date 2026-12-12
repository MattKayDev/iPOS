using System.Text;
using iPOS.Printing;
using iPOS.Shared.Models;
using Microsoft.Extensions.Logging;

namespace iPOS.PrintAgent;

public sealed class PrinterSettings
{
    public string Mode { get; set; } = "Console"; // "Network" or "Console"
    public string? RestaurantId { get; set; } // Optional: scope thermal printer to a single restaurant tenant
    public string IpAddress { get; set; } = "192.168.1.200";
    public int Port { get; set; } = 9100;
    public int PaperWidthMm { get; set; } = 80;
    public bool PrintKitchenDocket { get; set; } = true;
    public bool PrintCustomerReceipt { get; set; } = true;
    public int PollIntervalSeconds { get; set; } = 10;
}

public sealed class EscPosPrinterService
{
    private readonly PrinterSettings _printer;
    private readonly StoreConfig _store;
    private readonly ILogger<EscPosPrinterService> _logger;
    private readonly NetworkTcpPrinterTransport _tcpTransport = new();

    public EscPosPrinterService(PrinterSettings printer, StoreConfig store, ILogger<EscPosPrinterService> logger)
    {
        _printer = printer;
        _store = store;
        _logger = logger;
    }

    public async Task PrintOrderAsync(Order order, CancellationToken ct)
    {
        var profile = new PrinterProfile
        {
            Name = "PrintAgent Thermal Printer",
            ConnectionType = string.Equals(_printer.Mode, "Network", StringComparison.OrdinalIgnoreCase)
                ? PrinterConnectionType.NetworkTcp
                : PrinterConnectionType.DryRunConsole,
            Host = _printer.IpAddress,
            Port = _printer.Port,
            PaperWidthMm = _printer.PaperWidthMm,
            AutoCut = true
        };

        var payload = EscPosReceiptBuilder.BuildOrderReceipt(order, _store, profile);

        if (_printer.PrintKitchenDocket)
        {
            await SendToPrinterAsync(profile, payload, "KITCHEN DOCKET", order, ct);
        }

        if (_printer.PrintCustomerReceipt)
        {
            await SendToPrinterAsync(profile, payload, "CUSTOMER RECEIPT", order, ct);
        }
    }

    private async Task SendToPrinterAsync(
        PrinterProfile profile,
        byte[] escPosBytes,
        string label,
        Order order,
        CancellationToken ct)
    {
        if (profile.ConnectionType == PrinterConnectionType.NetworkTcp)
        {
            var result = await _tcpTransport.SendRawAsync(profile, escPosBytes, ct);
            if (!result.Success)
            {
                throw new IOException(result.Error ?? "Failed to send ESC/POS ticket to network printer.");
            }
            _logger.LogInformation("Sent {Label} for Order #{OrderNumber} ({Bytes} bytes) to {Host}:{Port}.",
                label, order.OrderNumber, escPosBytes.Length, profile.Host, profile.Port);
            return;
        }

        var preview = Encoding.ASCII.GetString(escPosBytes.Where(b => b is >= 32 and <= 126 or 10).ToArray());
        _logger.LogInformation("[DRY-RUN {Label}] Order #{OrderNumber}:\n{Preview}", label, order.OrderNumber, preview);
    }
}

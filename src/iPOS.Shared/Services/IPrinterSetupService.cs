using iPOS.Shared.Models;

namespace iPOS.Shared.Services;

public sealed class PrinterConfigDto
{
    public string Role { get; set; } = "Counter"; // "Counter" or "Kitchen"
    public string Name { get; set; } = "Counter 80mm Printer";
    public string ConnectionType { get; set; } = "NetworkTcp"; // NetworkTcp, BluetoothSpp, UsbRaw, DryRunConsole
    public string Host { get; set; } = "192.168.1.100";
    public int Port { get; set; } = 9100;
    public string BluetoothAddress { get; set; } = string.Empty;
    public string DevicePath { get; set; } = "/dev/usb/lp0";
    public int PaperWidthMm { get; set; } = 80;
    public bool AutoCut { get; set; } = true;
    public bool OpenCashDrawer { get; set; } = false;
    public int Copies { get; set; } = 1;
    public bool AutoPrintOnOrder { get; set; } = true;
}

/// <summary>
/// Platform-agnostic thermal printer setup &amp; dispatch service consumed by Admin &amp; POS UI.
/// Backed by ReceiptPrintHub + LAN/Bluetooth/USB on Android MAUI &amp; Pi, and local dry-run config on WebAssembly.
/// </summary>
public interface IPrinterSetupService
{
    bool SupportsDirectHardware { get; }
    Task<PrinterConfigDto> GetPrinterConfigAsync(string role = "Counter");
    Task SavePrinterConfigAsync(PrinterConfigDto config);
    Task<List<string>> ScanLanPrintersAsync(CancellationToken ct = default);
    Task<(bool Ok, string Message)> PrintTestPageAsync(StoreConfig store, string role = "Counter", CancellationToken ct = default);
    Task<(bool Ok, string Message)> PrintOrderAsync(Order order, StoreConfig store, string role = "Counter", CancellationToken ct = default);
}

using iPOS.Printing;
using iPOS.Shared.Models;
using iPOS.Shared.Services;

namespace iPOS.Mobile;

/// <summary>
/// Native Android MAUI implementation of <see cref="IPrinterSetupService"/> backed by
/// <see cref="ReceiptPrintHub"/> (LAN TCP/9100 + Bluetooth SPP + SQLite persistent retry queue).
/// </summary>
public sealed class MauiPrinterSetupService : IPrinterSetupService
{
    private readonly ReceiptPrintHub _hub;
    private readonly IAppStorageService _storage;

    public MauiPrinterSetupService(ReceiptPrintHub hub, IAppStorageService storage)
    {
        _hub = hub;
        _storage = storage;
    }

    public bool SupportsDirectHardware => true;

    public async Task<PrinterConfigDto> GetPrinterConfigAsync(string role = "Counter")
    {
        var key = $"ipos_printer_cfg_{role.ToLowerInvariant()}";
        return await _storage.GetItemAsync<PrinterConfigDto>(key)
            ?? new PrinterConfigDto
            {
                Role = role,
                Name = $"{role} 80mm Thermal Printer",
                ConnectionType = "NetworkTcp",
                PaperWidthMm = 80
            };
    }

    public async Task SavePrinterConfigAsync(PrinterConfigDto config)
    {
        var key = $"ipos_printer_cfg_{config.Role.ToLowerInvariant()}";
        await _storage.SetItemAsync(key, config);
        await _hub.SaveProfileAsync(ToProfile(config));
    }

    public Task<List<string>> ScanLanPrintersAsync(CancellationToken ct = default)
        => LocalSubnetPrinterScanner.DiscoverPort9100PrintersAsync(ct);

    public async Task<(bool Ok, string Message)> PrintTestPageAsync(StoreConfig store, string role = "Counter", CancellationToken ct = default)
    {
        var cfg = await GetPrinterConfigAsync(role);
        await _hub.SaveProfileAsync(ToProfile(cfg), ct);
        var res = await _hub.PrintTestPageAsync(store, ct);
        return res.Success
            ? (true, $"Test page printed to {cfg.Name} ({cfg.PaperWidthMm}mm).")
            : (false, res.Error ?? "Failed to print test page.");
    }

    public async Task<(bool Ok, string Message)> PrintOrderAsync(Order order, StoreConfig store, string role = "Counter", CancellationToken ct = default)
    {
        var cfg = await GetPrinterConfigAsync(role);
        await _hub.SaveProfileAsync(ToProfile(cfg), ct);
        var res = await _hub.PrintOrderAsync(order, store, ct);
        return res.Success
            ? (true, $"Order #{order.OrderNumber} printed to {cfg.Name}.")
            : (false, res.Error ?? "Print failed — saved in local retry queue.");
    }

    private static PrinterProfile ToProfile(PrinterConfigDto dto) => new()
    {
        Name = dto.Name,
        ConnectionType = Enum.TryParse<PrinterConnectionType>(dto.ConnectionType, out var ct) ? ct : PrinterConnectionType.NetworkTcp,
        Host = dto.Host,
        Port = dto.Port,
        BluetoothAddress = dto.BluetoothAddress,
        DevicePath = dto.DevicePath,
        PaperWidthMm = dto.PaperWidthMm,
        AutoCut = dto.AutoCut,
        OpenCashDrawer = dto.OpenCashDrawer,
        Copies = dto.Copies,
        AutoPrintOnOrder = dto.AutoPrintOnOrder
    };
}

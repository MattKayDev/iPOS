using iPOS.Shared.Models;
using iPOS.Shared.Services;

namespace iPOS.Client.Services;

/// <summary>
/// WebAssembly implementation of <see cref="IPrinterSetupService"/> storing printer profiles
/// for configuration/preview (direct TCP/Bluetooth hardware printing runs on iPOS.Mobile / iPOS.PrintAgent).
/// </summary>
public sealed class WebPrinterSetupService : IPrinterSetupService
{
    private readonly IAppStorageService _storage;

    public WebPrinterSetupService(IAppStorageService storage)
    {
        _storage = storage;
    }

    public bool SupportsDirectHardware => false;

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
    }

    public Task<List<string>> ScanLanPrintersAsync(CancellationToken ct = default)
        => Task.FromResult(new List<string>());

    public async Task<(bool Ok, string Message)> PrintTestPageAsync(StoreConfig store, string role = "Counter", CancellationToken ct = default)
    {
        var cfg = await GetPrinterConfigAsync(role);
        return (true, $"[Browser Preview] Test receipt formatted for {cfg.Name} ({cfg.PaperWidthMm}mm, {cfg.ConnectionType}). Run on Android Kiosk APK or PrintAgent for physical paper output.");
    }

    public async Task<(bool Ok, string Message)> PrintOrderAsync(Order order, StoreConfig store, string role = "Counter", CancellationToken ct = default)
    {
        var cfg = await GetPrinterConfigAsync(role);
        return (true, $"[Browser Preview] Order #{order.OrderNumber} queued for {cfg.Name} ({cfg.PaperWidthMm}mm).");
    }
}

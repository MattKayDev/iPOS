using iPOS.LocalData;
using iPOS.Shared.Models;
using iPOS.Shared.Services;

namespace iPOS.Printing;

/// <summary>
/// High-level universal printer hub: builds ESC/POS receipts, persists them to the crash-safe SQLite
/// print queue, dispatches via the active transport (LAN / Bluetooth / USB / DryRun), and retries failures.
/// </summary>
public sealed class ReceiptPrintHub
{
    private const string PrinterProfileStorageKey = "ipos_printer_profile_v1";
    private readonly SqlitePrintQueueRepository _queue;
    private readonly IAppStorageService _storage;
    private readonly Dictionary<PrinterConnectionType, IReceiptPrinterTransport> _transports;
    private PrinterProfile? _cachedProfile;

    public ReceiptPrintHub(
        SqlitePrintQueueRepository queue,
        IAppStorageService storage,
        IEnumerable<IReceiptPrinterTransport> transports)
    {
        _queue = queue;
        _storage = storage;
        _transports = transports.ToDictionary(t => t.SupportedType);
    }

    public async Task<PrinterProfile> GetProfileAsync(CancellationToken ct = default)
    {
        if (_cachedProfile is not null) return _cachedProfile;
        _cachedProfile = await _storage.GetItemAsync<PrinterProfile>(PrinterProfileStorageKey, ct)
            ?? new PrinterProfile { ConnectionType = PrinterConnectionType.DryRunConsole };
        return _cachedProfile;
    }

    public async Task SaveProfileAsync(PrinterProfile profile, CancellationToken ct = default)
    {
        _cachedProfile = profile;
        await _storage.SetItemAsync(PrinterProfileStorageKey, profile, ct);
    }

    public async Task<PrintResult> PrintOrderAsync(Order order, StoreConfig store, CancellationToken ct = default)
    {
        var profile = await GetProfileAsync(ct);
        var payload = EscPosReceiptBuilder.BuildOrderReceipt(order, store, profile);
        var copies = Math.Clamp(profile.Copies, 1, 3);
        PrintResult last = new(true);

        for (var i = 0; i < copies; i++)
        {
            var title = copies > 1 ? $"Order #{order.OrderNumber} (Copy {i + 1}/{copies})" : $"Order #{order.OrderNumber}";
            var job = await _queue.EnqueueAsync(order.Id, order.OrderNumber, title, payload, ct);
            last = await TryDispatchJobAsync(job, profile, ct);
        }

        return last;
    }

    public async Task<PrintResult> PrintTestPageAsync(StoreConfig store, CancellationToken ct = default)
    {
        var profile = await GetProfileAsync(ct);
        var payload = EscPosReceiptBuilder.BuildTestPage(store, profile);
        var job = await _queue.EnqueueAsync(null, 0, "Printer Test Page", payload, ct);
        return await TryDispatchJobAsync(job, profile, ct);
    }

    public async Task<int> RetryPendingAsync(CancellationToken ct = default)
    {
        var profile = await GetProfileAsync(ct);
        var pending = await _queue.GetPendingAsync(ct: ct);
        var succeeded = 0;

        foreach (var job in pending)
        {
            var result = await TryDispatchJobAsync(job, profile, ct);
            if (result.Success) succeeded++;
        }

        return succeeded;
    }

    public Task<List<PrintQueueJob>> GetRecentJobsAsync(int limit = 25, CancellationToken ct = default)
        => _queue.GetRecentAsync(limit, ct);

    private async Task<PrintResult> TryDispatchJobAsync(PrintQueueJob job, PrinterProfile profile, CancellationToken ct)
    {
        if (!_transports.TryGetValue(profile.ConnectionType, out var transport))
        {
            var err = $"No printer transport registered for {profile.ConnectionType} on this device.";
            await _queue.MarkFailedAsync(job.Id, err, ct);
            return new PrintResult(false, err);
        }

        var result = await transport.SendRawAsync(profile, job.EscPosPayload, ct);
        if (result.Success)
            await _queue.MarkPrintedAsync(job.Id, ct);
        else
            await _queue.MarkFailedAsync(job.Id, result.Error ?? "Unknown print failure.", ct);

        return result;
    }
}

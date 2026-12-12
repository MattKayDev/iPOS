using iPOS.Shared.Enums;
using iPOS.Shared.Models;
using iPOS.Shared.Services;

namespace iPOS.LocalData;

/// <summary>
/// Implements the 24-hour store-and-forward SIM heartbeat and offline license lease persistence.
/// Handles shops that turn off tablet power overnight by checking elapsed time since LastSuccessfulSyncUtc
/// on app boot, connectivity restoration, and periodic WorkManager runs.
/// </summary>
public sealed class StoreAndForwardSyncService
{
    private const string LastSyncKey = "ipos_last_sync_utc_v1";
    private const string LicenseTokenKey = "ipos_signed_license_v1";
    private readonly IAppStorageService _storage;

    public StoreAndForwardSyncService(IAppStorageService storage)
    {
        _storage = storage;
    }

    public async Task<DateTimeOffset?> GetLastSuccessfulSyncUtcAsync(CancellationToken ct = default)
        => await _storage.GetItemAsync<DateTimeOffset?>(LastSyncKey, ct);

    public async Task<bool> IsSyncOverdueAsync(TimeSpan? interval = null, DateTimeOffset? nowUtc = null, CancellationToken ct = default)
    {
        var threshold = interval ?? TimeSpan.FromHours(24);
        var now = nowUtc ?? DateTimeOffset.UtcNow;
        var last = await GetLastSuccessfulSyncUtcAsync(ct);
        return last is null || (now - last.Value) >= threshold;
    }

    public async Task RecordSuccessfulSyncAsync(SignedLicenseToken? refreshedLicense = null, DateTimeOffset? syncedAtUtc = null, CancellationToken ct = default)
    {
        await _storage.SetItemAsync(LastSyncKey, syncedAtUtc ?? DateTimeOffset.UtcNow, ct);
        if (refreshedLicense is not null)
        {
            await _storage.SetItemAsync(LicenseTokenKey, refreshedLicense, ct);
        }
    }

    public async Task<SignedLicenseToken?> GetCachedLicenseAsync(CancellationToken ct = default)
        => await _storage.GetItemAsync<SignedLicenseToken>(LicenseTokenKey, ct);

    public static List<DailySyncBucket> BuildIdempotentDailyBuckets(
        Guid tenantId,
        string deviceId,
        IEnumerable<Order> orders,
        decimal vatRate = PricingCalculator.DefaultUkVatRate)
    {
        return orders
            .GroupBy(o => DateOnly.FromDateTime(o.CreatedAt.ToLocalTime().DateTime))
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var report = SalesReportCalculator.GenerateZReport(g, g.Key, g.Key, vatRate);
                return new DailySyncBucket(
                    TenantId: tenantId,
                    DeviceId: deviceId,
                    BusinessDate: g.Key,
                    OrderCount: report.TotalOrders,
                    GrossSales: report.GrossSales,
                    CashSales: report.CashSales,
                    CardSales: report.CardTerminalSales + report.StripeOnlineSales,
                    StandardRatedSales: report.StandardRatedSales,
                    ZeroRatedSales: report.ZeroRatedSales,
                    VatIncluded: report.VatIncluded);
            })
            .ToList();
    }
}

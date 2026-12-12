using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace iPOS.Shared.Services;

public sealed record OfflineLicensePayload(
    Guid TenantId,
    string DeviceId,
    string Status, // "active" or "suspended"
    string PlanName,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset ExpiresAtUtc);

public sealed record SignedLicenseToken(
    string PayloadBase64,
    string SignatureBase64);

public sealed record LicenseCheckResult(
    bool IsAllowed,
    bool IsExpiringSoon,
    string Message,
    DateTimeOffset? ExpiresAtUtc);

/// <summary>
/// Idempotent daily sales summary uploaded on the 24-hour SIM heartbeat (&lt;50MB/month).
/// Keyed by (TenantId, DeviceId, BusinessDate) so retries never double-count orders.
/// </summary>
public sealed record DailySyncBucket(
    Guid TenantId,
    string DeviceId,
    DateOnly BusinessDate,
    int OrderCount,
    decimal GrossSales,
    decimal CashSales,
    decimal CardSales,
    decimal StandardRatedSales,
    decimal ZeroRatedSales,
    decimal VatIncluded);

/// <summary>
/// Signs and verifies offline license leases (7–14 day grace period) so temporary SIM/Wi-Fi outages
/// never interrupt a paying takeaway, while unpaid suspended tablets lock cleanly once the lease expires.
/// </summary>
public static class OfflineLicenseValidator
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static SignedLicenseToken IssueSignedToken(OfflineLicensePayload payload, byte[] signingKey)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        var payloadBytes = Encoding.UTF8.GetBytes(json);
        using var hmac = new HMACSHA256(signingKey);
        var sig = hmac.ComputeHash(payloadBytes);
        return new SignedLicenseToken(Convert.ToBase64String(payloadBytes), Convert.ToBase64String(sig));
    }

    public static LicenseCheckResult Verify(SignedLicenseToken? token, byte[] signingKey, DateTimeOffset? nowUtc = null)
    {
        var now = nowUtc ?? DateTimeOffset.UtcNow;
        if (token is null || string.IsNullOrWhiteSpace(token.PayloadBase64) || string.IsNullOrWhiteSpace(token.SignatureBase64))
            return new(false, false, "No valid offline license lease found. Connect to internet to activate.", null);

        try
        {
            var payloadBytes = Convert.FromBase64String(token.PayloadBase64);
            var providedSig = Convert.FromBase64String(token.SignatureBase64);
            using var hmac = new HMACSHA256(signingKey);
            var expectedSig = hmac.ComputeHash(payloadBytes);

            if (!CryptographicOperations.FixedTimeEquals(expectedSig, providedSig))
                return new(false, false, "License signature invalid or tampered.", null);

            var payload = JsonSerializer.Deserialize<OfflineLicensePayload>(payloadBytes, JsonOptions);
            if (payload is null)
                return new(false, false, "License payload could not be parsed.", null);

            if (string.Equals(payload.Status, "suspended", StringComparison.OrdinalIgnoreCase))
                return new(false, false, "Terminal suspended — please contact support to reactivate.", payload.ExpiresAtUtc);

            if (now > payload.ExpiresAtUtc)
                return new(false, false, "Offline license lease expired. Connect via SIM/Wi-Fi to renew.", payload.ExpiresAtUtc);

            var remaining = payload.ExpiresAtUtc - now;
            var expiringSoon = remaining <= TimeSpan.FromDays(2);
            var msg = expiringSoon
                ? $"License active (renews automatically — {Math.Ceiling(remaining.TotalHours)}h left in offline grace)."
                : $"License active ({payload.PlanName}).";

            return new(true, expiringSoon, msg, payload.ExpiresAtUtc);
        }
        catch
        {
            return new(false, false, "Malformed license token.", null);
        }
    }
}

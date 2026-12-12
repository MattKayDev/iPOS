using iPOS.Shared.Models;

namespace iPOS.Shared.Services;

public sealed record CallerIdProfile(
    string NormalizedPhone,
    string CustomerName,
    string? LastDeliveryAddress,
    string? LastDeliveryPostcode,
    int OrderCount,
    DateTimeOffset LastOrderAt,
    string LastOrderSummary);

/// <summary>
/// Matches incoming takeaway phone numbers against local/cloud order history
/// for instant 1-tap address &amp; customer autofill on the POS till.
/// </summary>
public static class CallerIdLookupService
{
    public static string NormalizeUkPhone(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var digits = new string(raw.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("44", StringComparison.Ordinal) && digits.Length >= 11)
            digits = "0" + digits[2..];
        return digits;
    }

    public static CallerIdProfile? FindByPhone(IEnumerable<Order> orders, string? rawPhone)
    {
        var normalized = NormalizeUkPhone(rawPhone);
        if (normalized.Length < 6) return null;

        var matches = orders
            .Where(o => NormalizeUkPhone(o.CustomerPhone) == normalized)
            .OrderByDescending(o => o.CreatedAt)
            .ToList();

        if (matches.Count == 0) return null;

        var latest = matches[0];
        var withAddress = matches.FirstOrDefault(o => !string.IsNullOrWhiteSpace(o.DeliveryAddress));
        var summary = latest.Items.Count > 0
            ? string.Join(", ", latest.Items.Take(3).Select(i => $"{i.Quantity}x {i.ItemNameSnapshot}"))
            : $"Order #{latest.OrderNumber}";

        return new CallerIdProfile(
            NormalizedPhone: normalized,
            CustomerName: latest.CustomerName ?? "Returning Customer",
            LastDeliveryAddress: withAddress?.DeliveryAddress,
            LastDeliveryPostcode: withAddress?.DeliveryPostcode,
            OrderCount: matches.Count,
            LastOrderAt: latest.CreatedAt,
            LastOrderSummary: summary);
    }
}

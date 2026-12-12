using iPOS.Shared.Models;

namespace iPOS.Shared.Services;

public sealed record PricingBreakdown(
    decimal Subtotal,
    decimal DiscountAmount,
    decimal DeliveryFee,
    decimal VatIncluded,
    decimal Total);

public static class PricingCalculator
{
    public const decimal DefaultUkVatRate = 0.20m;

    /// <summary>
    /// Computes unit price for a menu item plus any selected modifier deltas.
    /// </summary>
    public static decimal CalculateUnitPrice(decimal basePrice, IEnumerable<SelectedModifier>? modifiers)
    {
        if (basePrice < 0)
            throw new ArgumentOutOfRangeException(nameof(basePrice), "Base price cannot be negative.");

        var delta = modifiers?.Sum(m => m.PriceDelta) ?? 0m;
        var unit = Math.Max(0m, basePrice + delta);
        return RoundCurrency(unit);
    }

    /// <summary>
    /// Computes line total for a basket item.
    /// </summary>
    public static decimal CalculateLineTotal(BasketItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Quantity <= 0) return 0m;
        return RoundCurrency(CalculateUnitPrice(item.BasePrice, item.SelectedModifiers) * item.Quantity);
    }

    /// <summary>
    /// Computes full order pricing breakdown (UK VAT is inclusive in menu prices).
    /// </summary>
    public static PricingBreakdown CalculateOrderTotals(
        IEnumerable<BasketItem> items,
        decimal deliveryFee = 0m,
        decimal fixedDiscount = 0m,
        decimal percentageDiscount = 0m,
        decimal vatRate = DefaultUkVatRate)
    {
        ArgumentNullException.ThrowIfNull(items);

        var subtotal = RoundCurrency(items.Sum(CalculateLineTotal));
        var safeDelivery = Math.Max(0m, RoundCurrency(deliveryFee));

        var pctDiscount = percentageDiscount > 0m
            ? RoundCurrency(subtotal * Math.Clamp(percentageDiscount, 0m, 100m) / 100m)
            : 0m;

        var totalDiscount = Math.Min(subtotal, Math.Max(0m, RoundCurrency(fixedDiscount + pctDiscount)));
        var total = Math.Max(0m, RoundCurrency(subtotal - totalDiscount + safeDelivery));

        // Extract VAT component from VAT-inclusive UK retail total: total * rate / (1 + rate)
        var vatIncluded = vatRate > 0m
            ? RoundCurrency(total * vatRate / (1m + vatRate))
            : 0m;

        return new PricingBreakdown(
            Subtotal: subtotal,
            DiscountAmount: totalDiscount,
            DeliveryFee: safeDelivery,
            VatIncluded: vatIncluded,
            Total: total);
    }

    /// <summary>
    /// Computes cash change due for POS till transactions (modernizing legacy frmCheckout cash logic).
    /// </summary>
    public static decimal CalculateChangeDue(decimal orderTotal, decimal cashTendered)
    {
        if (cashTendered < orderTotal) return 0m;
        return RoundCurrency(cashTendered - orderTotal);
    }

    /// <summary>
    /// Suggests practical UK cash quick-tender amounts for the POS keypad.
    /// </summary>
    public static IReadOnlyList<decimal> SuggestQuickTenderAmounts(decimal orderTotal)
    {
        if (orderTotal <= 0m) return Array.Empty<decimal>();

        var suggestions = new SortedSet<decimal> { RoundCurrency(orderTotal) };
        decimal[] notes = [5m, 10m, 20m, 30m, 40m, 50m];

        foreach (var note in notes)
        {
            if (note >= orderTotal)
            {
                suggestions.Add(note);
                if (suggestions.Count >= 4) break;
            }
        }

        // Next £10 multiple if order exceeds £50
        if (orderTotal > 50m)
        {
            var nextTen = Math.Ceiling(orderTotal / 10m) * 10m;
            suggestions.Add(nextTen);
            suggestions.Add(nextTen + 10m);
        }

        return suggestions.Take(4).ToList();
    }

    /// <summary>
    /// Computes the UK-compliant Online Ordering Platform Service Fee.
    /// Applies equally to ALL online orders (both Card and Cash on Delivery/Collection),
    /// never to walk-in counter orders (Payment Surcharges Regulations 2012/2018).
    /// </summary>
    public static decimal CalculateOnlineServiceFee(decimal subtotal, StoreConfig store, bool isOnlineOrder)
    {
        if (!isOnlineOrder || !store.EnableOnlineServiceFee || subtotal <= 0m)
            return 0m;

        var pctFee = RoundCurrency(subtotal * (store.OnlineServiceFeePercent / 100m));
        return RoundCurrency(Math.Max(store.OnlineServiceFeeMin, pctFee));
    }

    public static decimal RoundCurrency(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);
}

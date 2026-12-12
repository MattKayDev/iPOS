using iPOS.Shared.Enums;
using iPOS.Shared.Models;

namespace iPOS.Shared.Services;

public sealed record PromoEvaluationResult(
    bool IsValid,
    decimal FixedDiscount,
    decimal PercentageDiscount,
    decimal ComputedDiscountAmount,
    string Message);

public static class PromoCodeEvaluator
{
    public static PromoEvaluationResult Evaluate(PromoCode? promo, decimal subtotal, DateTimeOffset? now = null)
    {
        if (promo is null)
            return new(false, 0m, 0m, 0m, "Promo code not found.");

        if (!promo.IsActive)
            return new(false, 0m, 0m, 0m, $"Promo code '{promo.Code}' is no longer active.");

        var current = now ?? DateTimeOffset.UtcNow;
        if (promo.ExpiresAt.HasValue && promo.ExpiresAt.Value < current)
            return new(false, 0m, 0m, 0m, $"Promo code '{promo.Code}' has expired.");

        if (subtotal < promo.MinOrderAmount)
            return new(false, 0m, 0m, 0m, $"Minimum order of £{promo.MinOrderAmount:0.00} required for '{promo.Code}'.");

        if (promo.DiscountType == DiscountType.Percentage)
        {
            var amount = PricingCalculator.RoundCurrency(subtotal * Math.Clamp(promo.DiscountValue, 0m, 100m) / 100m);
            return new(true, 0m, promo.DiscountValue, amount, $"Applied {promo.Code}: {promo.DiscountValue:0.##}% off (-£{amount:0.00}).");
        }
        else
        {
            var amount = Math.Min(subtotal, PricingCalculator.RoundCurrency(promo.DiscountValue));
            return new(true, amount, 0m, amount, $"Applied {promo.Code}: £{amount:0.00} off.");
        }
    }
}

public sealed record StoreAvailabilityStatus(
    bool CanAcceptOnlineOrders,
    int ExtraWaitMinutes,
    string Headline,
    string Detail);

public static class OpeningHoursEvaluator
{
    public static StoreAvailabilityStatus Evaluate(StoreConfig store, DateTimeOffset? localNow = null)
    {
        if (store.BusyMode == StoreBusyMode.Paused)
        {
            return new(false, 0, "Online Ordering Temporarily Paused",
                "Our kitchen is currently at peak capacity. Please check back shortly or call the shop.");
        }

        var now = localNow ?? DateTimeOffset.Now;
        if (store.EnforceOpeningHours && store.OpeningHours.Count > 0)
        {
            var today = store.OpeningHours.FirstOrDefault(d => d.Day == now.DayOfWeek);
            if (today is null || !today.IsOpen)
            {
                return new(false, 0, "Currently Closed", $"We are closed on {now.DayOfWeek}s.");
            }

            if (TimeSpan.TryParse(today.OpenTime, out var openTs) &&
                TimeSpan.TryParse(today.CloseTime, out var closeTs))
            {
                var currentTs = now.TimeOfDay;
                if (currentTs < openTs || currentTs > closeTs)
                {
                    return new(false, 0, "Currently Closed",
                        $"Today's opening hours are {today.OpenTime} – {today.CloseTime}.");
                }
            }
        }

        if (store.BusyMode == StoreBusyMode.Busy)
        {
            var extra = Math.Max(5, store.BusyExtraMinutes);
            return new(true, extra, $"Kitchen Busy (+{extra} mins)",
                $"We are accepting orders, with an estimated +{extra} minute wait time.");
        }

        return new(true, 0, "Open & Accepting Orders", "Freshly cooked to order.");
    }
}

public sealed record TopItemSales(string ItemName, int QuantitySold, decimal Revenue);

public sealed record ZReportSummary(
    DateOnly FromDate,
    DateOnly ToDate,
    int TotalOrders,
    int CancelledOrders,
    decimal GrossSales,
    decimal TotalDiscounts,
    decimal TotalDeliveryFees,
    decimal VatIncluded,
    decimal StandardRatedSales,
    decimal ZeroRatedSales,
    decimal AverageOrderValue,
    decimal CashSales,
    decimal CardTerminalSales,
    decimal StripeOnlineSales,
    int WalkInOrders,
    int PhoneOrders,
    int WebStorefrontOrders,
    IReadOnlyList<TopItemSales> TopItems);

public static class SalesReportCalculator
{
    public static ZReportSummary GenerateZReport(
        IEnumerable<Order> orders,
        DateOnly fromDate,
        DateOnly toDate,
        decimal vatRate = PricingCalculator.DefaultUkVatRate)
    {
        var inRange = orders
            .Where(o =>
            {
                var d = DateOnly.FromDateTime(o.CreatedAt.ToLocalTime().DateTime);
                return d >= fromDate && d <= toDate;
            })
            .ToList();

        var cancelled = inRange.Count(o => o.Status == OrderStatus.Cancelled || o.PaymentStatus == PaymentStatus.Refunded);
        var valid = inRange.Where(o =>
            o.Status != OrderStatus.Cancelled &&
            o.Status != OrderStatus.AwaitingPayment &&
            o.PaymentStatus != PaymentStatus.Refunded).ToList();

        var gross = PricingCalculator.RoundCurrency(valid.Sum(o => o.NetTotal));
        var discounts = PricingCalculator.RoundCurrency(valid.Sum(o => o.DiscountAmount));
        var delivery = PricingCalculator.RoundCurrency(valid.Where(o => !o.DeliveryFeeRefunded).Sum(o => o.DeliveryFee));

        // UK HMRC Hot vs Cold Takeaway VAT Split:
        // Dine-in / Table orders are always standard-rated (20%); takeaway items flagged IsZeroRatedVat are 0%.
        decimal zeroRated = 0m;
        foreach (var order in valid)
        {
            var isEatIn = !string.IsNullOrWhiteSpace(order.TableNumber);
            if (isEatIn) continue;
            zeroRated += order.Items.Where(i => !i.IsRefunded && i.IsZeroRatedVat).Sum(i => i.LineTotal);
        }
        zeroRated = PricingCalculator.RoundCurrency(Math.Min(gross, zeroRated));
        var standardRated = PricingCalculator.RoundCurrency(Math.Max(0m, gross - zeroRated));
        var vat = vatRate > 0m ? PricingCalculator.RoundCurrency(standardRated * vatRate / (1m + vatRate)) : 0m;
        var avg = valid.Count > 0 ? PricingCalculator.RoundCurrency(gross / valid.Count) : 0m;

        var cash = PricingCalculator.RoundCurrency(valid.Where(o => o.PaymentMethod == PaymentMethod.Cash).Sum(o => o.NetTotal));
        var card = PricingCalculator.RoundCurrency(valid.Where(o => o.PaymentMethod == PaymentMethod.CardTerminal).Sum(o => o.NetTotal));
        var stripe = PricingCalculator.RoundCurrency(valid.Where(o => o.PaymentMethod == PaymentMethod.StripeOnline).Sum(o => o.NetTotal));

        var topItems = valid
            .SelectMany(o => o.Items)
            .Where(i => !i.IsRefunded)
            .GroupBy(i => i.ItemNameSnapshot, StringComparer.OrdinalIgnoreCase)
            .Select(g => new TopItemSales(
                g.First().ItemNameSnapshot,
                g.Sum(x => x.Quantity),
                PricingCalculator.RoundCurrency(g.Sum(x => x.LineTotal))))
            .OrderByDescending(x => x.QuantitySold)
            .ThenByDescending(x => x.Revenue)
            .Take(8)
            .ToList();

        return new ZReportSummary(
            FromDate: fromDate,
            ToDate: toDate,
            TotalOrders: valid.Count,
            CancelledOrders: cancelled,
            GrossSales: gross,
            TotalDiscounts: discounts,
            TotalDeliveryFees: delivery,
            VatIncluded: vat,
            StandardRatedSales: standardRated,
            ZeroRatedSales: zeroRated,
            AverageOrderValue: avg,
            CashSales: cash,
            CardTerminalSales: card,
            StripeOnlineSales: stripe,
            WalkInOrders: valid.Count(o => o.Source == OrderSource.PosWalkin),
            PhoneOrders: valid.Count(o => o.Source == OrderSource.PosPhone),
            WebStorefrontOrders: valid.Count(o => o.Source == OrderSource.WebStorefront),
            TopItems: topItems);
    }
}

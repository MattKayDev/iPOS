using iPOS.Shared.Enums;
using iPOS.Shared.Models;
using iPOS.Shared.Services;
using Xunit;

namespace iPOS.Shared.Tests;

public class GrowthCalculatorTests
{
    [Fact]
    public void PromoCodeEvaluator_ValidatesMinOrderAndComputesPercentageAndFixed()
    {
        var pct = new PromoCode { Code = "WELCOME10", DiscountType = DiscountType.Percentage, DiscountValue = 10m, MinOrderAmount = 15m, IsActive = true };
        Assert.False(PromoCodeEvaluator.Evaluate(pct, 12m).IsValid);

        var okPct = PromoCodeEvaluator.Evaluate(pct, 25m);
        Assert.True(okPct.IsValid);
        Assert.Equal(2.50m, okPct.ComputedDiscountAmount);

        var fixedPromo = new PromoCode { Code = "DIRECT5", DiscountType = DiscountType.Fixed, DiscountValue = 5m, MinOrderAmount = 20m, IsActive = true };
        var okFixed = PromoCodeEvaluator.Evaluate(fixedPromo, 22m);
        Assert.True(okFixed.IsValid);
        Assert.Equal(5.00m, okFixed.ComputedDiscountAmount);
    }

    [Fact]
    public void OpeningHoursEvaluator_HandlesPausedBusyAndClosedHours()
    {
        var store = new StoreConfig { BusyMode = StoreBusyMode.Paused };
        Assert.False(OpeningHoursEvaluator.Evaluate(store).CanAcceptOnlineOrders);

        store.BusyMode = StoreBusyMode.Busy;
        store.BusyExtraMinutes = 20;
        var busy = OpeningHoursEvaluator.Evaluate(store);
        Assert.True(busy.CanAcceptOnlineOrders);
        Assert.Equal(20, busy.ExtraWaitMinutes);

        store.BusyMode = StoreBusyMode.Normal;
        store.EnforceOpeningHours = true;
        store.OpeningHours = [new DayOpeningHours { Day = DayOfWeek.Monday, IsOpen = true, OpenTime = "16:00", CloseTime = "23:00" }];
        var mondayMorning = new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero); // Monday 10:00
        Assert.False(OpeningHoursEvaluator.Evaluate(store, mondayMorning).CanAcceptOnlineOrders);

        var mondayEvening = new DateTimeOffset(2026, 12, 7, 19, 0, 0, TimeSpan.Zero); // Monday 19:00
        Assert.True(OpeningHoursEvaluator.Evaluate(store, mondayEvening).CanAcceptOnlineOrders);
    }

    [Fact]
    public void SalesReportCalculator_ComputesAccurateZReportBreakdowns()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var orders = new List<Order>
        {
            new()
            {
                OrderNumber = 1, Source = OrderSource.PosWalkin, Status = OrderStatus.Completed,
                PaymentMethod = PaymentMethod.Cash, Subtotal = 10m, Total = 10m, CreatedAt = DateTimeOffset.Now,
                Items = [new OrderItem { ItemNameSnapshot = "Margherita", Quantity = 1, LineTotal = 10m }]
            },
            new()
            {
                OrderNumber = 2, Source = OrderSource.WebStorefront, Status = OrderStatus.Pending,
                PaymentMethod = PaymentMethod.StripeOnline, Subtotal = 20m, DeliveryFee = 2m, DiscountAmount = 2m, Total = 20m, CreatedAt = DateTimeOffset.Now,
                Items = [new OrderItem { ItemNameSnapshot = "Margherita", Quantity = 2, LineTotal = 20m }]
            },
            new()
            {
                OrderNumber = 3, Source = OrderSource.PosPhone, Status = OrderStatus.Cancelled,
                PaymentMethod = PaymentMethod.CardTerminal, Total = 15m, CreatedAt = DateTimeOffset.Now
            }
        };

        var report = SalesReportCalculator.GenerateZReport(orders, today, today);

        Assert.Equal(2, report.TotalOrders);
        Assert.Equal(1, report.CancelledOrders);
        Assert.Equal(30m, report.GrossSales);
        Assert.Equal(10m, report.CashSales);
        Assert.Equal(20m, report.StripeOnlineSales);
        Assert.Equal(15m, report.AverageOrderValue);
        Assert.Single(report.TopItems);
        Assert.Equal("Margherita", report.TopItems[0].ItemName);
        Assert.Equal(3, report.TopItems[0].QuantitySold);
    }

    [Fact]
    public void SalesReportCalculator_SubtractsPartialItemRefundsFromGrossSales()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var orders = new List<Order>
        {
            new()
            {
                OrderNumber = 10, Source = OrderSource.WebStorefront, Status = OrderStatus.Completed,
                PaymentMethod = PaymentMethod.StripeOnline, PaymentStatus = PaymentStatus.PartiallyRefunded,
                Subtotal = 15m, Total = 15m, RefundedAmount = 4.50m, RefundReason = "Missing Garlic Bread",
                CreatedAt = DateTimeOffset.Now,
                Items =
                [
                    new OrderItem { ItemNameSnapshot = "Pepperoni Feast", Quantity = 1, LineTotal = 10.50m, IsRefunded = false },
                    new OrderItem { ItemNameSnapshot = "Garlic Bread", Quantity = 1, LineTotal = 4.50m, IsRefunded = true }
                ]
            }
        };

        var report = SalesReportCalculator.GenerateZReport(orders, today, today);
        Assert.Equal(10.50m, report.GrossSales);
        Assert.Equal(10.50m, report.StripeOnlineSales);
        Assert.Single(report.TopItems);
        Assert.Equal("Pepperoni Feast", report.TopItems[0].ItemName);
    }
}

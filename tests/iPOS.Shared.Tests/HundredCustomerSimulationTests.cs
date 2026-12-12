using System.Collections.Concurrent;
using iPOS.Shared.Enums;
using iPOS.Shared.Models;
using iPOS.Shared.Services;
using Xunit;

namespace iPOS.Shared.Tests;

/// <summary>
/// Simulates 100 distinct customers across slow and rush-hour bursts
/// while concurrent kitchen staff fulfill orders, toggle busy/paused mode,
/// and reconcile the end-of-day Z-Report down to the exact penny.
/// </summary>
public class HundredCustomerSimulationTests
{
    [Fact]
    public async Task Simulate100Customers_WithConcurrentKitchenFulfillment_ReconcilesZReportExactly()
    {
        var (categories, menuItems) = DemoMenuCatalog.Create();
        Assert.NotEmpty(categories);
        Assert.NotEmpty(menuItems);

        var store = new StoreConfig
        {
            StoreName = "iPOS Stress Test Kitchen",
            DefaultDeliveryFee = 2.50m,
            FreeDeliveryOver = 30.00m,
            VatRate = 0.20m,
            BusyMode = StoreBusyMode.Normal,
            BusyExtraMinutes = 15,
            LoyaltyEnabled = true,
            LoyaltyPointsPerPound = 1
        };

        var promos = new Dictionary<string, PromoCode>(StringComparer.OrdinalIgnoreCase)
        {
            ["WELCOME10"] = new() { Code = "WELCOME10", DiscountType = DiscountType.Percentage, DiscountValue = 10m, MinOrderAmount = 10m, IsActive = true },
            ["DIRECT5"] = new() { Code = "DIRECT5", DiscountType = DiscountType.Fixed, DiscountValue = 5m, MinOrderAmount = 25m, IsActive = true },
            ["EXPIRED20"] = new() { Code = "EXPIRED20", DiscountType = DiscountType.Percentage, DiscountValue = 20m, MinOrderAmount = 0m, IsActive = true, ExpiresAt = DateTimeOffset.UtcNow.AddDays(-1) }
        };

        var orderQueue = new ConcurrentQueue<Order>();
        var allOrders = new ConcurrentBag<Order>();
        var orderSeq = 1000;
        var pausedRejections = 0;
        var kitchenCompleted = 0;
        var kitchenCts = new CancellationTokenSource();

        // Background task simulating restaurant kitchen staff working KDS tickets continuously
        var kitchenStaffTask = Task.Run(async () =>
        {
            while (!kitchenCts.IsCancellationRequested || !orderQueue.IsEmpty)
            {
                if (orderQueue.TryDequeue(out var ticket))
                {
                    if (ticket.Status == OrderStatus.Cancelled) continue;

                    // Progress through realistic KDS states
                    ticket.Status = OrderStatus.Preparing;
                    ticket.Status = OrderStatus.Ready;
                    if (ticket.FulfillmentType == FulfillmentType.Delivery)
                    {
                        ticket.Status = OrderStatus.OutForDelivery;
                    }
                    ticket.Status = OrderStatus.Completed;
                    Interlocked.Increment(ref kitchenCompleted);
                }
                else
                {
                    await Task.Delay(2);
                }
            }
        });

        // Simulate 100 distinct customers across 4 phases (slow -> rush -> paused spike -> wind-down)
        var customerIds = Enumerable.Range(1, 100).ToList();

        async Task ProcessCustomerAsync(int id)
        {
            // Mid-rush kitchen throttling simulation
            if (id == 40) store.BusyMode = StoreBusyMode.Busy;
            if (id == 70) store.BusyMode = StoreBusyMode.Paused;
            if (id == 76) store.BusyMode = StoreBusyMode.Normal;

            var source = (id % 3) switch
            {
                0 => OrderSource.WebStorefront,
                1 => OrderSource.PosWalkin,
                _ => OrderSource.PosPhone
            };

            // Web storefront must respect Paused mode; in-store POS walk-ins can still be served
            if (source == OrderSource.WebStorefront)
            {
                var availability = OpeningHoursEvaluator.Evaluate(store);
                if (!availability.CanAcceptOnlineOrders)
                {
                    Interlocked.Increment(ref pausedRejections);
                    return;
                }
            }

            var fulfillment = source == OrderSource.PosWalkin ? FulfillmentType.Collection : (id % 2 == 0 ? FulfillmentType.Delivery : FulfillmentType.Collection);
            var basket = new List<BasketItem>();

            // Build 1 to 3 customized items per customer
            var itemCount = 1 + (id % 3);
            for (var i = 0; i < itemCount; i++)
            {
                var menuItem = menuItems[(id + i * 3) % menuItems.Count];
                var selectedMods = new List<SelectedModifier>();
                foreach (var group in menuItem.ModifierGroups)
                {
                    var take = Math.Max(group.MinSelections, Math.Min(group.MaxSelections, (id + i) % 2 == 0 ? group.MinSelections : group.MinSelections + 1));
                    foreach (var opt in group.Options.Take(take))
                    {
                        selectedMods.Add(new SelectedModifier
                        {
                            GroupId = group.Id,
                            GroupName = group.Name,
                            OptionId = opt.Id,
                            OptionName = opt.Name,
                            PriceDelta = opt.PriceDelta
                        });
                    }
                }

                // Every customer's modifier selection must pass strict validation
                var modValidation = ModifierValidator.Validate(menuItem.ModifierGroups, selectedMods);
                Assert.True(modValidation.IsValid, $"Customer {id} failed modifier validation on {menuItem.Name}: {string.Join(", ", modValidation.Errors)}");

                basket.Add(new BasketItem
                {
                    MenuItemId = menuItem.Id,
                    Name = menuItem.Name,
                    BasePrice = menuItem.BasePrice,
                    Quantity = 1 + (i % 2),
                    SelectedModifiers = selectedMods
                });
            }

            // Apply promo codes on some orders (including expired code test)
            var rawSub = basket.Sum(PricingCalculator.CalculateLineTotal);
            decimal fixedDisc = 0m, pctDisc = 0m;
            string? appliedCode = null;
            if (id % 5 == 0)
            {
                var eval = PromoCodeEvaluator.Evaluate(promos["WELCOME10"], rawSub);
                if (eval.IsValid) { pctDisc = eval.PercentageDiscount; appliedCode = "WELCOME10"; }
            }
            else if (id % 7 == 0)
            {
                var eval = PromoCodeEvaluator.Evaluate(promos["DIRECT5"], rawSub);
                if (eval.IsValid) { fixedDisc = eval.FixedDiscount; appliedCode = "DIRECT5"; }
            }
            else if (id % 11 == 0)
            {
                var eval = PromoCodeEvaluator.Evaluate(promos["EXPIRED20"], rawSub);
                Assert.False(eval.IsValid);
            }

            var deliveryFee = fulfillment == FulfillmentType.Delivery
                ? store.CalculateEffectiveDeliveryFee(rawSub)
                : 0m;

            var totals = PricingCalculator.CalculateOrderTotals(basket, deliveryFee, fixedDisc, pctDisc, store.VatRate);

            var paymentMethod = source == OrderSource.WebStorefront
                ? PaymentMethod.StripeOnline
                : (id % 2 == 0 ? PaymentMethod.Cash : PaymentMethod.CardTerminal);

            // Simulate 5% cancelled orders
            var isCancelled = id % 20 == 0;

            var order = new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = Interlocked.Increment(ref orderSeq),
                Source = source,
                FulfillmentType = fulfillment,
                Status = isCancelled ? OrderStatus.Cancelled : OrderStatus.Pending,
                PaymentMethod = paymentMethod,
                PaymentStatus = isCancelled ? PaymentStatus.Refunded : PaymentStatus.Paid,
                CustomerName = $"Customer #{id}",
                CustomerPhone = $"0770090{id:D4}",
                Subtotal = totals.Subtotal,
                DeliveryFee = totals.DeliveryFee,
                DiscountAmount = totals.DiscountAmount,
                PromoCode = appliedCode,
                Total = totals.Total,
                CreatedAt = DateTimeOffset.Now,
                Items = basket.Select(b => new OrderItem
                {
                    MenuItemId = b.MenuItemId,
                    ItemNameSnapshot = b.Name,
                    Quantity = b.Quantity,
                    UnitPrice = b.UnitPrice,
                    SelectedModifiers = b.SelectedModifiers,
                    LineTotal = b.LineTotal
                }).ToList()
            };

            allOrders.Add(order);
            orderQueue.Enqueue(order);
            await Task.Yield();
        }

        // Phase 1: Slow opening (1-20 sequentially)
        foreach (var id in customerIds.Take(20)) await ProcessCustomerAsync(id);

        // Phase 2 & 3: Concurrent dinner rush (21-85 in parallel)
        await Parallel.ForEachAsync(customerIds.Skip(20).Take(65), new ParallelOptions { MaxDegreeOfParallelism = 12 },
            async (id, _) => await ProcessCustomerAsync(id));

        // Phase 4: Wind-down (86-100)
        foreach (var id in customerIds.Skip(85)) await ProcessCustomerAsync(id);

        // Let kitchen finish all remaining tickets
        kitchenCts.Cancel();
        await kitchenStaffTask;

        // Verify Z-Report reconciles down to the exact penny!
        var today = DateOnly.FromDateTime(DateTime.Now);
        var report = SalesReportCalculator.GenerateZReport(allOrders, today, today, store.VatRate);

        var expectedValid = allOrders.Where(o => o.Status != OrderStatus.Cancelled).ToList();
        var expectedCancelled = allOrders.Count(o => o.Status == OrderStatus.Cancelled);

        Assert.Equal(expectedValid.Count, report.TotalOrders);
        Assert.Equal(expectedCancelled, report.CancelledOrders);
        Assert.Equal(expectedValid.Count, kitchenCompleted);
        Assert.Equal(100, allOrders.Count + pausedRejections);

        // Penny-exact accounting invariants
        Assert.Equal(PricingCalculator.RoundCurrency(expectedValid.Sum(o => o.Total)), report.GrossSales);
        Assert.Equal(report.GrossSales, PricingCalculator.RoundCurrency(report.CashSales + report.CardTerminalSales + report.StripeOnlineSales));
        Assert.Equal(report.TotalOrders, report.WalkInOrders + report.PhoneOrders + report.WebStorefrontOrders);

        // Verify every order got a unique sequential ticket number
        var distinctOrderNumbers = allOrders.Select(o => o.OrderNumber).Distinct().Count();
        Assert.Equal(allOrders.Count, distinctOrderNumbers);
    }
}

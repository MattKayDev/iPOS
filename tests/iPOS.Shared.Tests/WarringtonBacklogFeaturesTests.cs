using System.Text;
using iPOS.LocalData;
using iPOS.Printing;
using iPOS.Shared.Enums;
using iPOS.Shared.Models;
using iPOS.Shared.Services;
using Xunit;

namespace iPOS.Shared.Tests;

public sealed class WarringtonBacklogFeaturesTests
{
    [Fact]
    public void UkAllergens_ContainsAll14OfficialAllergens_AndPrintsOnReceipt()
    {
        Assert.Equal(14, UkAllergens.All.Count);
        Assert.Contains("Gluten", UkAllergens.All);
        Assert.Contains("Milk", UkAllergens.All);
        Assert.Contains("Sulphites", UkAllergens.All);

        var order = new Order
        {
            OrderNumber = 3001,
            TableNumber = "4",
            DriverName = "Driver 1",
            FulfillmentType = FulfillmentType.Delivery,
            Subtotal = 10.50m,
            Total = 10.50m,
            Items =
            [
                new OrderItem
                {
                    ItemNameSnapshot = "Pepperoni Feast",
                    Quantity = 1,
                    UnitPrice = 10.50m,
                    LineTotal = 10.50m,
                    AllergensSnapshot = ["Gluten", "Milk"]
                }
            ]
        };

        var ascii = Encoding.ASCII.GetString(EscPosReceiptBuilder.BuildOrderReceipt(order, new StoreConfig(), new PrinterProfile()));
        Assert.Contains("TABLE #4", ascii);
        Assert.Contains("DRIVER: Driver 1", ascii);
        Assert.Contains("!! ALLERGENS: GLUTEN, MILK !!", ascii);
    }

    [Fact]
    public void HalfAndHalfCalculator_AppliesHighestHalfAndAverageRules()
    {
        Assert.Equal(11.50m, HalfAndHalfCalculator.CalculateBasePrice(8.50m, 11.50m, HalfAndHalfPricingRule.HighestHalf));
        Assert.Equal(10.00m, HalfAndHalfCalculator.CalculateBasePrice(8.50m, 11.50m, HalfAndHalfPricingRule.AveragePrice));
    }

    [Fact]
    public void UkHotVsColdVatSplit_ZeroRatesColdTakeaway_ButStandardRatesEatInTable()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var takeawayOrder = new Order
        {
            OrderNumber = 4001,
            Status = OrderStatus.Completed,
            PaymentStatus = PaymentStatus.Paid,
            Total = 12.20m,
            Items =
            [
                new OrderItem { ItemNameSnapshot = "Hot Pizza", Quantity = 1, LineTotal = 10.00m, IsZeroRatedVat = false },
                new OrderItem { ItemNameSnapshot = "Cold Coleslaw", Quantity = 1, LineTotal = 2.20m, IsZeroRatedVat = true }
            ]
        };

        var eatInTableOrder = new Order
        {
            OrderNumber = 4002,
            TableNumber = "7", // Eat-in -> HMRC standard-rates even cold items at 20%
            Status = OrderStatus.Completed,
            PaymentStatus = PaymentStatus.Paid,
            Total = 2.20m,
            Items =
            [
                new OrderItem { ItemNameSnapshot = "Cold Coleslaw", Quantity = 1, LineTotal = 2.20m, IsZeroRatedVat = true }
            ]
        };

        var report = SalesReportCalculator.GenerateZReport([takeawayOrder, eatInTableOrder], today, today, 0.20m);
        Assert.Equal(14.40m, report.GrossSales);
        Assert.Equal(2.20m, report.ZeroRatedSales);
        Assert.Equal(12.20m, report.StandardRatedSales);
        Assert.Equal(2.03m, report.VatIncluded); // 12.20 * 0.20 / 1.20 = 2.0333 -> 2.03
    }

    [Fact]
    public void UkCompliantOnlineServiceFee_AppliesFloorOnOnline_AndZeroOnWalkIn()
    {
        var store = new StoreConfig
        {
            EnableOnlineServiceFee = true,
            OnlineServiceFeePercent = 3.5m,
            OnlineServiceFeeMin = 0.50m
        };

        Assert.Equal(0m, PricingCalculator.CalculateOnlineServiceFee(10.00m, store, isOnlineOrder: false));
        Assert.Equal(0.50m, PricingCalculator.CalculateOnlineServiceFee(10.00m, store, isOnlineOrder: true)); // 3.5% = 0.35 -> floor 0.50
        Assert.Equal(1.05m, PricingCalculator.CalculateOnlineServiceFee(30.00m, store, isOnlineOrder: true)); // 3.5% = 1.05
    }

    [Fact]
    public async Task StoreAndForwardSync_AndOfflineLicenseLease_WorkEndToEnd()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"ipos_sync_{Guid.NewGuid():N}.db");
        try
        {
            var storage = new SqliteAppStorageService(new SqliteDatabaseContext(dbPath));
            var sync = new StoreAndForwardSyncService(storage);
            var key = Encoding.UTF8.GetBytes("test-signing-key-32-bytes-long!!");
            var now = new DateTimeOffset(2026, 12, 11, 16, 0, 0, TimeSpan.Zero);

            Assert.True(await sync.IsSyncOverdueAsync(nowUtc: now));

            var lease = OfflineLicenseValidator.IssueSignedToken(
                new OfflineLicensePayload(Guid.NewGuid(), "TCL-7-001", "active", "£50 Managed", now, now.AddDays(10)),
                key);
            await sync.RecordSuccessfulSyncAsync(lease, syncedAtUtc: now);

            Assert.False(await sync.IsSyncOverdueAsync(nowUtc: now.AddHours(12)));
            Assert.True(await sync.IsSyncOverdueAsync(nowUtc: now.AddHours(25)));

            var cached = await sync.GetCachedLicenseAsync();
            var ok = OfflineLicenseValidator.Verify(cached, key, now.AddDays(5));
            Assert.True(ok.IsAllowed);
            Assert.False(ok.IsExpiringSoon);

            var expired = OfflineLicenseValidator.Verify(cached, key, now.AddDays(11));
            Assert.False(expired.IsAllowed);

            var suspended = OfflineLicenseValidator.IssueSignedToken(
                new OfflineLicensePayload(Guid.NewGuid(), "TCL-7-001", "suspended", "£50 Managed", now, now.AddDays(10)),
                key);
            Assert.False(OfflineLicenseValidator.Verify(suspended, key, now).IsAllowed);
        }
        finally
        {
            TryDelete(dbPath);
            TryDelete(dbPath + "-wal");
            TryDelete(dbPath + "-shm");
        }
    }

    [Fact]
    public void CallerIdLookup_MatchesUkPhoneFormatsAndReturnsSavedAddress()
    {
        var orders = new List<Order>
        {
            new()
            {
                OrderNumber = 101,
                CustomerName = "Sarah Jones",
                CustomerPhone = "07700 900123",
                DeliveryAddress = "12 Sankey Street, Warrington",
                DeliveryPostcode = "WA1 1XG",
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-2),
                Items = [new OrderItem { ItemNameSnapshot = "Donner Kebab", Quantity = 2 }]
            }
        };

        var match = CallerIdLookupService.FindByPhone(orders, "+44 7700-900-123");
        Assert.NotNull(match);
        Assert.Equal("Sarah Jones", match!.CustomerName);
        Assert.Equal("12 Sankey Street, Warrington", match.LastDeliveryAddress);
        Assert.Equal("WA1 1XG", match.LastDeliveryPostcode);
        Assert.Equal(1, match.OrderCount);
        Assert.Contains("2x Donner Kebab", match.LastOrderSummary);
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }
}

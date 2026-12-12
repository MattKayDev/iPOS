using System.Text;
using iPOS.LocalData;
using iPOS.Printing;
using iPOS.Shared.Enums;
using iPOS.Shared.Models;
using Xunit;

namespace iPOS.Shared.Tests;

public sealed class OfflineKioskAndPrintingTests
{
    [Fact]
    public void KioskOfflineProfile_HidesMarketplaceStorefrontAndSelfOrderKiosk()
    {
        var features = AppFeatures.FromProfile(DeploymentProfile.KioskOffline, enableLocalKds: true);

        Assert.False(features.EnableMarketplace);
        Assert.False(features.EnableOnlineStorefront);
        Assert.False(features.EnableCustomerSelfOrderKiosk);
        Assert.False(features.EnablePlatformAdmin);
        Assert.False(features.EnableCloudSync);
        Assert.False(features.EnableStripePayments);
        Assert.False(features.EnableSmsNotifications);

        Assert.True(features.EnablePos);
        Assert.True(features.EnableOrderHistory);
        Assert.True(features.EnableAdmin);
        Assert.True(features.EnableKds);
        Assert.True(features.EnableLocalPrinter);
    }

    [Fact]
    public void KioskOfflineProfile_AllowsDisablingOptionalLocalKds()
    {
        var features = AppFeatures.FromProfile(DeploymentProfile.KioskOffline, enableLocalKds: false);
        Assert.False(features.EnableKds);
        Assert.True(features.EnablePos);
        Assert.True(features.EnableOrderHistory);
        Assert.True(features.EnableAdmin);
    }

    [Fact]
    public void MarketplaceProfile_PreservesAllCloudAndMarketplaceFeatures()
    {
        var features = AppFeatures.FromProfile(DeploymentProfile.Marketplace);

        Assert.True(features.EnableMarketplace);
        Assert.True(features.EnableOnlineStorefront);
        Assert.True(features.EnablePlatformAdmin);
        Assert.True(features.EnableCloudSync);
        Assert.True(features.EnablePos);
        Assert.True(features.EnableKds);
        Assert.True(features.EnableOrderHistory);
        Assert.True(features.EnableAdmin);
    }

    [Fact]
    public async Task SqliteAppStorage_PersistsAndReadsObjectsAcrossConnections()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"ipos_test_{Guid.NewGuid():N}.db");
        try
        {
            var ctx = new SqliteDatabaseContext(dbPath);
            var storage = new SqliteAppStorageService(ctx);

            var cfg = new StoreConfig { StoreName = "Offline Pizza Co", DefaultDeliveryFee = 3.50m };
            await storage.SetItemAsync("store_settings", cfg);

            var loaded = await storage.GetItemAsync<StoreConfig>("store_settings");
            Assert.NotNull(loaded);
            Assert.Equal("Offline Pizza Co", loaded!.StoreName);
            Assert.Equal(3.50m, loaded.DefaultDeliveryFee);

            await storage.RemoveItemAsync("store_settings");
            Assert.Null(await storage.GetItemAsync<StoreConfig>("store_settings"));
        }
        finally
        {
            TryDeleteFile(dbPath);
            TryDeleteFile(dbPath + "-wal");
            TryDeleteFile(dbPath + "-shm");
        }
    }

    [Fact]
    public async Task ReceiptPrintHub_EnqueuesAndPrintsViaDryRunTransport()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"ipos_print_{Guid.NewGuid():N}.db");
        try
        {
            var ctx = new SqliteDatabaseContext(dbPath);
            var storage = new SqliteAppStorageService(ctx);
            var queue = new SqlitePrintQueueRepository(ctx);
            var hub = new ReceiptPrintHub(queue, storage, [new DryRunPrinterTransport()]);

            await hub.SaveProfileAsync(new PrinterProfile
            {
                Name = "58mm Counter Printer",
                ConnectionType = PrinterConnectionType.DryRunConsole,
                PaperWidthMm = 58,
                Copies = 2,
                AutoCut = true,
                OpenCashDrawer = true
            });

            var order = new Order
            {
                OrderNumber = 1042,
                FulfillmentType = FulfillmentType.Collection,
                PaymentMethod = PaymentMethod.Cash,
                PaymentStatus = PaymentStatus.Paid,
                Subtotal = 12.50m,
                Total = 12.50m,
                Items =
                [
                    new OrderItem
                    {
                        ItemNameSnapshot = "Pepperoni Feast 12\"",
                        Quantity = 1,
                        UnitPrice = 12.50m,
                        LineTotal = 12.50m
                    }
                ]
            };

            var res = await hub.PrintOrderAsync(order, new StoreConfig { StoreName = "Test Takeaway" });
            Assert.True(res.Success);

            var recent = await hub.GetRecentJobsAsync();
            Assert.Equal(2, recent.Count);
            Assert.All(recent, j => Assert.Equal("printed", j.Status));
        }
        finally
        {
            TryDeleteFile(dbPath);
            TryDeleteFile(dbPath + "-wal");
            TryDeleteFile(dbPath + "-shm");
        }
    }

    [Theory]
    [InlineData(58)]
    [InlineData(80)]
    public void EscPosReceiptBuilder_GeneratesValidBytesFor58mmAnd80mm(int paperWidthMm)
    {
        var profile = new PrinterProfile { PaperWidthMm = paperWidthMm, AutoCut = true, OpenCashDrawer = true };
        var order = new Order
        {
            OrderNumber = 2005,
            FulfillmentType = FulfillmentType.Delivery,
            CustomerName = "Alex",
            DeliveryAddress = "14 Oak Lane",
            DeliveryPostcode = "SW1A 1AA",
            PaymentMethod = PaymentMethod.Cash,
            Subtotal = 15.00m,
            DeliveryFee = 2.50m,
            Total = 17.50m,
            Items = [new OrderItem { ItemNameSnapshot = "Chicken Burger", Quantity = 2, UnitPrice = 7.50m, LineTotal = 15.00m }]
        };

        var bytes = EscPosReceiptBuilder.BuildOrderReceipt(order, new StoreConfig { StoreName = "Crown Kebab" }, profile);
        var ascii = Encoding.ASCII.GetString(bytes);

        Assert.Contains("Crown Kebab", ascii);
        Assert.Contains("ORDER #2005", ascii);
        Assert.Contains("DELIVER TO: 14 Oak Lane", ascii);
        Assert.Contains("2x Chicken Burger", ascii);
        Assert.Contains("GBP 17.50", ascii);
        // Verify ESC @ init at start
        Assert.Equal(0x1B, bytes[0]);
        Assert.Equal(0x40, bytes[1]);
    }

    private static void TryDeleteFile(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }
}

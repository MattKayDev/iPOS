using iPOS.Shared.Enums;
using iPOS.Shared.Models;
using iPOS.Shared.Services;
using Xunit;

namespace iPOS.Shared.Tests;

public class MarketplaceCalculatorTests
{
    [Fact]
    public void CalculatePlatformSummary_ComputesMultiRestaurantGmvAndCommission()
    {
        var restaurants = MarketplaceCalculator.CreateDemoRestaurants();
        var r1 = restaurants[0]; // 3.00%
        var r2 = restaurants[1]; // 3.50%

        var orders = new List<Order>
        {
            new() { RestaurantId = r1.Id, Status = OrderStatus.Completed, PaymentStatus = PaymentStatus.Paid, Total = 100m },
            new() { RestaurantId = r2.Id, Status = OrderStatus.Completed, PaymentStatus = PaymentStatus.Paid, Total = 200m },
            new() { RestaurantId = r1.Id, Status = OrderStatus.Cancelled, PaymentStatus = PaymentStatus.Refunded, Total = 50m }
        };

        var summary = MarketplaceCalculator.CalculatePlatformSummary(restaurants, orders);

        Assert.Equal(5, summary.TotalRestaurants);
        Assert.Equal(5, summary.ActiveRestaurants);
        Assert.Equal(4, summary.ConnectedStripePayouts);
        Assert.Equal(2, summary.TotalOrders);
        Assert.Equal(300m, summary.TotalGmv);
        Assert.Equal(10.00m, summary.EstimatedPlatformCommission); // £3.00 + £7.00
    }

    [Fact]
    public void HaversineMiles_ComputesShortLondonDistanceAccurately()
    {
        var miles = MarketplaceCalculator.HaversineMiles(51.5014, -0.1419, 51.5034, -0.1276);
        Assert.InRange(miles, 0.5, 0.8);
    }
}

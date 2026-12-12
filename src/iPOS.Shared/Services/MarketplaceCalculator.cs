using iPOS.Shared.Enums;
using iPOS.Shared.Models;

namespace iPOS.Shared.Services;

public sealed record PlatformSummary(
    int TotalRestaurants,
    int ActiveRestaurants,
    int ConnectedStripePayouts,
    int TotalOrders,
    decimal TotalGmv,
    decimal EstimatedPlatformCommission);

public static class MarketplaceCalculator
{
    public static double HaversineMiles(double lat1, double lon1, double lat2, double lon2)
    {
        static double ToRad(double deg) => deg * Math.PI / 180.0;
        const double R = 3958.8;
        var dLat = ToRad(lat2 - lat1);
        var dLon = ToRad(lon2 - lon1);
        var a = Math.Pow(Math.Sin(dLat / 2), 2)
              + Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) * Math.Pow(Math.Sin(dLon / 2), 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return Math.Round(R * c, 2);
    }

    public static decimal CalculatePlatformFee(decimal orderNetTotal, decimal platformFeePercent)
    {
        if (orderNetTotal <= 0m || platformFeePercent <= 0m) return 0m;
        return PricingCalculator.RoundCurrency(orderNetTotal * Math.Clamp(platformFeePercent, 0m, 35m) / 100m);
    }

    public static PlatformSummary CalculatePlatformSummary(
        IEnumerable<Restaurant> restaurants,
        IEnumerable<Order> allOrders)
    {
        var restList = restaurants.ToList();
        var restMap = restList.ToDictionary(r => r.Id);
        var validOrders = allOrders
            .Where(o => o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.AwaitingPayment && o.PaymentStatus != PaymentStatus.Refunded)
            .ToList();

        var gmv = PricingCalculator.RoundCurrency(validOrders.Sum(o => o.NetTotal));
        var commission = PricingCalculator.RoundCurrency(validOrders.Sum(o =>
        {
            var pct = o.RestaurantId.HasValue && restMap.TryGetValue(o.RestaurantId.Value, out var r)
                ? r.PlatformFeePercent
                : 3.0m;
            return CalculatePlatformFee(o.NetTotal, pct);
        }));

        return new PlatformSummary(
            TotalRestaurants: restList.Count,
            ActiveRestaurants: restList.Count(r => r.IsActive),
            ConnectedStripePayouts: restList.Count(r => r.StripeOnboardingComplete),
            TotalOrders: validOrders.Count,
            TotalGmv: gmv,
            EstimatedPlatformCommission: commission);
    }

    /// <summary>
    /// Built-in 5-restaurant demo marketplace so the user can test multi-restaurant
    /// postcode search, per-shop menus, POS, KDS, and Super-Admin immediately.
    /// </summary>
    public static List<Restaurant> CreateDemoRestaurants() =>
    [
        new Restaurant
        {
            Id = Guid.Parse("90000000-0000-0000-0000-000000000001"),
            Slug = "ipos-stone-pizza",
            Name = "iPOS Stone Pizza & Grill",
            Tagline = "Artisan stone-baked pizzas, flame-grilled burgers & house kebabs",
            Cuisines = ["Pizza", "Burgers", "Kebabs"],
            AddressLine1 = "1 High Street",
            City = "London",
            Postcode = "SW1A 1AA",
            Latitude = 51.5014,
            Longitude = -0.1419,
            Phone = "020 7946 0001",
            BannerGradient = "linear-gradient(135deg, #E65100 0%, #BF360C 60%, #212121 100%)",
            Rating = 4.9m,
            ReviewCount = 214,
            FsaHygieneRating = 5,
            DefaultDeliveryFee = 1.50m,
            FreeDeliveryOver = 25.00m,
            MinimumDeliveryOrder = 10.00m,
            MaxDeliveryMiles = 5.0,
            EstimatedDeliveryMinutes = 25,
            StripeAccountId = "acct_demo_stone_pizza",
            StripeOnboardingComplete = true,
            PlatformFeePercent = 3.00m,
            SubscriptionPlan = "pro_epos",
            IsActive = true,
            IsFeatured = true
        },
        new Restaurant
        {
            Id = Guid.Parse("90000000-0000-0000-0000-000000000002"),
            Slug = "smash-burger-hq",
            Name = "Smash Burger HQ",
            Tagline = "Double-smashed Angus beef, crispy peri chicken & loaded fries",
            Cuisines = ["Burgers", "Chicken", "Sides"],
            AddressLine1 = "42 Victoria Street",
            City = "London",
            Postcode = "SW1H 9AJ",
            Latitude = 51.4995,
            Longitude = -0.1357,
            Phone = "020 7946 0002",
            BannerGradient = "linear-gradient(135deg, #F57C00 0%, #E65100 55%, #1A1A1A 100%)",
            Rating = 4.7m,
            ReviewCount = 148,
            FsaHygieneRating = 5,
            DefaultDeliveryFee = 2.00m,
            FreeDeliveryOver = 20.00m,
            MinimumDeliveryOrder = 12.00m,
            MaxDeliveryMiles = 4.5,
            EstimatedDeliveryMinutes = 30,
            StripeAccountId = "acct_demo_smash_burger",
            StripeOnboardingComplete = true,
            PlatformFeePercent = 3.50m,
            SubscriptionPlan = "marketplace_plus",
            IsActive = true,
            IsFeatured = true
        },
        new Restaurant
        {
            Id = Guid.Parse("90000000-0000-0000-0000-000000000003"),
            Slug = "istanbul-charcoal-grill",
            Name = "Istanbul Charcoal Grill",
            Tagline = "Authentic lamb donner, charcoal chicken shish & fresh clay-oven naan",
            Cuisines = ["Kebabs", "Grill", "Wraps"],
            AddressLine1 = "18 Whitehall Road",
            City = "London",
            Postcode = "SW1A 2AA",
            Latitude = 51.5034,
            Longitude = -0.1276,
            Phone = "020 7946 0003",
            BannerGradient = "linear-gradient(135deg, #8E24AA 0%, #4A148C 60%, #1C1C1C 100%)",
            Rating = 4.8m,
            ReviewCount = 186,
            FsaHygieneRating = 5,
            DefaultDeliveryFee = 1.99m,
            FreeDeliveryOver = 30.00m,
            MinimumDeliveryOrder = 12.00m,
            MaxDeliveryMiles = 5.5,
            EstimatedDeliveryMinutes = 35,
            StripeAccountId = "acct_demo_istanbul",
            StripeOnboardingComplete = true,
            PlatformFeePercent = 3.00m,
            SubscriptionPlan = "pro_epos",
            IsActive = true,
            IsFeatured = false
        },
        new Restaurant
        {
            Id = Guid.Parse("90000000-0000-0000-0000-000000000004"),
            Slug = "spice-garden-kitchen",
            Name = "Spice Garden Kitchen",
            Tagline = "Modern Indian curries, tandoori grills & aromatic biryanis",
            Cuisines = ["Indian", "Curry", "Grill"],
            AddressLine1 = "77 Strutton Ground",
            City = "London",
            Postcode = "SW1P 2HY",
            Latitude = 51.4979,
            Longitude = -0.1342,
            Phone = "020 7946 0004",
            BannerGradient = "linear-gradient(135deg, #C62828 0%, #8E0000 55%, #1E1E1E 100%)",
            Rating = 4.6m,
            ReviewCount = 95,
            FsaHygieneRating = 4,
            DefaultDeliveryFee = 2.50m,
            FreeDeliveryOver = 25.00m,
            MinimumDeliveryOrder = 15.00m,
            MaxDeliveryMiles = 6.0,
            EstimatedDeliveryMinutes = 40,
            StripeOnboardingComplete = false,
            PlatformFeePercent = 4.00m,
            SubscriptionPlan = "free_epos",
            IsActive = true,
            IsFeatured = false
        },
        new Restaurant
        {
            Id = Guid.Parse("90000000-0000-0000-0000-000000000005"),
            Slug = "golden-wok-express",
            Name = "Golden Wok Express",
            Tagline = "Salt & pepper boxes, wok-fired noodles & crispy aromatic duck",
            Cuisines = ["Chinese", "Noodles", "Asian"],
            AddressLine1 = "9 Pimlico Road",
            City = "London",
            Postcode = "SW1W 8NA",
            Latitude = 51.4908,
            Longitude = -0.1536,
            Phone = "020 7946 0005",
            BannerGradient = "linear-gradient(135deg, #00897B 0%, #004D40 60%, #1B1B1B 100%)",
            Rating = 4.7m,
            ReviewCount = 112,
            FsaHygieneRating = 5,
            DefaultDeliveryFee = 2.00m,
            FreeDeliveryOver = 22.00m,
            MinimumDeliveryOrder = 12.00m,
            MaxDeliveryMiles = 5.0,
            EstimatedDeliveryMinutes = 30,
            BusyMode = StoreBusyMode.Busy,
            BusyExtraMinutes = 15,
            StripeAccountId = "acct_demo_golden_wok",
            StripeOnboardingComplete = true,
            PlatformFeePercent = 3.00m,
            SubscriptionPlan = "pro_epos",
            IsActive = true,
            IsFeatured = true
        }
    ];
}

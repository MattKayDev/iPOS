namespace iPOS.Shared.Models;

public sealed class Restaurant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Tagline { get; set; } = string.Empty;
    public List<string> Cuisines { get; set; } = new();
    public string AddressLine1 { get; set; } = "1 High Street";
    public string City { get; set; } = "London";
    public string Postcode { get; set; } = "SW1A 1AA";
    public double Latitude { get; set; } = 51.5014;
    public double Longitude { get; set; } = -0.1419;
    public string Phone { get; set; } = "020 7946 0000";
    public string BannerGradient { get; set; } = "linear-gradient(135deg, #E65100 0%, #BF360C 60%, #212121 100%)";
    public decimal Rating { get; set; } = 4.8m;
    public int ReviewCount { get; set; }
    public int FsaHygieneRating { get; set; } = 5;
    public decimal DefaultDeliveryFee { get; set; } = 2.00m;
    public decimal FreeDeliveryOver { get; set; } = 25.00m;
    public decimal MinimumDeliveryOrder { get; set; } = 10.00m;
    public double MaxDeliveryMiles { get; set; } = 5.0;
    public int EstimatedDeliveryMinutes { get; set; } = 30;
    public StoreBusyMode BusyMode { get; set; } = StoreBusyMode.Normal;
    public int BusyExtraMinutes { get; set; } = 15;
    public string? StripeAccountId { get; set; }
    public bool StripeOnboardingComplete { get; set; }
    public decimal PlatformFeePercent { get; set; } = 3.00m;
    public string SubscriptionPlan { get; set; } = "pro_epos";
    public bool IsActive { get; set; } = true;
    public bool IsFeatured { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Runtime computed field for marketplace search results
    public double? DistanceMiles { get; set; }
}

public sealed class RestaurantReview
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RestaurantId { get; set; }
    public Guid? OrderId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int Rating { get; set; } = 5;
    public string? Comment { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class StripeConnectOnboardResponse
{
    public bool Ok { get; set; }
    public string AccountId { get; set; } = string.Empty;
    public string? OnboardingUrl { get; set; }
    public bool IsDemo { get; set; }
    public string? Message { get; set; }
}

public sealed class FsaHygieneLookupResponse
{
    public bool Found { get; set; }
    public string BusinessName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string RatingDate { get; set; } = string.Empty;
    public string AuthorityName { get; set; } = string.Empty;
    public string? Message { get; set; }
}

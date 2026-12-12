using iPOS.Shared.Enums;

namespace iPOS.Shared.Models;

public sealed class Profile
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Customer;
    public string? DefaultPostcode { get; set; }
    public string? DefaultAddress { get; set; }
}

public sealed class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? RestaurantId { get; set; }
    public int OrderNumber { get; set; }
    public Guid? CustomerId { get; set; }
    public OrderSource Source { get; set; } = OrderSource.WebStorefront;
    public FulfillmentType FulfillmentType { get; set; } = FulfillmentType.Collection;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public string? StripePaymentIntentId { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? DeliveryAddress { get; set; }
    public string? DeliveryPostcode { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? PromoCode { get; set; }
    public decimal Total { get; set; }
    public decimal RefundedAmount { get; set; }
    public string? RefundReason { get; set; }
    public bool DeliveryFeeRefunded { get; set; }
    public decimal NetTotal => Math.Max(0m, Math.Round(Total - RefundedAmount, 2, MidpointRounding.AwayFromZero));
    public string? Notes { get; set; }
    public string? TableNumber { get; set; }
    public string? DriverName { get; set; }
    public bool Printed { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<OrderItem> Items { get; set; } = new();
}

public sealed class OrderItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Guid? MenuItemId { get; set; }
    public string ItemNameSnapshot { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public List<SelectedModifier> SelectedModifiers { get; set; } = new();
    public List<string> AllergensSnapshot { get; set; } = new();
    public bool IsZeroRatedVat { get; set; } = false;
    public decimal LineTotal { get; set; }
    public bool IsRefunded { get; set; }
}

public sealed class StoreConfig
{
    public string StoreName { get; set; } = "iPOS Takeaway";
    public string AddressLine1 { get; set; } = "1 High Street";
    public string City { get; set; } = "London";
    public string Postcode { get; set; } = "SW1A 1AA";
    public string Phone { get; set; } = "020 7946 0000";
    public decimal VatRate { get; set; } = 0.20m;
    public string CurrencySymbol { get; set; } = "£";
    public decimal DefaultDeliveryFee { get; set; } = 2.00m;
    public decimal FreeDeliveryOver { get; set; } = 0.00m;
    public decimal MinimumDeliveryOrder { get; set; } = 10.00m;
    public double MaxDeliveryMiles { get; set; } = 5.0;
    public StoreBusyMode BusyMode { get; set; } = StoreBusyMode.Normal;
    public int BusyExtraMinutes { get; set; } = 15;
    public bool EnforceOpeningHours { get; set; } = false;
    public List<DayOpeningHours> OpeningHours { get; set; } = DayOpeningHours.CreateDefaultUkTakeawayWeek();
    public bool LoyaltyEnabled { get; set; } = true;
    public int LoyaltyPointsPerPound { get; set; } = 1;
    public bool SmsNotificationsEnabled { get; set; } = true;
    public string NotificationChannel { get; set; } = "sms"; // "sms" or "whatsapp"
    public HalfAndHalfPricingRule HalfAndHalfRule { get; set; } = HalfAndHalfPricingRule.HighestHalf;
    public bool EnableOnlineServiceFee { get; set; } = false;
    public decimal OnlineServiceFeePercent { get; set; } = 3.5m;
    public decimal OnlineServiceFeeMin { get; set; } = 0.50m;

    public decimal CalculateEffectiveDeliveryFee(decimal subtotal, decimal? quoteFee = null)
    {
        if (FreeDeliveryOver > 0m && subtotal >= FreeDeliveryOver)
            return 0m;
        return Math.Max(0m, quoteFee ?? DefaultDeliveryFee);
    }
}

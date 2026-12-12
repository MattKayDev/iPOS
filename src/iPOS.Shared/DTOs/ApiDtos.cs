using iPOS.Shared.Models;

namespace iPOS.Shared.DTOs;

public sealed class DeliveryQuoteRequest
{
    public string Postcode { get; set; } = string.Empty;
    public string? ShopPostcode { get; set; }
    public double? MaxDeliveryMiles { get; set; }
}

public sealed class DeliveryQuoteResponse
{
    public bool Deliverable { get; set; }
    public string NormalizedPostcode { get; set; } = string.Empty;
    public double DistanceMiles { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal MinimumOrderAmount { get; set; }
    public int EstimatedMinutes { get; set; }
    public string? Message { get; set; }
}

public sealed class AddressLookupResponse
{
    public bool Found { get; set; }
    public string NormalizedPostcode { get; set; } = string.Empty;
    public string Town { get; set; } = string.Empty;
    public string Locality { get; set; } = string.Empty;
    public List<string> Streets { get; set; } = new();
    public string Source { get; set; } = string.Empty;
    public string? Message { get; set; }
}

public sealed class OrderItemInputDto
{
    public Guid MenuItemId { get; set; }
    public int Quantity { get; set; } = 1;
    public List<Guid> SelectedModifierOptionIds { get; set; } = new();
    public string? Notes { get; set; }
}

public sealed class CreatePaymentIntentRequest
{
    public Guid? RestaurantId { get; set; }
    public string? StripeConnectedAccountId { get; set; }
    public decimal? PlatformFeePercent { get; set; }
    public string FulfillmentType { get; set; } = "collection";
    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? DeliveryAddress { get; set; }
    public string? DeliveryPostcode { get; set; }
    public string? PromoCode { get; set; }
    public string? Notes { get; set; }
    public Guid? CustomerId { get; set; }
    public List<OrderItemInputDto> Items { get; set; } = new();
}

public sealed class CreatePaymentIntentResponse
{
    public Guid OrderId { get; set; }
    public int OrderNumber { get; set; }
    public string ClientSecret { get; set; } = string.Empty;
    public string PaymentIntentId { get; set; } = string.Empty;
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Total { get; set; }
    public bool IsDemo { get; set; }
}

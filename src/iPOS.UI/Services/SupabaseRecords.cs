using System.Text.Json;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace iPOS.Client.Services;

[Table("categories")]
public class CategoryRecord : BaseModel
{
    [PrimaryKey("id", false)] public Guid Id { get; set; }
    [Column("name")] public string Name { get; set; } = string.Empty;
    [Column("description")] public string? Description { get; set; }
    [Column("sort_order")] public int SortOrder { get; set; }
    [Column("is_active")] public bool IsActive { get; set; } = true;
}

[Table("menu_items")]
public class MenuItemRecord : BaseModel
{
    [PrimaryKey("id", false)] public Guid Id { get; set; }
    [Column("category_id")] public Guid CategoryId { get; set; }
    [Column("name")] public string Name { get; set; } = string.Empty;
    [Column("description")] public string? Description { get; set; }
    [Column("base_price")] public decimal BasePrice { get; set; }
    [Column("image_url")] public string? ImageUrl { get; set; }
    [Column("allergens")] public string[]? Allergens { get; set; }
    [Column("is_zero_rated_vat")] public bool IsZeroRatedVat { get; set; }
    [Column("allow_half_and_half")] public bool AllowHalfAndHalf { get; set; }
    [Column("is_available")] public bool IsAvailable { get; set; } = true;
    [Column("sort_order")] public int SortOrder { get; set; }
}

[Table("modifier_groups")]
public class ModifierGroupRecord : BaseModel
{
    [PrimaryKey("id", false)] public Guid Id { get; set; }
    [Column("name")] public string Name { get; set; } = string.Empty;
    [Column("min_selections")] public int MinSelections { get; set; }
    [Column("max_selections")] public int MaxSelections { get; set; } = 1;
}

[Table("modifier_options")]
public class ModifierOptionRecord : BaseModel
{
    [PrimaryKey("id", false)] public Guid Id { get; set; }
    [Column("group_id")] public Guid GroupId { get; set; }
    [Column("name")] public string Name { get; set; } = string.Empty;
    [Column("price_delta")] public decimal PriceDelta { get; set; }
    [Column("sort_order")] public int SortOrder { get; set; }
}

[Table("item_modifier_groups")]
public class ItemModifierGroupRecord : BaseModel
{
    [PrimaryKey("menu_item_id", false)] public Guid MenuItemId { get; set; }
    [PrimaryKey("modifier_group_id", false)] public Guid ModifierGroupId { get; set; }
    [Column("sort_order")] public int SortOrder { get; set; }
}

[Table("orders")]
public class OrderRecord : BaseModel
{
    [PrimaryKey("id", false)] public Guid Id { get; set; }
    [Column("restaurant_id")] public Guid? RestaurantId { get; set; }
    [Column("order_number")] public int OrderNumber { get; set; }
    [Column("customer_id")] public Guid? CustomerId { get; set; }
    [Column("source")] public string Source { get; set; } = "web_storefront";
    [Column("fulfillment_type")] public string FulfillmentType { get; set; } = "collection";
    [Column("status")] public string Status { get; set; } = "pending";
    [Column("payment_method")] public string PaymentMethod { get; set; } = "cash";
    [Column("payment_status")] public string PaymentStatus { get; set; } = "unpaid";
    [Column("stripe_payment_intent_id")] public string? StripePaymentIntentId { get; set; }
    [Column("customer_name")] public string? CustomerName { get; set; }
    [Column("customer_phone")] public string? CustomerPhone { get; set; }
    [Column("delivery_address")] public string? DeliveryAddress { get; set; }
    [Column("delivery_postcode")] public string? DeliveryPostcode { get; set; }
    [Column("subtotal")] public decimal Subtotal { get; set; }
    [Column("delivery_fee")] public decimal DeliveryFee { get; set; }
    [Column("discount_amount")] public decimal DiscountAmount { get; set; }
    [Column("promo_code")] public string? PromoCode { get; set; }
    [Column("total")] public decimal Total { get; set; }
    [Column("refunded_amount")] public decimal RefundedAmount { get; set; }
    [Column("refund_reason")] public string? RefundReason { get; set; }
    [Column("delivery_fee_refunded")] public bool DeliveryFeeRefunded { get; set; }
    [Column("notes")] public string? Notes { get; set; }
    [Column("table_number")] public string? TableNumber { get; set; }
    [Column("driver_name")] public string? DriverName { get; set; }
    [Column("printed")] public bool Printed { get; set; }
    [Column("created_at")] public DateTimeOffset CreatedAt { get; set; }
}

[Table("order_items")]
public class OrderItemRecord : BaseModel
{
    [PrimaryKey("id", false)] public Guid Id { get; set; }
    [Column("order_id")] public Guid OrderId { get; set; }
    [Column("menu_item_id")] public Guid? MenuItemId { get; set; }
    [Column("item_name_snapshot")] public string ItemNameSnapshot { get; set; } = string.Empty;
    [Column("quantity")] public int Quantity { get; set; }
    [Column("unit_price")] public decimal UnitPrice { get; set; }
    [Column("selected_modifiers")] public object? SelectedModifiers { get; set; }
    [Column("allergens_snapshot")] public string[]? AllergensSnapshot { get; set; }
    [Column("is_zero_rated_vat")] public bool IsZeroRatedVat { get; set; }
    [Column("line_total")] public decimal LineTotal { get; set; }
    [Column("is_refunded")] public bool IsRefunded { get; set; }
}

[Table("profiles")]
public class ProfileRecord : BaseModel
{
    [PrimaryKey("id", false)] public Guid Id { get; set; }
    [Column("full_name")] public string? FullName { get; set; }
    [Column("phone")] public string? Phone { get; set; }
    [Column("role")] public string Role { get; set; } = "customer";
    [Column("default_postcode")] public string? DefaultPostcode { get; set; }
    [Column("default_address")] public string? DefaultAddress { get; set; }
}

[Table("store_settings")]
public class StoreSettingsRecord : BaseModel
{
    [PrimaryKey("id", false)] public int Id { get; set; } = 1;
    [Column("store_name")] public string StoreName { get; set; } = "iPOS Takeaway";
    [Column("address_line1")] public string AddressLine1 { get; set; } = "1 High Street";
    [Column("city")] public string City { get; set; } = "London";
    [Column("postcode")] public string Postcode { get; set; } = "SW1A 1AA";
    [Column("phone")] public string Phone { get; set; } = "020 7946 0000";
    [Column("currency_symbol")] public string CurrencySymbol { get; set; } = "£";
    [Column("vat_rate")] public decimal VatRate { get; set; } = 0.20m;
    [Column("default_delivery_fee")] public decimal DefaultDeliveryFee { get; set; } = 2.00m;
    [Column("free_delivery_over")] public decimal FreeDeliveryOver { get; set; } = 0.00m;
    [Column("minimum_delivery_order")] public decimal MinimumDeliveryOrder { get; set; } = 10.00m;
    [Column("max_delivery_miles")] public double MaxDeliveryMiles { get; set; } = 5.0;
    [Column("busy_mode")] public string BusyMode { get; set; } = "normal";
    [Column("busy_extra_minutes")] public int BusyExtraMinutes { get; set; } = 15;
    [Column("opening_hours")] public object? OpeningHours { get; set; }
    [Column("loyalty_enabled")] public bool LoyaltyEnabled { get; set; } = true;
    [Column("loyalty_points_per_pound")] public int LoyaltyPointsPerPound { get; set; } = 1;
    [Column("sms_notifications_enabled")] public bool SmsNotificationsEnabled { get; set; } = true;
    [Column("half_and_half_rule")] public string HalfAndHalfRule { get; set; } = "highest_half";
    [Column("enable_online_service_fee")] public bool EnableOnlineServiceFee { get; set; }
    [Column("online_service_fee_percent")] public decimal OnlineServiceFeePercent { get; set; } = 3.50m;
    [Column("online_service_fee_min")] public decimal OnlineServiceFeeMin { get; set; } = 0.50m;
}

[Table("promo_codes")]
public class PromoCodeRecord : BaseModel
{
    [PrimaryKey("id", false)] public Guid Id { get; set; }
    [Column("code")] public string Code { get; set; } = string.Empty;
    [Column("description")] public string? Description { get; set; }
    [Column("discount_type")] public string DiscountType { get; set; } = "percentage";
    [Column("discount_value")] public decimal DiscountValue { get; set; }
    [Column("min_order_amount")] public decimal MinOrderAmount { get; set; }
    [Column("is_active")] public bool IsActive { get; set; } = true;
    [Column("expires_at")] public DateTimeOffset? ExpiresAt { get; set; }
    [Column("usage_count")] public int UsageCount { get; set; }
}

[Table("loyalty_accounts")]
public class LoyaltyAccountRecord : BaseModel
{
    [PrimaryKey("phone", false)] public string Phone { get; set; } = string.Empty;
    [Column("customer_name")] public string? CustomerName { get; set; }
    [Column("points")] public int Points { get; set; }
    [Column("lifetime_points")] public int LifetimePoints { get; set; }
    [Column("updated_at")] public DateTimeOffset UpdatedAt { get; set; }
}

[Table("notification_logs")]
public class NotificationLogRecord : BaseModel
{
    [PrimaryKey("id", false)] public Guid Id { get; set; }
    [Column("order_id")] public Guid? OrderId { get; set; }
    [Column("order_number")] public int OrderNumber { get; set; }
    [Column("channel")] public string Channel { get; set; } = "sms";
    [Column("recipient_phone")] public string RecipientPhone { get; set; } = string.Empty;
    [Column("message")] public string Message { get; set; } = string.Empty;
    [Column("status")] public string Status { get; set; } = "sent";
    [Column("created_at")] public DateTimeOffset CreatedAt { get; set; }
}

[Table("restaurants")]
public class RestaurantRecord : BaseModel
{
    [PrimaryKey("id", false)] public Guid Id { get; set; }
    [Column("slug")] public string Slug { get; set; } = string.Empty;
    [Column("name")] public string Name { get; set; } = string.Empty;
    [Column("tagline")] public string? Tagline { get; set; }
    [Column("cuisines")] public string[]? Cuisines { get; set; }
    [Column("address_line1")] public string AddressLine1 { get; set; } = "1 High Street";
    [Column("city")] public string City { get; set; } = "London";
    [Column("postcode")] public string Postcode { get; set; } = "SW1A 1AA";
    [Column("latitude")] public double Latitude { get; set; } = 51.5014;
    [Column("longitude")] public double Longitude { get; set; } = -0.1419;
    [Column("phone")] public string? Phone { get; set; }
    [Column("banner_gradient")] public string? BannerGradient { get; set; }
    [Column("rating")] public decimal Rating { get; set; } = 4.8m;
    [Column("review_count")] public int ReviewCount { get; set; }
    [Column("fsa_hygiene_rating")] public int FsaHygieneRating { get; set; } = 5;
    [Column("default_delivery_fee")] public decimal DefaultDeliveryFee { get; set; } = 2.00m;
    [Column("free_delivery_over")] public decimal FreeDeliveryOver { get; set; } = 25.00m;
    [Column("minimum_delivery_order")] public decimal MinimumDeliveryOrder { get; set; } = 10.00m;
    [Column("max_delivery_miles")] public double MaxDeliveryMiles { get; set; } = 5.0;
    [Column("estimated_delivery_minutes")] public int EstimatedDeliveryMinutes { get; set; } = 30;
    [Column("busy_mode")] public string BusyMode { get; set; } = "normal";
    [Column("busy_extra_minutes")] public int BusyExtraMinutes { get; set; } = 15;
    [Column("stripe_account_id")] public string? StripeAccountId { get; set; }
    [Column("stripe_onboarding_complete")] public bool StripeOnboardingComplete { get; set; }
    [Column("platform_fee_percent")] public decimal PlatformFeePercent { get; set; } = 3.00m;
    [Column("subscription_plan")] public string SubscriptionPlan { get; set; } = "pro_epos";
    [Column("is_active")] public bool IsActive { get; set; } = true;
    [Column("is_featured")] public bool IsFeatured { get; set; }
    [Column("created_at")] public DateTimeOffset CreatedAt { get; set; }
}

[Table("reviews")]
public class ReviewRecord : BaseModel
{
    [PrimaryKey("id", false)] public Guid Id { get; set; }
    [Column("restaurant_id")] public Guid RestaurantId { get; set; }
    [Column("order_id")] public Guid? OrderId { get; set; }
    [Column("customer_name")] public string CustomerName { get; set; } = string.Empty;
    [Column("rating")] public int Rating { get; set; } = 5;
    [Column("comment")] public string? Comment { get; set; }
    [Column("created_at")] public DateTimeOffset CreatedAt { get; set; }
}

using System.Text.Json.Serialization;

namespace iPOS.Shared.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum UserRole
{
    Customer,
    Cashier,
    Kitchen,
    Admin,
    SuperAdmin
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderSource
{
    PosWalkin,
    PosPhone,
    WebStorefront
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FulfillmentType
{
    Collection,
    Delivery
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderStatus
{
    AwaitingPayment,
    Pending,
    Preparing,
    Ready,
    OutForDelivery,
    Completed,
    Cancelled
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentMethod
{
    Cash,
    CardTerminal,
    StripeOnline
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentStatus
{
    Unpaid,
    Paid,
    PartiallyRefunded,
    Refunded
}

public static class EnumDbExtensions
{
    public static string ToDbValue(this UserRole role) => role switch
    {
        UserRole.Customer => "customer",
        UserRole.Cashier => "cashier",
        UserRole.Kitchen => "kitchen",
        UserRole.Admin => "admin",
        UserRole.SuperAdmin => "super_admin",
        _ => "customer"
    };

    public static UserRole ParseUserRole(string? value) => value?.ToLowerInvariant() switch
    {
        "cashier" => UserRole.Cashier,
        "kitchen" => UserRole.Kitchen,
        "admin" => UserRole.Admin,
        "super_admin" => UserRole.SuperAdmin,
        _ => UserRole.Customer
    };

    public static string ToDbValue(this OrderSource source) => source switch
    {
        OrderSource.PosWalkin => "pos_walkin",
        OrderSource.PosPhone => "pos_phone",
        OrderSource.WebStorefront => "web_storefront",
        _ => "web_storefront"
    };

    public static OrderSource ParseOrderSource(string? value) => value?.ToLowerInvariant() switch
    {
        "pos_walkin" => OrderSource.PosWalkin,
        "pos_phone" => OrderSource.PosPhone,
        _ => OrderSource.WebStorefront
    };

    public static string ToDbValue(this FulfillmentType type) => type switch
    {
        FulfillmentType.Delivery => "delivery",
        _ => "collection"
    };

    public static FulfillmentType ParseFulfillmentType(string? value) => value?.ToLowerInvariant() switch
    {
        "delivery" => FulfillmentType.Delivery,
        _ => FulfillmentType.Collection
    };

    public static string ToDbValue(this OrderStatus status) => status switch
    {
        OrderStatus.AwaitingPayment => "awaiting_payment",
        OrderStatus.Pending => "pending",
        OrderStatus.Preparing => "preparing",
        OrderStatus.Ready => "ready",
        OrderStatus.OutForDelivery => "out_for_delivery",
        OrderStatus.Completed => "completed",
        OrderStatus.Cancelled => "cancelled",
        _ => "pending"
    };

    public static OrderStatus ParseOrderStatus(string? value) => value?.ToLowerInvariant() switch
    {
        "awaiting_payment" => OrderStatus.AwaitingPayment,
        "pending" => OrderStatus.Pending,
        "preparing" => OrderStatus.Preparing,
        "ready" => OrderStatus.Ready,
        "out_for_delivery" => OrderStatus.OutForDelivery,
        "completed" => OrderStatus.Completed,
        "cancelled" => OrderStatus.Cancelled,
        _ => OrderStatus.Pending
    };

    public static string ToDbValue(this PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "cash",
        PaymentMethod.CardTerminal => "card_terminal",
        PaymentMethod.StripeOnline => "stripe_online",
        _ => "cash"
    };

    public static PaymentMethod ParsePaymentMethod(string? value) => value?.ToLowerInvariant() switch
    {
        "cash" => PaymentMethod.Cash,
        "card_terminal" => PaymentMethod.CardTerminal,
        _ => PaymentMethod.StripeOnline
    };

    public static string ToDbValue(this PaymentStatus status) => status switch
    {
        PaymentStatus.Paid => "paid",
        PaymentStatus.PartiallyRefunded => "partially_refunded",
        PaymentStatus.Refunded => "refunded",
        _ => "unpaid"
    };

    public static PaymentStatus ParsePaymentStatus(string? value) => value?.ToLowerInvariant() switch
    {
        "paid" => PaymentStatus.Paid,
        "partially_refunded" => PaymentStatus.PartiallyRefunded,
        "refunded" => PaymentStatus.Refunded,
        _ => PaymentStatus.Unpaid
    };

    public static string ToDisplayLabel(this OrderStatus status) => status switch
    {
        OrderStatus.AwaitingPayment => "Awaiting Payment",
        OrderStatus.Pending => "Pending",
        OrderStatus.Preparing => "Preparing",
        OrderStatus.Ready => "Ready",
        OrderStatus.OutForDelivery => "Out for Delivery",
        OrderStatus.Completed => "Completed",
        OrderStatus.Cancelled => "Cancelled",
        _ => status.ToString()
    };
}

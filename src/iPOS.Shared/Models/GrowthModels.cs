using System.Text.Json.Serialization;

namespace iPOS.Shared.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DiscountType
{
    Percentage,
    Fixed
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StoreBusyMode
{
    Normal,
    Busy,
    Paused
}

public sealed class PromoCode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DiscountType DiscountType { get; set; } = DiscountType.Percentage;
    public decimal DiscountValue { get; set; }
    public decimal MinOrderAmount { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? ExpiresAt { get; set; }
    public int UsageCount { get; set; }
}

public sealed class DayOpeningHours
{
    public DayOfWeek Day { get; set; }
    public bool IsOpen { get; set; } = true;
    public string OpenTime { get; set; } = "11:00";
    public string CloseTime { get; set; } = "23:00";

    public static List<DayOpeningHours> CreateDefaultUkTakeawayWeek() =>
    [
        new() { Day = DayOfWeek.Monday,    IsOpen = true, OpenTime = "16:00", CloseTime = "23:00" },
        new() { Day = DayOfWeek.Tuesday,   IsOpen = true, OpenTime = "16:00", CloseTime = "23:00" },
        new() { Day = DayOfWeek.Wednesday, IsOpen = true, OpenTime = "16:00", CloseTime = "23:00" },
        new() { Day = DayOfWeek.Thursday,  IsOpen = true, OpenTime = "16:00", CloseTime = "23:00" },
        new() { Day = DayOfWeek.Friday,    IsOpen = true, OpenTime = "16:00", CloseTime = "23:59" },
        new() { Day = DayOfWeek.Saturday,  IsOpen = true, OpenTime = "12:00", CloseTime = "23:59" },
        new() { Day = DayOfWeek.Sunday,    IsOpen = true, OpenTime = "12:00", CloseTime = "23:00" }
    ];
}

public sealed class LoyaltyAccount
{
    public string Phone { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public int Points { get; set; }
    public int LifetimePoints { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class NotificationLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? OrderId { get; set; }
    public int OrderNumber { get; set; }
    public string Channel { get; set; } = "sms";
    public string RecipientPhone { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Status { get; set; } = "demo_logged";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

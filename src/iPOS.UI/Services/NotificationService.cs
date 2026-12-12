using System.Net.Http.Headers;
using System.Net.Http.Json;
using iPOS.Shared.Enums;
using iPOS.Shared.Models;

namespace iPOS.Client.Services;

public sealed class NotificationService
{
    private readonly HttpClient _http;
    private readonly AppSettings _settings;
    private readonly SupabaseService _supabase;

    public NotificationService(HttpClient http, AppSettings settings, SupabaseService supabase)
    {
        _http = http;
        _settings = settings;
        _supabase = supabase;
    }

    private string ApiPrefix =>
        string.IsNullOrWhiteSpace(_settings.WebhookApi.BaseUrl)
            ? string.Empty
            : _settings.WebhookApi.BaseUrl.TrimEnd('/');

    public async Task<NotificationLog?> SendOrderStatusUpdateAsync(Order order)
    {
        if (!_settings.Store.SmsNotificationsEnabled || string.IsNullOrWhiteSpace(order.CustomerPhone))
            return null;

        if (order.Status is not (OrderStatus.Preparing or OrderStatus.Ready or OrderStatus.OutForDelivery or OrderStatus.Completed))
            return null;

        var channel = string.IsNullOrWhiteSpace(_settings.Store.NotificationChannel)
            ? "sms"
            : _settings.Store.NotificationChannel;

        var log = new NotificationLog
        {
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            Channel = channel,
            RecipientPhone = order.CustomerPhone,
            Message = $"{_settings.Store.StoreName}: Order #{order.OrderNumber} is now {order.Status.ToDisplayLabel()}.",
            Status = "demo_logged",
            CreatedAt = DateTimeOffset.UtcNow
        };

        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{ApiPrefix}/api/notifications/order-status")
            {
                Content = JsonContent.Create(new
                {
                    orderId = order.Id.ToString(),
                    orderNumber = order.OrderNumber,
                    customerPhone = order.CustomerPhone,
                    customerName = order.CustomerName,
                    status = order.Status.ToDbValue(),
                    fulfillmentType = order.FulfillmentType.ToDbValue(),
                    storeName = _settings.Store.StoreName,
                    channel
                })
            };
            var jwt = _supabase.RawClient?.Auth.CurrentSession?.AccessToken;
            if (!string.IsNullOrWhiteSpace(jwt))
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);

            var resp = await _http.SendAsync(req);

            if (resp.IsSuccessStatusCode)
            {
                var result = await resp.Content.ReadFromJsonAsync<NotificationApiResult>();
                if (result is not null)
                {
                    log.RecipientPhone = result.RecipientPhone ?? log.RecipientPhone;
                    log.Message = result.Message ?? log.Message;
                    log.Status = result.Status ?? log.Status;
                    log.Channel = result.Channel ?? log.Channel;
                }
            }
        }
        catch
        {
            // Keep local demo log if offline
        }

        await _supabase.LogNotificationAsync(log);
        return log;
    }

    private sealed class NotificationApiResult
    {
        public bool Sent { get; set; }
        public string? Channel { get; set; }
        public string? RecipientPhone { get; set; }
        public string? Message { get; set; }
        public string? Status { get; set; }
    }
}

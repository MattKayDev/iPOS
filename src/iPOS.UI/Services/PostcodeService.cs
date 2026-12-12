using System.Net.Http.Json;
using iPOS.Shared.DTOs;
using iPOS.Shared.Services;

namespace iPOS.Client.Services;

public sealed class PostcodeService
{
    private readonly HttpClient _http;
    private readonly AppSettings _settings;
    private static int _localDemoSeq = 1050;

    public PostcodeService(HttpClient http, AppSettings settings)
    {
        _http = http;
        _settings = settings;
    }

    private string ApiPrefix =>
        string.IsNullOrWhiteSpace(_settings.WebhookApi.BaseUrl)
            ? string.Empty
            : _settings.WebhookApi.BaseUrl.TrimEnd('/');

    public async Task<DeliveryQuoteResponse> GetDeliveryQuoteAsync(string postcode)
    {
        if (!UkPostcodeValidator.IsValid(postcode))
        {
            return new DeliveryQuoteResponse
            {
                Deliverable = false,
                NormalizedPostcode = postcode.Trim().ToUpperInvariant(),
                Message = "Please enter a valid UK postcode (e.g. SW1A 1AA)."
            };
        }

        var normalized = UkPostcodeValidator.Normalize(postcode);

        try
        {
            var resp = await _http.PostAsJsonAsync(
                $"{ApiPrefix}/api/delivery/quote",
                new DeliveryQuoteRequest
                {
                    Postcode = normalized,
                    ShopPostcode = _settings.Store.Postcode,
                    MaxDeliveryMiles = _settings.Store.MaxDeliveryMiles
                });

            if (resp.IsSuccessStatusCode)
            {
                var quote = await resp.Content.ReadFromJsonAsync<DeliveryQuoteResponse>();
                if (quote is not null) return quote;
            }
        }
        catch
        {
            // Fallback for standalone Blazor WASM preview without WebhookServer running
        }

        return new DeliveryQuoteResponse
        {
            Deliverable = true,
            NormalizedPostcode = normalized,
            DistanceMiles = 1.4,
            DeliveryFee = 1.50m,
            MinimumOrderAmount = 10.00m,
            EstimatedMinutes = 25,
            Message = $"We deliver to {normalized} (local demo quote)."
        };
    }

    public async Task<AddressLookupResponse> LookupStreetsByPostcodeAsync(string postcode)
    {
        if (!UkPostcodeValidator.IsValid(postcode))
        {
            return new AddressLookupResponse
            {
                Found = false,
                NormalizedPostcode = postcode.Trim().ToUpperInvariant(),
                Message = "Please enter a valid UK postcode (e.g. SW1A 1AA)."
            };
        }

        var normalized = UkPostcodeValidator.Normalize(postcode);

        try
        {
            var resp = await _http.PostAsJsonAsync(
                $"{ApiPrefix}/api/delivery/lookup",
                new DeliveryQuoteRequest { Postcode = normalized });

            if (resp.IsSuccessStatusCode)
            {
                var lookup = await resp.Content.ReadFromJsonAsync<AddressLookupResponse>();
                if (lookup is not null) return lookup;
            }
        }
        catch
        {
            // Fallback when WebhookServer is not running
        }

        return new AddressLookupResponse
        {
            Found = false,
            NormalizedPostcode = normalized,
            Message = "Unable to reach postcode lookup service. Please enter your street manually."
        };
    }

    public async Task<CreatePaymentIntentResponse?> CreatePaymentIntentAsync(CreatePaymentIntentRequest request)
    {
        try
        {
            var resp = await _http.PostAsJsonAsync($"{ApiPrefix}/api/checkout/create-intent", request);
            if (resp.IsSuccessStatusCode)
            {
                return await resp.Content.ReadFromJsonAsync<CreatePaymentIntentResponse>();
            }
        }
        catch
        {
            // Fallback to local demo checkout if WebhookServer is not running
        }

        return new CreatePaymentIntentResponse
        {
            OrderId = Guid.NewGuid(),
            OrderNumber = Interlocked.Increment(ref _localDemoSeq),
            ClientSecret = "pi_demo_local_secret",
            PaymentIntentId = $"pi_demo_{Guid.NewGuid():N}",
            IsDemo = true
        };
    }
}

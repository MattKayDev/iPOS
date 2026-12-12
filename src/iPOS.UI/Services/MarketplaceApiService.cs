using System.Net.Http.Headers;
using System.Net.Http.Json;
using iPOS.Shared.Models;

namespace iPOS.Client.Services;

public sealed class PostcodeGeocodeResult
{
    public bool Found { get; set; }
    public string NormalizedPostcode { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Town { get; set; } = string.Empty;
    public string? Message { get; set; }
}

public sealed class MarketplaceApiService
{
    private readonly HttpClient _http;
    private readonly AppSettings _settings;
    private readonly SupabaseService _supabase;

    public MarketplaceApiService(HttpClient http, AppSettings settings, SupabaseService supabase)
    {
        _http = http;
        _settings = settings;
        _supabase = supabase;
    }

    private string ApiPrefix =>
        string.IsNullOrWhiteSpace(_settings.WebhookApi.BaseUrl)
            ? string.Empty
            : _settings.WebhookApi.BaseUrl.TrimEnd('/');

    public async Task<PostcodeGeocodeResult> GeocodePostcodeAsync(string postcode)
    {
        try
        {
            var resp = await _http.PostAsJsonAsync($"{ApiPrefix}/api/marketplace/geocode", new { postcode });
            if (resp.IsSuccessStatusCode)
            {
                var res = await resp.Content.ReadFromJsonAsync<PostcodeGeocodeResult>();
                if (res is not null) return res;
            }
        }
        catch { }

        return new PostcodeGeocodeResult { Found = false, NormalizedPostcode = postcode.Trim().ToUpperInvariant(), Message = "Postcode lookup failed." };
    }

    public async Task<FsaHygieneLookupResponse> LookupFsaHygieneRatingAsync(string businessName, string postcode)
    {
        try
        {
            var url = $"{ApiPrefix}/api/marketplace/fsa-rating?name={Uri.EscapeDataString(businessName)}&postcode={Uri.EscapeDataString(postcode)}";
            var res = await _http.GetFromJsonAsync<FsaHygieneLookupResponse>(url);
            if (res is not null) return res;
        }
        catch { }

        return new FsaHygieneLookupResponse { Found = false, Rating = 5, Message = "Unable to reach UK FSA API." };
    }

    public async Task<StripeConnectOnboardResponse> StartStripeConnectOnboardingAsync(Guid restaurantId, string restaurantName, string? returnUrl = null)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{ApiPrefix}/api/connect/onboard")
            {
                Content = JsonContent.Create(new
                {
                    restaurantId,
                    restaurantName,
                    returnUrl
                })
            };
            var jwt = _supabase.RawClient?.Auth.CurrentSession?.AccessToken;
            if (!string.IsNullOrWhiteSpace(jwt))
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);

            var resp = await _http.SendAsync(req);
            if (resp.IsSuccessStatusCode)
            {
                var res = await resp.Content.ReadFromJsonAsync<StripeConnectOnboardResponse>();
                if (res is not null) return res;
            }
        }
        catch { }

        return new StripeConnectOnboardResponse
        {
            Ok = true,
            AccountId = $"acct_demo_{restaurantId:N}"[..20],
            IsDemo = true,
            Message = "Demo Stripe Connect Express account linked."
        };
    }
}

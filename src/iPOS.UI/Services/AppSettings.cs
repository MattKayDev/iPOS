using iPOS.Shared.Models;

namespace iPOS.Client.Services;

public sealed class AppSettings
{
    public DeploymentProfile Profile { get; set; } = DeploymentProfile.Marketplace;
    public bool EnableLocalKds { get; set; } = true;
    public AppFeatures? FeaturesOverride { get; set; }

    public SupabaseSettings Supabase { get; set; } = new();
    public WebhookApiSettings WebhookApi { get; set; } = new();
    public StripeSettings Stripe { get; set; } = new();
    public StoreConfig Store { get; set; } = new();

    public AppFeatures Features => FeaturesOverride ?? AppFeatures.FromProfile(Profile, EnableLocalKds);

    public bool IsOfflineKiosk => Profile == DeploymentProfile.KioskOffline;

    public bool IsDemoMode =>
        !IsOfflineKiosk &&
        (string.IsNullOrWhiteSpace(Supabase.Url) ||
         string.IsNullOrWhiteSpace(Supabase.AnonKey));

    public string DefaultLandingRoute => Profile switch
    {
        DeploymentProfile.KioskOffline => "pos",
        DeploymentProfile.StandaloneCloud => "order",
        _ => "marketplace"
    };
}

public sealed class SupabaseSettings
{
    public string Url { get; set; } = string.Empty;
    public string AnonKey { get; set; } = string.Empty;
}

public sealed class WebhookApiSettings
{
    public string BaseUrl { get; set; } = string.Empty;
}

public sealed class StripeSettings
{
    public string PublishableKey { get; set; } = string.Empty;
}

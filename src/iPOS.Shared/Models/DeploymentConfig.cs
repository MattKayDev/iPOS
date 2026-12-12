namespace iPOS.Shared.Models;

/// <summary>
/// Controls which capabilities and modules are visible and active for a deployment.
/// Preserves all Cloud, Storefront, and Multi-Restaurant Marketplace features while
/// letting standalone offline takeaways run a clean, focused POS kiosk.
/// </summary>
public enum DeploymentProfile
{
    /// <summary>
    /// Full multi-restaurant marketplace + direct storefront + POS + KDS + Platform Super-Admin.
    /// </summary>
    Marketplace = 0,

    /// <summary>
    /// Single cloud-connected takeaway with online ordering storefront, POS, KDS, and Admin.
    /// </summary>
    StandaloneCloud = 1,

    /// <summary>
    /// Offline-first standalone tablet / Raspberry Pi till: POS + Order History + Admin + optional local KDS.
    /// Marketplace, online storefront, and customer self-order kiosk are hidden.
    /// </summary>
    KioskOffline = 2
}

/// <summary>
/// Granular feature flags resolved from <see cref="DeploymentProfile"/> with optional overrides.
/// </summary>
public sealed class AppFeatures
{
    public bool EnableMarketplace { get; set; } = true;
    public bool EnableOnlineStorefront { get; set; } = true;
    public bool EnableCustomerSelfOrderKiosk { get; set; } = false;
    public bool EnablePos { get; set; } = true;
    public bool EnableKds { get; set; } = true;
    public bool EnableOrderHistory { get; set; } = true;
    public bool EnableAdmin { get; set; } = true;
    public bool EnablePlatformAdmin { get; set; } = true;
    public bool EnableCloudSync { get; set; } = true;
    public bool EnableStripePayments { get; set; } = true;
    public bool EnableSmsNotifications { get; set; } = true;
    public bool EnableLocalPrinter { get; set; } = true;

    public static AppFeatures FromProfile(DeploymentProfile profile, bool? enableLocalKds = null) =>
        profile switch
        {
            DeploymentProfile.KioskOffline => new AppFeatures
            {
                EnableMarketplace = false,
                EnableOnlineStorefront = false,
                EnableCustomerSelfOrderKiosk = false,
                EnablePos = true,
                EnableKds = enableLocalKds ?? true,
                EnableOrderHistory = true,
                EnableAdmin = true,
                EnablePlatformAdmin = false,
                EnableCloudSync = false,
                EnableStripePayments = false,
                EnableSmsNotifications = false,
                EnableLocalPrinter = true
            },
            DeploymentProfile.StandaloneCloud => new AppFeatures
            {
                EnableMarketplace = false,
                EnableOnlineStorefront = true,
                EnableCustomerSelfOrderKiosk = false,
                EnablePos = true,
                EnableKds = enableLocalKds ?? true,
                EnableOrderHistory = true,
                EnableAdmin = true,
                EnablePlatformAdmin = false,
                EnableCloudSync = true,
                EnableStripePayments = true,
                EnableSmsNotifications = true,
                EnableLocalPrinter = true
            },
            _ => new AppFeatures
            {
                EnableMarketplace = true,
                EnableOnlineStorefront = true,
                EnableCustomerSelfOrderKiosk = false,
                EnablePos = true,
                EnableKds = enableLocalKds ?? true,
                EnableOrderHistory = true,
                EnableAdmin = true,
                EnablePlatformAdmin = true,
                EnableCloudSync = true,
                EnableStripePayments = true,
                EnableSmsNotifications = true,
                EnableLocalPrinter = true
            }
        };
}

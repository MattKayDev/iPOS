using iPOS.Client.Services;
using iPOS.LocalData;
using iPOS.Printing;
using iPOS.Shared.Models;
using iPOS.Shared.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging;
using MudBlazor.Services;

namespace iPOS.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>();

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        // Standalone Offline Kiosk profile:
        // POS + Order History + Admin + optional local KDS (Marketplace, Online Storefront & Self-Order Kiosk hidden)
        var appSettings = new AppSettings
        {
            Profile = DeploymentProfile.KioskOffline,
            EnableLocalKds = true,
            Store = new StoreConfig
            {
                StoreName = "iPOS Takeaway",
                CurrencySymbol = "£",
                VatRate = 0.20m
            }
        };
        builder.Services.AddSingleton(appSettings);

        // Crash-safe local SQLite WAL database on device flash storage
        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "ipos_kiosk.db");
        builder.Services.AddSingleton(new SqliteDatabaseContext(dbPath));
        builder.Services.AddSingleton<IAppStorageService, SqliteAppStorageService>();
        builder.Services.AddSingleton<SqlitePrintQueueRepository>();
        builder.Services.AddSingleton<StoreAndForwardSyncService>();
        builder.Services.AddSingleton<IPaymentTerminalService, StandaloneExternalTerminalService>();

        // Universal Thermal Printer Hub (LAN TCP/9100 + Android Bluetooth SPP + DryRun)
        builder.Services.AddSingleton<IReceiptPrinterTransport, NetworkTcpPrinterTransport>();
        builder.Services.AddSingleton<IReceiptPrinterTransport, DryRunPrinterTransport>();
#if ANDROID
        builder.Services.AddSingleton<IReceiptPrinterTransport, Platforms.Android.AndroidBluetoothPrinterTransport>();
#endif
        builder.Services.AddSingleton<ReceiptPrintHub>();
        builder.Services.AddSingleton<IPrinterSetupService, MauiPrinterSetupService>();

        // Shared UI & Application Services
        builder.Services.AddScoped(_ => new HttpClient { Timeout = TimeSpan.FromSeconds(6) });
        builder.Services.AddMudServices(config =>
        {
            config.SnackbarConfiguration.PositionClass = MudBlazor.Defaults.Classes.Position.TopCenter;
            config.SnackbarConfiguration.PreventDuplicates = true;
            config.SnackbarConfiguration.MaxDisplayedSnackbars = 2;
            config.SnackbarConfiguration.VisibleStateDuration = 2200;
        });

        builder.Services.AddAuthorizationCore();
        builder.Services.AddScoped<SupabaseService>();
        builder.Services.AddScoped<SupabaseAuthStateProvider>();
        builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<SupabaseAuthStateProvider>());
        builder.Services.AddScoped<CartStateService>();
        builder.Services.AddScoped<PostcodeService>();
        builder.Services.AddScoped<NotificationService>();
        builder.Services.AddScoped<MarketplaceApiService>();

        return builder.Build();
    }
}

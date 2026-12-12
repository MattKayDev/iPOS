using Blazored.LocalStorage;
using iPOS.Client;
using iPOS.Client.Services;
using iPOS.Shared.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var appSettings = new AppSettings();
builder.Configuration.Bind(appSettings);
builder.Services.AddSingleton(appSettings);

builder.Services.AddScoped(_ => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
});

builder.Services.AddMudServices(config =>
{
    config.SnackbarConfiguration.PositionClass = MudBlazor.Defaults.Classes.Position.TopCenter;
    config.SnackbarConfiguration.PreventDuplicates = true;
    config.SnackbarConfiguration.MaxDisplayedSnackbars = 2;
    config.SnackbarConfiguration.VisibleStateDuration = 2200;
});
builder.Services.AddBlazoredLocalStorage();
builder.Services.AddScoped<IAppStorageService, BrowserAppStorageService>();
builder.Services.AddScoped<IPrinterSetupService, WebPrinterSetupService>();
builder.Services.AddScoped<IPaymentTerminalService, StandaloneExternalTerminalService>();

builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<SupabaseService>();
builder.Services.AddScoped<SupabaseAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<SupabaseAuthStateProvider>());
builder.Services.AddScoped<CartStateService>();
builder.Services.AddScoped<PostcodeService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<MarketplaceApiService>();

await builder.Build().RunAsync();

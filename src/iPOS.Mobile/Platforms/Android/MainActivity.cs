using Android.App;
using Android.App.Admin;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Views;

namespace iPOS.Mobile;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
                           ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density,
    ScreenOrientation = ScreenOrientation.Landscape)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // Keep tablet screen awake at the takeaway counter
        Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
        ApplyImmersiveKioskUi();
        TryEnableDeviceOwnerLockTask();
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus)
        {
            ApplyImmersiveKioskUi();
        }
    }

    private void ApplyImmersiveKioskUi()
    {
        if (Window is null) return;
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            if (!OperatingSystem.IsAndroidVersionAtLeast(35))
            {
#pragma warning disable CA1422
                Window.SetDecorFitsSystemWindows(false);
#pragma warning restore CA1422
            }
            var controller = Window.InsetsController;
            if (controller is not null)
            {
                controller.Hide(WindowInsets.Type.StatusBars() | WindowInsets.Type.NavigationBars());
                controller.SystemBarsBehavior = (int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe;
            }
        }
    }

    /// <summary>
    /// Automatically engages Android Enterprise Dedicated Device (LockTask) kiosk mode
    /// when this tablet has been provisioned as Device Owner via ADB or QR provisioning.
    /// </summary>
    private void TryEnableDeviceOwnerLockTask()
    {
        try
        {
            if (GetSystemService(Context.DevicePolicyService) is DevicePolicyManager dpm &&
                !string.IsNullOrWhiteSpace(PackageName) &&
                dpm.IsDeviceOwnerApp(PackageName))
            {
                StartLockTask();
            }
        }
        catch
        {
            // Non-Device-Owner test tablets simply run in standard immersive fullscreen
        }
    }
}

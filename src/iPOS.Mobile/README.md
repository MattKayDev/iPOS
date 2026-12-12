# iPOS Mobile — Offline Android Tablet Kiosk (.NET 10 MAUI Blazor Hybrid)

Runs the full iPOS POS Till, Order History & Refunds, Admin Settings/Menu, and optional local KDS **100% offline** on low-powered Android tablets (Android 7.0 / API 24+, ARM64 / ARMv7).

Marketplace, Online Storefront, and Customer Self-Order Kiosk are hidden by default via `DeploymentProfile.KioskOffline`.

## Hardware Compatibility Note
- **7" TCL Tablet (Android 9–14, ARM):** Fully supported for native `.apk` installation, SQLite WAL storage, LAN/Bluetooth thermal printing, and Device Owner Kiosk Mode.
- **Tesco Hudl 2 (Android 5.1 / API 22, Intel Atom x86):** Below .NET 10 MAUI's Android 7.0 (API 24) minimum; can still test the offline UI in Chrome/PWA mode.

## One-Time Mac Setup to Build & Install the APK
```bash
# 1. Install OpenJDK 17 (required by Android SDK)
brew install --cask temurin@17

# 2. Let .NET MAUI install the Android SDK & platform tools automatically
dotnet build src/iPOS.Mobile/iPOS.Mobile.csproj -t:InstallAndroidDependencies \
  -f net10.0-android \
  -p:AndroidSdkDirectory="$HOME/Library/Android/sdk" \
  -p:AcceptAndroidSDKLicenses=True
```

## Deploy Directly to Your 7" TCL Tablet (USB Debugging Enabled)
```bash
dotnet build src/iPOS.Mobile/iPOS.Mobile.csproj -t:Run -f net10.0-android \
  -p:AndroidSdkDirectory="$HOME/Library/Android/sdk"
```

## Optional: Lock Tablet as a Commercial Dedicated Kiosk (£0/month)
On a factory-reset Android 8+ tablet (before adding any Google account), enable USB Debugging, install the APK, and run:
```bash
adb shell dpm set-device-owner com.mattkaydev.ipos.kiosk/crc64...DeviceAdminReceiver
```
Once provisioned as Device Owner, `MainActivity` automatically engages **LockTask Mode** so the tablet boots straight into iPOS, hides system navigation bars, and cannot be exited or factory-wiped without your remote unlock.

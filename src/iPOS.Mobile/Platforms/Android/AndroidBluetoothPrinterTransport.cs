using Android.Bluetooth;
using iPOS.Printing;
using Java.Util;

namespace iPOS.Mobile.Platforms.Android;

/// <summary>
/// Native Android Bluetooth SPP (Serial Port Profile) transport for any paired 58mm/80mm
/// Bluetooth thermal receipt printer (Sunmi, Rongta, Munbyn, Xprinter, Star, generic).
/// </summary>
public sealed class AndroidBluetoothPrinterTransport : IReceiptPrinterTransport
{
    private static readonly UUID SppUuid = UUID.FromString("00001101-0000-1000-8000-00805F9B34FB")!;

    public PrinterConnectionType SupportedType => PrinterConnectionType.BluetoothSpp;

    public async Task<PrintResult> SendRawAsync(PrinterProfile profile, byte[] escPosBytes, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(profile.BluetoothAddress))
            return new PrintResult(false, "Bluetooth printer MAC address is not configured.");

        try
        {
            var manager = global::Android.App.Application.Context.GetSystemService(global::Android.Content.Context.BluetoothService) as BluetoothManager;
            var adapter = manager?.Adapter;
            if (adapter is null || !adapter.IsEnabled)
                return new PrintResult(false, "Bluetooth is disabled on this tablet.");

            var device = adapter.GetRemoteDevice(profile.BluetoothAddress.Trim().ToUpperInvariant());
            if (device is null)
                return new PrintResult(false, $"Bluetooth printer '{profile.BluetoothAddress}' not found. Pair it in Android Settings first.");

            using var socket = device.CreateRfcommSocketToServiceRecord(SppUuid);
            if (socket is null)
                return new PrintResult(false, "Could not open Bluetooth RFCOMM socket.");

            await Task.Run(() =>
            {
                socket.Connect();
                using var stream = socket.OutputStream;
                if (stream is null) throw new IOException("Bluetooth output stream unavailable.");
                stream.Write(escPosBytes, 0, escPosBytes.Length);
                stream.Flush();
            }, ct);

            return new PrintResult(true);
        }
        catch (Exception ex)
        {
            return new PrintResult(false, $"Bluetooth print error: {ex.Message}");
        }
    }
}

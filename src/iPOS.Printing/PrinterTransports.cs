using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace iPOS.Printing;

public sealed record PrintResult(bool Success, string? Error = null);

public interface IReceiptPrinterTransport
{
    PrinterConnectionType SupportedType { get; }
    Task<PrintResult> SendRawAsync(PrinterProfile profile, byte[] escPosBytes, CancellationToken ct = default);
}

/// <summary>
/// Sends raw ESC/POS bytes to any LAN/Wi-Fi thermal printer on TCP port 9100 (Epson, Star, Xprinter, Sunmi, etc.).
/// Works identically on Android tablets, Raspberry Pi, macOS, and Windows.
/// </summary>
public sealed class NetworkTcpPrinterTransport : IReceiptPrinterTransport
{
    public PrinterConnectionType SupportedType => PrinterConnectionType.NetworkTcp;

    public async Task<PrintResult> SendRawAsync(PrinterProfile profile, byte[] escPosBytes, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(profile.Host))
            return new PrintResult(false, "Printer IP address is not configured.");

        try
        {
            using var client = new TcpClient();
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(5));

            await client.ConnectAsync(profile.Host.Trim(), profile.Port > 0 ? profile.Port : 9100, timeoutCts.Token);
            await using var stream = client.GetStream();
            await stream.WriteAsync(escPosBytes, timeoutCts.Token);
            await stream.FlushAsync(timeoutCts.Token);
            return new PrintResult(true);
        }
        catch (Exception ex)
        {
            return new PrintResult(false, $"Network printer error ({profile.Host}:{profile.Port}): {ex.Message}");
        }
    }
}

/// <summary>
/// Sends raw ESC/POS bytes directly to a Linux/Pi USB printer device node (e.g. /dev/usb/lp0).
/// </summary>
public sealed class LinuxUsbDevicePrinterTransport : IReceiptPrinterTransport
{
    public PrinterConnectionType SupportedType => PrinterConnectionType.UsbRaw;

    public async Task<PrintResult> SendRawAsync(PrinterProfile profile, byte[] escPosBytes, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(profile.DevicePath))
            return new PrintResult(false, "USB device path is empty.");

        try
        {
            await File.WriteAllBytesAsync(profile.DevicePath, escPosBytes, ct);
            return new PrintResult(true);
        }
        catch (Exception ex)
        {
            return new PrintResult(false, $"USB printer error ({profile.DevicePath}): {ex.Message}");
        }
    }
}

/// <summary>
/// Dry-run printer transport for testing without physical hardware attached.
/// </summary>
public sealed class DryRunPrinterTransport : IReceiptPrinterTransport
{
    public PrinterConnectionType SupportedType => PrinterConnectionType.DryRunConsole;

    public Task<PrintResult> SendRawAsync(PrinterProfile profile, byte[] escPosBytes, CancellationToken ct = default)
    {
        Console.WriteLine($"[iPOS DryRun Printer] Rendered {escPosBytes.Length} ESC/POS bytes for {profile.Name} ({profile.PaperWidthMm}mm).");
        return Task.FromResult(new PrintResult(true));
    }
}

/// <summary>
/// Fast parallel LAN scanner that discovers ESC/POS thermal printers listening on TCP port 9100.
/// </summary>
public static class LocalSubnetPrinterScanner
{
    public static async Task<List<string>> DiscoverPort9100PrintersAsync(CancellationToken ct = default)
    {
        var prefix = GetLocalIpv4SubnetPrefix();
        if (prefix is null) return [];

        var found = new List<string>();
        var gate = new object();
        var tasks = Enumerable.Range(1, 254).Select(async host =>
        {
            var ip = $"{prefix}.{host}";
            try
            {
                using var tcp = new TcpClient();
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(450);
                await tcp.ConnectAsync(ip, 9100, cts.Token);
                lock (gate) found.Add(ip);
            }
            catch
            {
                // Host not listening on 9100
            }
        });

        await Task.WhenAll(tasks);
        found.Sort(StringComparer.Ordinal);
        return found;
    }

    private static string? GetLocalIpv4SubnetPrefix()
    {
        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != OperationalStatus.Up ||
                ni.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                continue;

            foreach (var ua in ni.GetIPProperties().UnicastAddresses)
            {
                if (ua.Address.AddressFamily == AddressFamily.InterNetwork &&
                    !IPAddress.IsLoopback(ua.Address))
                {
                    var parts = ua.Address.ToString().Split('.');
                    if (parts.Length == 4)
                        return $"{parts[0]}.{parts[1]}.{parts[2]}";
                }
            }
        }
        return null;
    }
}

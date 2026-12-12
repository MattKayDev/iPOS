namespace iPOS.Printing;

public enum PrinterConnectionType
{
    NetworkTcp = 0,
    BluetoothSpp = 1,
    UsbRaw = 2,
    SystemSpooler = 3,
    DryRunConsole = 4
}

/// <summary>
/// Universal configuration for any 58mm or 80mm ESC/POS thermal receipt printer.
/// </summary>
public sealed class PrinterProfile
{
    public string Name { get; set; } = "Default Thermal Printer";
    public PrinterConnectionType ConnectionType { get; set; } = PrinterConnectionType.NetworkTcp;
    public string Host { get; set; } = "192.168.1.100";
    public int Port { get; set; } = 9100;
    public string BluetoothAddress { get; set; } = string.Empty;
    public string DevicePath { get; set; } = "/dev/usb/lp0";
    public int PaperWidthMm { get; set; } = 80; // 58 or 80
    public bool AutoCut { get; set; } = true;
    public bool OpenCashDrawer { get; set; } = false;
    public int Copies { get; set; } = 1;
    public bool AutoPrintOnOrder { get; set; } = true;

    public int Columns => PaperWidthMm <= 58 ? 32 : 48;
}

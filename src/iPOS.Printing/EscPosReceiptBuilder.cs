using System.Text;
using iPOS.Shared.Enums;
using iPOS.Shared.Models;

namespace iPOS.Printing;

/// <summary>
/// Pure-C# ESC/POS receipt &amp; kitchen ticket byte builder supporting any 58mm (32-col) or 80mm (48-col)
/// thermal printer (Epson, Star, Sunmi, Xprinter, Rongta, Munbyn, generic USB/BT/LAN).
/// </summary>
public static class EscPosReceiptBuilder
{
    private static readonly byte[] CmdInit = [0x1B, 0x40];
    private static readonly byte[] CmdAlignLeft = [0x1B, 0x61, 0x00];
    private static readonly byte[] CmdAlignCenter = [0x1B, 0x61, 0x01];
    private static readonly byte[] CmdBoldOn = [0x1B, 0x45, 0x01];
    private static readonly byte[] CmdBoldOff = [0x1B, 0x45, 0x00];
    private static readonly byte[] CmdDoubleSizeOn = [0x1D, 0x21, 0x11];
    private static readonly byte[] CmdNormalSize = [0x1D, 0x21, 0x00];
    private static readonly byte[] CmdPartialCut = [0x1D, 0x56, 0x42, 0x00];
    private static readonly byte[] CmdCashDrawerKick = [0x1B, 0x70, 0x00, 0x19, 0xFA];

    public static byte[] BuildOrderReceipt(Order order, StoreConfig store, PrinterProfile profile)
    {
        var cols = profile.Columns;
        var currency = string.IsNullOrWhiteSpace(store.CurrencySymbol) ? "GBP " : SanitizeAscii(store.CurrencySymbol);
        using var ms = new MemoryStream();

        void WriteBytes(byte[] bytes) => ms.Write(bytes, 0, bytes.Length);
        void WriteLine(string text = "")
        {
            var encoded = Encoding.ASCII.GetBytes(SanitizeAscii(text) + "\n");
            ms.Write(encoded, 0, encoded.Length);
        }
        void WriteRule(char c = '-') => WriteLine(new string(c, cols));
        void WriteLeftRight(string left, string right)
        {
            left = SanitizeAscii(left);
            right = SanitizeAscii(right);
            var maxLeft = Math.Max(1, cols - right.Length - 1);
            if (left.Length > maxLeft) left = left[..maxLeft];
            var spaces = Math.Max(1, cols - left.Length - right.Length);
            WriteLine(left + new string(' ', spaces) + right);
        }

        WriteBytes(CmdInit);

        // Header
        WriteBytes(CmdAlignCenter);
        WriteBytes(CmdBoldOn);
        WriteBytes(CmdDoubleSizeOn);
        WriteLine(store.StoreName);
        WriteBytes(CmdNormalSize);
        WriteBytes(CmdBoldOff);

        if (!string.IsNullOrWhiteSpace(store.AddressLine1))
            WriteLine($"{store.AddressLine1}, {store.City} {store.Postcode}".Trim());
        if (!string.IsNullOrWhiteSpace(store.Phone))
            WriteLine($"Tel: {store.Phone}");

        WriteRule('=');

        // Order Banner
        WriteBytes(CmdBoldOn);
        WriteBytes(CmdDoubleSizeOn);
        WriteLine($"ORDER #{order.OrderNumber}");
        WriteBytes(CmdNormalSize);
        WriteLine(order.FulfillmentType.ToString().ToUpperInvariant());
        if (!string.IsNullOrWhiteSpace(order.TableNumber))
            WriteLine($"TABLE #{order.TableNumber}");
        WriteBytes(CmdBoldOff);
        WriteLine(order.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm"));
        WriteRule('-');

        // Customer / Delivery details
        WriteBytes(CmdAlignLeft);
        if (!string.IsNullOrWhiteSpace(order.CustomerName))
            WriteLine($"Customer: {order.CustomerName}");
        if (!string.IsNullOrWhiteSpace(order.CustomerPhone))
            WriteLine($"Phone:    {order.CustomerPhone}");
        if (order.FulfillmentType == FulfillmentType.Delivery && !string.IsNullOrWhiteSpace(order.DeliveryAddress))
        {
            WriteBytes(CmdBoldOn);
            WriteLine($"DELIVER TO: {order.DeliveryAddress}");
            if (!string.IsNullOrWhiteSpace(order.DeliveryPostcode))
                WriteLine($"POSTCODE:   {order.DeliveryPostcode}");
            WriteBytes(CmdBoldOff);
        }
        if (!string.IsNullOrWhiteSpace(order.DriverName))
        {
            WriteBytes(CmdBoldOn);
            WriteLine($"DRIVER: {order.DriverName}");
            WriteBytes(CmdBoldOff);
        }
        if (!string.IsNullOrWhiteSpace(order.Notes))
        {
            WriteBytes(CmdBoldOn);
            WriteLine($"NOTE: {order.Notes}");
            WriteBytes(CmdBoldOff);
        }

        WriteRule('-');

        // Items
        foreach (var item in order.Items)
        {
            var title = $"{item.Quantity}x {item.ItemNameSnapshot}";
            var price = $"{currency}{item.LineTotal:0.00}";
            WriteBytes(CmdBoldOn);
            WriteLeftRight(title, price);
            WriteBytes(CmdBoldOff);

            foreach (var mod in item.SelectedModifiers)
            {
                var modText = mod.PriceDelta > 0
                    ? $"  + {mod.OptionName} (+{currency}{mod.PriceDelta:0.00})"
                    : $"  + {mod.OptionName}";
                WriteLine(modText);
            }

            if (item.AllergensSnapshot.Count > 0)
            {
                WriteBytes(CmdBoldOn);
                WriteLine($"  !! ALLERGENS: {UkAllergens.FormatWarning(item.AllergensSnapshot).ToUpperInvariant()} !!");
                WriteBytes(CmdBoldOff);
            }
        }

        WriteRule('-');

        // Totals
        WriteLeftRight("Subtotal:", $"{currency}{order.Subtotal:0.00}");
        if (order.DeliveryFee > 0)
            WriteLeftRight("Delivery:", $"{currency}{order.DeliveryFee:0.00}");
        if (order.DiscountAmount > 0)
            WriteLeftRight("Discount:", $"-{currency}{order.DiscountAmount:0.00}");
        if (store.VatRate > 0)
        {
            var vat = Math.Round(order.Total - (order.Total / (1m + store.VatRate)), 2, MidpointRounding.AwayFromZero);
            WriteLeftRight($"VAT ({store.VatRate * 100:0}% incl.):", $"{currency}{vat:0.00}");
        }

        WriteRule('=');
        WriteBytes(CmdBoldOn);
        WriteBytes(CmdDoubleSizeOn);
        WriteLeftRight("TOTAL", $"{currency}{order.Total:0.00}");
        WriteBytes(CmdNormalSize);
        WriteBytes(CmdBoldOff);

        WriteLeftRight("Payment:", $"{order.PaymentMethod} ({order.PaymentStatus})");
        if (order.RefundedAmount > 0)
        {
            WriteLeftRight("Refunded:", $"-{currency}{order.RefundedAmount:0.00}");
            WriteLeftRight("Net Paid:", $"{currency}{order.NetTotal:0.00}");
        }

        WriteRule('-');
        WriteBytes(CmdAlignCenter);
        WriteLine("Thank you for your order!");
        WriteLine("\n\n\n");

        if (profile.OpenCashDrawer && order.PaymentMethod == PaymentMethod.Cash)
            WriteBytes(CmdCashDrawerKick);

        if (profile.AutoCut)
            WriteBytes(CmdPartialCut);

        return ms.ToArray();
    }

    public static byte[] BuildTestPage(StoreConfig store, PrinterProfile profile)
    {
        var cols = profile.Columns;
        using var ms = new MemoryStream();
        void WriteBytes(byte[] b) => ms.Write(b, 0, b.Length);
        void WriteLine(string t = "")
        {
            var encoded = Encoding.ASCII.GetBytes(SanitizeAscii(t) + "\n");
            ms.Write(encoded, 0, encoded.Length);
        }

        WriteBytes(CmdInit);
        WriteBytes(CmdAlignCenter);
        WriteBytes(CmdBoldOn);
        WriteBytes(CmdDoubleSizeOn);
        WriteLine("iPOS PRINTER TEST");
        WriteBytes(CmdNormalSize);
        WriteBytes(CmdBoldOff);
        WriteLine(new string('=', cols));
        WriteLine(store.StoreName);
        WriteLine($"Profile: {profile.Name}");
        WriteLine($"Mode: {profile.ConnectionType} ({profile.PaperWidthMm}mm / {cols} cols)");
        WriteLine($"Time: {DateTimeOffset.Now:dd/MM/yyyy HH:mm:ss}");
        WriteLine(new string('-', cols));
        WriteLine("If you can read this clearly,");
        WriteLine("your thermal printer is ready!");
        WriteLine("\n\n\n");

        if (profile.AutoCut)
            WriteBytes(CmdPartialCut);

        return ms.ToArray();
    }

    private static string SanitizeAscii(string? input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        return input
            .Replace("£", "GBP ")
            .Replace("€", "EUR ")
            .Replace("—", "-")
            .Replace("–", "-")
            .Replace("’", "'");
    }
}

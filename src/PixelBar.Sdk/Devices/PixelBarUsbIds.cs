namespace PixelBar.Sdk.Devices;

public static class PixelBarUsbIds
{
    public const ushort VendorId = 0x2D99;
    public const ushort ProductId = 0xA106;
    public const ushort ProductId2026 = 0xA160;
    public const ushort UsagePage = 0xFF24;
    public const ushort UsagePage2026 = 0xFF14;
    public const string FriendlyNameHint = "花再 Halo PixelBar";

    public static bool IsA106(string? path) =>
        path?.Contains("vid_2d99", StringComparison.OrdinalIgnoreCase) == true &&
        path.Contains("pid_a106", StringComparison.OrdinalIgnoreCase);
}

public sealed record HidEndpoint(
    string DevicePath,
    string DisplayName,
    ushort UsagePage,
    ushort Usage,
    ushort InputReportLength,
    ushort OutputReportLength);

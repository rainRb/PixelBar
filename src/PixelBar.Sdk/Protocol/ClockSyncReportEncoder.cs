namespace PixelBar.Sdk.Protocol;

/// <summary>EC/77：B26 时间校准，使用本地年月日时分秒，保留设备的 12/24 小时设置。</summary>
public static class ClockSyncReportEncoder
{
    public static byte[] QueryCapabilities() => Frame(0xD8, []);

    internal static bool TryReadResponse(ReadOnlySpan<byte> data, byte command, out byte[] body)
    {
        body = [];
        if (data.Length < 7 || data[0] != 0x2F || data[1] != 0xBB || data[2] != 0xEC || data[3] != command)
            return false;
        var length = (data[4] << 8) | data[5];
        if (length + 7 > data.Length) return false;
        var sum = 0;
        foreach (var b in data[1..(6 + length)]) sum += b;
        if ((byte)sum != data[6 + length]) return false;
        body = data.Slice(6, length).ToArray();
        return true;
    }

    public static byte[] EncodeForCapabilities(DateTimeOffset time, ReadOnlySpan<byte> flags)
    {
        if (flags.Length > 20 && (flags[20] & 0x20) != 0)
        {
            Span<byte> seconds = stackalloc byte[4];
            var unix = Math.Round((time - DateTimeOffset.UnixEpoch).TotalSeconds);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(seconds, checked((uint)unix));
            return Frame(0x77, seconds);
        }
        if (flags.Length > 21 && (flags[21] & 1) != 0)
            return Frame(0x77, Encode(time).AsSpan(10, 5));
        if (flags.Length > 26 && (flags[26] & 8) != 0)
            return Encode(time);
        throw new NotSupportedException("设备未声明支持已知校时格式，已跳过校时。");
    }

    private static byte[] Frame(byte command, ReadOnlySpan<byte> payload)
    {
        var report = new byte[HidReportLayout.Length];
        report[0] = 0x2E;
        report[1] = 0xAA;
        report[2] = 0xEC;
        report[3] = command;
        report[5] = (byte)payload.Length;
        payload.CopyTo(report.AsSpan(6));
        report[6 + payload.Length] = HidReportFormatter.SumChecksum(report.AsSpan(0, 6 + payload.Length));
        return report;
    }

    public static byte[] Encode(DateTimeOffset localTime)
    {
        var report = new byte[HidReportLayout.Length];
        report[0] = 0x2E;
        report[1] = 0xAA;
        report[2] = 0xEC;
        report[3] = 0x77;
        report[5] = 9;
        report[6] = (byte)(localTime.Year >> 8);
        report[7] = (byte)localTime.Year;
        report[8] = (byte)localTime.Month;
        report[9] = (byte)localTime.Day;
        report[10] = (byte)localTime.Hour;
        report[11] = (byte)localTime.Minute;
        report[12] = (byte)localTime.Second;
        report[13] = 0; // 0 保留当前制式；1/2 才会切换为 12/24 小时制。
        report[14] = localTime.Hour >= 12 ? (byte)1 : (byte)0;
        report[15] = HidReportFormatter.SumChecksum(report.AsSpan(0, 15));
        return report;
    }
}

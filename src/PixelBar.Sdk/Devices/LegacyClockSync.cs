using System.Runtime.Versioning;
using PixelBar.Sdk.Protocol;

namespace PixelBar.Sdk.Devices;

[SupportedOSPlatform("windows")]
internal static class LegacyClockSync
{
    internal static async Task<DateTimeOffset> SyncAsync(string path, DateTimeOffset? requested)
    {
        using var handle = WinHidNative.OpenDevice(path, asynchronous: true);
        using var stream = new FileStream(handle, FileAccess.ReadWrite, 1, isAsync: true);
        var capabilities = await ExchangeAsync(stream, ClockSyncReportEncoder.QueryCapabilities(), 0xD8).ConfigureAwait(false);
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var time = requested ?? DateTimeOffset.Now;
            var packet = ClockSyncReportEncoder.EncodeForCapabilities(time, capabilities);
            var status = await ExchangeAsync(stream, packet, 0x77).ConfigureAwait(false);
            if (status.Length > 0 && status[0] == 1) return time;
            if (status.Length == 0 || status[0] != 2) break;
        }
        throw new IOException("音响未确认校时成功。");
    }

    private static async Task<byte[]> ExchangeAsync(FileStream stream, byte[] request, byte command)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(1500));
        try
        {
            await stream.WriteAsync(request, timeout.Token).ConfigureAwait(false);
            var buffer = new byte[HidReportLayout.Length];
            while (true)
            {
                var count = await stream.ReadAsync(buffer, timeout.Token).ConfigureAwait(false);
                if (count == 0) throw new EndOfStreamException();
                if (ClockSyncReportEncoder.TryReadResponse(buffer.AsSpan(0, count), command, out var body))
                    return body;
            }
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            throw new TimeoutException(command == 0xD8 ? "未读到音响的校时能力，已跳过校时。" : "未收到音响的校时回执。");
        }
    }
}

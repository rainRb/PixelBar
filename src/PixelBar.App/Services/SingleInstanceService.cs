using System.IO.Pipes;
using System.Security.Principal;
using Microsoft.UI.Dispatching;

namespace PixelBar_App.Services;

/// <summary>同一用户的同一 Windows 会话只运行一个正式实例。</summary>
internal sealed class SingleInstanceService : IDisposable
{
    private readonly Mutex _mutex;
    private readonly CancellationTokenSource _stop = new();
    private readonly string _pipeName;
    public bool IsPrimary { get; }

    public SingleInstanceService(string? testSuffix = null)
    {
        using var identity = WindowsIdentity.GetCurrent();
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        var sid = identity.User?.Value ?? Environment.UserName;
        var session = process.SessionId;
        _pipeName = $"PixelBar.Instance.{sid}.{session}{testSuffix}";
        _mutex = new Mutex(false, $"Local\\{_pipeName}", out var created);
        IsPrimary = created;
    }

    public void StartListening(DispatcherQueue dispatcher, Action show)
    {
        _ = Task.Run(async () =>
        {
            while (!_stop.IsCancellationRequested)
            {
                try
                {
                    using var pipe = new NamedPipeServerStream(_pipeName, PipeDirection.InOut, 1,
                        PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                    await pipe.WaitForConnectionAsync(_stop.Token).ConfigureAwait(false);
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
                    timeout.CancelAfter(TimeSpan.FromSeconds(4));
                    var command = new byte[1];
                    if (await pipe.ReadAsync(command, timeout.Token).ConfigureAwait(false) != 1 || command[0] != 1)
                        continue;
                    var shown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    if (!dispatcher.TryEnqueue(() =>
                    {
                        try { show(); shown.TrySetResult(); }
                        catch (Exception error) { shown.TrySetException(error); }
                    })) continue;
                    await shown.Task.WaitAsync(timeout.Token).ConfigureAwait(false);
                    await pipe.WriteAsync(command, timeout.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (_stop.IsCancellationRequested) { break; }
                catch (Exception error)
                {
                    System.Diagnostics.Debug.WriteLine(error);
                    try { await Task.Delay(500, _stop.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException) { break; }
                }
            }
        });
    }

    public async Task NotifyPrimaryAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));
        using var pipe = new NamedPipeClientStream(".", _pipeName, PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        await pipe.ConnectAsync(timeout.Token).ConfigureAwait(false);
        await pipe.WriteAsync(new byte[] { 1 }, timeout.Token).ConfigureAwait(false);
        var ack = new byte[1];
        if (await pipe.ReadAsync(ack, timeout.Token).ConfigureAwait(false) != 1 || ack[0] != 1)
            throw new IOException("未收到主窗口的确认。");
    }

    public void Dispose()
    {
        _stop.Cancel();
        _mutex.Dispose();
    }
}

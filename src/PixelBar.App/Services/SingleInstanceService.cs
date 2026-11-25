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
        var sid = WindowsIdentity.GetCurrent().User?.Value ?? Environment.UserName;
        var session = System.Diagnostics.Process.GetCurrentProcess().SessionId;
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
                    using var pipe = new NamedPipeServerStream(_pipeName, PipeDirection.In, 1,
                        PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                    await pipe.WaitForConnectionAsync(_stop.Token).ConfigureAwait(false);
                    var command = new byte[1];
                    if (await pipe.ReadAsync(command, _stop.Token).ConfigureAwait(false) == 1 && command[0] == 1)
                        dispatcher.TryEnqueue(() => show());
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

    public void NotifyPrimary(bool show)
    {
        if (!show) return;
        using var pipe = new NamedPipeClientStream(".", _pipeName, PipeDirection.Out,
            PipeOptions.CurrentUserOnly);
        pipe.Connect(4000);
        pipe.WriteByte(1);
    }

    public void Dispose()
    {
        _stop.Cancel();
        _mutex.Dispose();
    }
}

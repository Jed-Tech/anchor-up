using System.IO.Pipes;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace EveWindowArranger.Desktop.Platform;

internal sealed class SingleInstance : IDisposable
{
    private readonly NamedPipeServerStream _pipe;
    private readonly CancellationTokenSource _stop = new();

    private SingleInstance(string name) => _pipe = new(name, PipeDirection.In, 1,
        PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly | PipeOptions.FirstPipeInstance);

    public static SingleInstance? Acquire(string name)
    {
        try { return new(name); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            using var client = new NamedPipeClientStream(".", name, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            client.Connect(3000);
            if (OperatingSystem.IsWindows() && GetNamedPipeServerProcessId(client.SafePipeHandle, out var pid) && pid != Environment.ProcessId)
                AllowSetForegroundWindow(pid);
            client.WriteByte(1);
            return null;
        }
    }

    public async Task ListenAsync(Action restore)
    {
        var token = _stop.Token;
        var signal = new byte[1];
        while (!token.IsCancellationRequested)
        {
            try
            {
                await _pipe.WaitForConnectionAsync(token).ConfigureAwait(false);
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                timeout.CancelAfter(TimeSpan.FromSeconds(3));
                if (await _pipe.ReadAsync(signal, timeout.Token).ConfigureAwait(false) == 1 && signal[0] == 1)
                    restore();
            }
            catch (OperationCanceledException) { }
            catch (IOException) { }
            catch (ObjectDisposedException) when (token.IsCancellationRequested) { return; }
            finally { if (!token.IsCancellationRequested && _pipe.IsConnected) _pipe.Disconnect(); }
        }
    }

    public void Dispose()
    {
        if (_stop.IsCancellationRequested) return;
        _stop.Cancel();
        _pipe.Dispose();
        _stop.Dispose();
    }

    [DllImport("kernel32.dll")] private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint pid);
    [DllImport("user32.dll")] private static extern bool AllowSetForegroundWindow(uint pid);
}

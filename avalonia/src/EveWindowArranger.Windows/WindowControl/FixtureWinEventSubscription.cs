using System.Collections.Immutable;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using static EveWindowArranger.Windows.WindowControl.FixtureNativeMethods;

namespace EveWindowArranger.Windows.WindowControl;

internal sealed class FixtureWinEventSubscription : IDisposable
{
    private const uint Foreground = 0x0003;
    private const uint MoveSizeStart = 0x000A;
    private const uint Destroy = 0x8001;
    private const uint LocationChange = 0x800B;
    private const uint Quit = 0x0012;
    private readonly Thread _thread;
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private uint _nativeThread;
    private int _stopping;

    internal FixtureWinEventSubscription(ImmutableArray<FixtureWindowRegistration> windows,
        Action<FixtureDesktopEvent> onEvent)
    {
        _thread = new Thread(() => Run(windows, onEvent)) { IsBackground = true, Name = "Anchor Up fixture events" };
        _thread.Start();
        try { _ready.Task.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult(); }
        catch
        {
            Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _stopping, 1) != 0)
            return;
        var thread = Volatile.Read(ref _nativeThread);
        if (thread != 0)
            PostThreadMessage(thread, Quit, 0, 0);
        if (_thread != Thread.CurrentThread && !_thread.Join(TimeSpan.FromSeconds(5)))
            throw new TimeoutException("The fixture WinEvent listener did not shut down.");
    }

    private void Run(ImmutableArray<FixtureWindowRegistration> windows, Action<FixtureDesktopEvent> onEvent)
    {
        var hooks = new List<nint>();
        WinEventCallback callback = (_, code, handle, objectId, childId, thread, timestamp) =>
        {
            if (objectId != 0 || childId != 0 || Volatile.Read(ref _stopping) != 0)
                return;
            var kind = code switch
            {
                Foreground => FixtureDesktopEventKind.Foreground,
                MoveSizeStart => FixtureDesktopEventKind.MoveSizeStarted,
                Destroy => FixtureDesktopEventKind.Destroyed,
                LocationChange => FixtureDesktopEventKind.LocationChanged,
                _ => (FixtureDesktopEventKind?)null
            };
            if (kind is not { } observed)
                return;
            try { onEvent(new(handle, thread, observed, timestamp)); }
            catch (Exception error) { Trace.TraceError("Fixture WinEvent handler failed: {0}", error); }
        };

        try
        {
            // A thread message queue must exist before the controller can post WM_QUIT.
            PeekMessage(out _, 0, 0, 0, 0);
            Volatile.Write(ref _nativeThread, GetCurrentThreadId());
            foreach (var window in windows)
            {
                Install(Foreground, MoveSizeStart, window);
                Install(Destroy, LocationChange, window);
            }
            _ready.TrySetResult();
            while (Volatile.Read(ref _stopping) == 0)
            {
                var status = GetMessage(out var message, 0, 0, 0);
                if (status < 0)
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "Fixture WinEvent message loop failed.");
                if (status == 0)
                    break;
                TranslateMessage(in message);
                DispatchMessage(in message);
            }
        }
        catch (Exception error)
        {
            if (!_ready.TrySetException(error))
                Trace.TraceError("Fixture WinEvent listener stopped: {0}", error);
        }
        finally
        {
            Volatile.Write(ref _nativeThread, 0);
            foreach (var hook in hooks)
                UnhookWinEvent(hook);
            GC.KeepAlive(callback);
        }

        void Install(uint first, uint last, FixtureWindowRegistration window)
        {
            var hook = SetWinEventHook(first, last, 0, callback, (uint)window.Key.ProcessId, window.ThreadId, 0);
            if (hook == 0)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not install the run-scoped fixture WinEvent hook.");
            hooks.Add(hook);
        }
    }
}

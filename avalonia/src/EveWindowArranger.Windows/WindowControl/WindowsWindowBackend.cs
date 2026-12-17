using System.Collections.Immutable;
using System.Runtime.InteropServices;
using System.Text;
using EveWindowArranger.Core.Contracts;
using Microsoft.Win32.SafeHandles;
using static EveWindowArranger.Windows.WindowControl.FixtureNativeMethods;

namespace EveWindowArranger.Windows.WindowControl;

public sealed class WindowsWindowBackend : IWindowBackend, IBatchWindowBackend, IDisposable
{
    private const uint AsyncNoActivate = 0x4000 | 0x200 | 0x10;
    private const uint NoSize = 1, NoMove = 2, NoZOrder = 4;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<WindowIdentity, byte> _released = new();
    private event Action<WindowEvent>? Changed;

    public static int CountEligible()
    {
        var count = 0;
        if (!EnumWindows((hwnd, _) =>
        {
            if (Eligible(hwnd))
            {
                GetWindowThreadProcessId(hwnd, out var pid);
                using var process = OpenProcess(0x1000, false, pid);
                if (IsClient(process))
                    count++;
            }
            return true;
        }, 0))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        return count;
    }

    private static bool IsClient(SafeProcessHandle process)
    {
        var path = new StringBuilder(32768);
        var length = path.Capacity;
        return !process.IsInvalid && QueryFullProcessImageName(process, 0, path, ref length) &&
            string.Equals(Path.GetFileName(path.ToString()), Executable, StringComparison.OrdinalIgnoreCase);
    }

    private const string Executable = "exefile.exe";
    private const string ClassName = "trinityWindow";
    private const uint Owner = 4, ToolWindow = 0x80, Resizable = 0x40000;
    private readonly Dictionary<WindowIdentity, Pin> _pins = [];
    private readonly object _gate = new();
    private bool _disposed;

    public Task<OperationResult<ImmutableArray<WindowDescriptor>>> DiscoverAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var dpi = SetThreadDpiAwarenessContext(-4);
            if (dpi == 0)
                return Task.FromResult(Result<ImmutableArray<WindowDescriptor>>(OperationStatus.Unavailable, default, "Physical-pixel context is unavailable."));
            try
            {
                _released.Clear();
                foreach (var stale in _pins.Values.Where(pin => !OwnerCurrent(pin) || GetProp(pin.Handle, pin.Marker) != 1).ToArray())
                {
                    _pins.Remove(stale.Identity);
                    stale.Events?.Dispose();
                    stale.Process.Dispose();
                    Changed?.Invoke(new(stale.Identity, WindowEventKind.Closed));
                }
                var found = ImmutableArray.CreateBuilder<WindowDescriptor>();
                var candidates = new List<nint>();
                if (!EnumWindows((handle, _) => { candidates.Add(handle); return true; }, 0))
                    return Task.FromResult(Result<ImmutableArray<WindowDescriptor>>(OperationStatus.Failed, default, "Window enumeration failed."));
                foreach (var hwnd in candidates)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var pin = _pins.Values.FirstOrDefault(value => value.Handle == hwnd && IsCurrent(value));
                    pin ??= TryPin(hwnd, cancellationToken);
                    if (pin is not null && Read(pin) is { } window)
                        found.Add(window);
                }
                return Task.FromResult(Result(OperationStatus.Succeeded, found.ToImmutable()));
            }
            finally { SetThreadDpiAwarenessContext(dpi); }
        }
    }

    public Task<OperationResult<WindowObservation>> ObserveAsync(WindowIdentity identity, WindowOperationContext context,
        CancellationToken cancellationToken) => WithWindow(identity, context, cancellationToken, (pin, _) => Observe(pin, context));

    public Task<OperationResult<WindowConstraints>> GetConstraintsAsync(WindowIdentity identity, WindowOperationContext context,
        CancellationToken token) => Task.FromResult(Result<WindowConstraints>(OperationStatus.Unavailable, null,
            "Client minima are not measured."));

    private bool CanChange(Pin pin, CancellationToken token, bool normal = true) =>
        (!normal || !IsIconic(pin.Handle) && !IsZoomed(pin.Handle)) && IsCurrent(pin) &&
        !_released.ContainsKey(pin.Identity) && !token.IsCancellationRequested;

    public Task<OperationResult<WindowObservation>> RestoreAsync(WindowIdentity identity, WindowOperationContext context,
        CancellationToken token) => WithWindow(identity, context, token, (pin, _) =>
            CanChange(pin, token, false) && ShowWindowAsync(pin.Handle, 4)
                ? Observe(pin, context) : Result<WindowObservation>(OperationStatus.Failed, null, "Restore denied."));

    public Task<OperationResult<WindowObservation>> ActivateAsync(WindowIdentity identity, WindowOperationContext context,
        CancellationToken token) => WithWindow(identity, context, token, (pin, _) =>
            CanChange(pin, token) && (GetForegroundWindow() == pin.Handle || SetForegroundWindow(pin.Handle))
                ? Observe(pin, context) : Result<WindowObservation>(OperationStatus.Failed, null, "Activation request was denied."));

    public Task<OperationResult<WindowObservation>> MoveAsync(WindowIdentity identity, WindowOperationContext context,
        ResolvedTarget target, CancellationToken token) => Position(identity, context, target, null, token);

    public Task<OperationResult<WindowObservation>> ResizeWithoutActivationOrReorderAsync(DisplaySnapshot capture,
        WindowIdentity identity, ResolvedTarget target, CancellationToken token) =>
        Position(identity, new(capture, target.Display), target, null, token);

    public Task<OperationResult<WindowObservation>> CorrectPositionAsync(DisplaySnapshot capture, WindowIdentity identity,
        ResolvedTarget destination, DesktopRect expectedSource, CancellationToken token) =>
        Position(identity, new(capture, destination.Display), destination, expectedSource, token);

    private Task<OperationResult<WindowObservation>> Position(WindowIdentity identity, WindowOperationContext context,
        ResolvedTarget target, DesktopRect? expected, CancellationToken token) =>
        WithWindow(identity, context, token, (pin, _) =>
        {
            if (target.Display != context.Display || target.Policy != SizingPolicy.Resizable || !target.Fits(context.Snapshot))
                return Result<WindowObservation>(OperationStatus.Stale, null, "Invalid destination.");
            if (Read(pin)?.VisibleBounds is not { } visible || !GetWindowRect(pin.Handle, out var outer))
                return Result<WindowObservation>(OperationStatus.Unavailable, null, "Missing frame.");
            var bounds = target.Bounds;
            if (expected.HasValue && (expected != visible || visible.Width != bounds.Width || visible.Height != bounds.Height))
                return Result<WindowObservation>(OperationStatus.Released, null, "Source changed.");
            var x = bounds.X + outer.Left - visible.X;
            var y = bounds.Y + outer.Top - visible.Y;
            var width = bounds.Width + outer.Right - outer.Left - visible.Width;
            var height = bounds.Height + outer.Bottom - outer.Top - visible.Height;
            if (x is < int.MinValue or > int.MaxValue || y is < int.MinValue or > int.MaxValue ||
                width is <= 0 or > int.MaxValue || height is <= 0 or > int.MaxValue)
                return Result<WindowObservation>(OperationStatus.Failed, null, "Outer frame exceeds native coordinates.");
            if (Read(pin)?.VisibleBounds != visible || !CanChange(pin, token))
                return Result<WindowObservation>(OperationStatus.Released, null, "Source changed before dispatch.");
            return SetWindowPos(pin.Handle, 0, (int)x, (int)y, (int)width, (int)height,
                AsyncNoActivate | NoZOrder | (expected.HasValue ? NoSize : 0))
                ? Observe(pin, context) : Result<WindowObservation>(OperationStatus.Failed, null, "Placement denied.");
        });

    private static WindowBand Band(Pin pin) =>
        (GetWindowLong(pin.Handle, -20) & 8) != 0 ? WindowBand.Topmost : WindowBand.Normal;

    private static bool Valid(DisplaySnapshot snapshot) =>
        snapshot.Displays.Any(d => d.IsAvailable && d.Space == CoordinateSpace.WindowsPhysicalPixels);

    private static Task<OperationResult<StackObservation>> InvalidStack() =>
        Task.FromResult(Result<StackObservation>(OperationStatus.Stale, null, "Stack context changed."));

    public Task<OperationResult<StackObservation>> RestackWithinBandsAsync(DisplaySnapshot capture,
        ImmutableArray<StackEntry> order, CancellationToken token)
    {
        lock (_gate)
        {
            if (_disposed || !Valid(capture) || order.IsDefaultOrEmpty ||
                order.DistinctBy(e => e.Identity).Count() != order.Length)
                return InvalidStack();
        }
        ImmutableArray<WindowIdentity> ids = [.. order.Select(e => e.Identity)];
        return WindowStack.ApplyAsync(order, () => ObserveStackAsync(capture, ids, token), PlaceBehind, token);

        bool PlaceBehind(StackEntry entry, StackEntry higher)
        {
            lock (_gate)
                return !_disposed && _pins.TryGetValue(entry.Identity, out var pin) &&
                    _pins.TryGetValue(higher.Identity, out var reference) && entry.Band == higher.Band &&
                    Band(reference) == entry.Band && Band(pin) == entry.Band &&
                    CanChange(reference, token) && CanChange(pin, token) &&
                    SetWindowPos(pin.Handle, reference.Handle,
                        0, 0, 0, 0, AsyncNoActivate | NoMove | NoSize);
        }
    }

    public Task<OperationResult<StackObservation>> ObserveStackAsync(DisplaySnapshot capture,
        ImmutableArray<WindowIdentity> identities, CancellationToken token)
    {
        lock (_gate)
        {
            token.ThrowIfCancellationRequested();
            if (_disposed || !Valid(capture) || identities.IsDefaultOrEmpty ||
                identities.Distinct().Count() != identities.Length || identities.Any(id => !_pins.ContainsKey(id)))
                return InvalidStack();
            var handles = identities.Select(id => _pins[id]).ToDictionary(pin => pin.Handle);
            var entries = new List<StackEntry>();
            var foreground = GetForegroundWindow();
            if (!EnumWindows((hwnd, _) =>
            {
                if (handles.TryGetValue(hwnd, out var pin) && IsCurrent(pin))
                    entries.Add(new(pin.Identity, Band(pin)));
                return true;
            }, 0) || entries.Count != identities.Length)
                return InvalidStack();
            entries.Reverse();
            return Task.FromResult(Result(OperationStatus.Succeeded,
                new StackObservation([.. entries], handles.GetValueOrDefault(foreground)?.Identity)));
        }
    }

    private Task<OperationResult<WindowObservation>> WithWindow(WindowIdentity identity, WindowOperationContext context,
        CancellationToken token, Func<Pin, DisplayDescriptor, OperationResult<WindowObservation>> operation) =>
        Task.FromResult(WithPinnedWindow(identity, context, token, operation));

    private OperationResult<WindowObservation> WithPinnedWindow(WindowIdentity identity, WindowOperationContext context,
        CancellationToken token, Func<Pin, DisplayDescriptor, OperationResult<WindowObservation>> operation)
    {
        token.ThrowIfCancellationRequested();
        var display = context.Snapshot.Displays.FirstOrDefault(item => item.Id == context.Display);
        if (display is not { IsAvailable: true, Space: CoordinateSpace.WindowsPhysicalPixels })
            return Result<WindowObservation>(OperationStatus.Stale, null, "Display topology changed.");
        lock (_gate)
        {
            token.ThrowIfCancellationRequested();
            if (_disposed || !_pins.TryGetValue(identity, out var pin) || !IsCurrent(pin))
                return Result<WindowObservation>(OperationStatus.Unavailable, null, "Window identity is no longer current.");
            var dpi = SetThreadDpiAwarenessContext(-4);
            if (dpi == 0)
                return Result<WindowObservation>(OperationStatus.Unavailable, null, "Physical-pixel context is unavailable.");
            try { return operation(pin, display); }
            finally { SetThreadDpiAwarenessContext(dpi); }
        }
    }

    private Pin? TryPin(nint hwnd, CancellationToken token)
    {
        if (!Eligible(hwnd)) return null;
        var thread = GetWindowThreadProcessId(hwnd, out var pid);
        if (thread == 0 || pid == 0) return null;
        var process = OpenProcess(0x1000 | 0x00100000, false, pid);
        if (!IsClient(process) ||
            !GetProcessTimes(process, out var creation, out _, out _, out _))
        {
            process.Dispose();
            return null;
        }
        var identity = new WindowIdentity(Guid.NewGuid().ToString("N"));
        var pin = new Pin(identity, hwnd, thread, pid, creation, process, "AnchorUp.Eve." + identity.Token);
        if (!OwnerCurrent(pin) || !Eligible(hwnd) || token.IsCancellationRequested || !SetProp(hwnd, pin.Marker, 1) || !IsCurrent(pin))
        {
            if (OwnerCurrent(pin) && GetProp(hwnd, pin.Marker) == 1) RemoveProp(hwnd, pin.Marker);
            process.Dispose();
            return null;
        }
        try
        {
            var key = new FixtureWindowKey(Guid.NewGuid(), (int)pid, DateTimeOffset.FromFileTime(creation), identity);
            pin.Events = new FixtureWinEventSubscription([new(key, hwnd, thread)], change =>
            {
                if (change.Handle != hwnd || change.ThreadId != thread)
                    return;
                if (change.Kind is not (FixtureDesktopEventKind.MoveSizeStarted or FixtureDesktopEventKind.Destroyed) &&
                    !(change.Kind == FixtureDesktopEventKind.LocationChanged && IsCurrent(pin) &&
                      (IsIconic(hwnd) || IsZoomed(hwnd))))
                    return;
                _released.TryAdd(identity, 0);
                Changed?.Invoke(new(identity, change.Kind == FixtureDesktopEventKind.Destroyed
                    ? WindowEventKind.Closed : WindowEventKind.ManuallyAdjusted));
            });
        }
        catch
        {
            if (OwnerCurrent(pin) && GetProp(hwnd, pin.Marker) == 1) RemoveProp(hwnd, pin.Marker);
            process.Dispose();
            throw;
        }
        _pins.Add(identity, pin);
        return pin;
    }

    private static bool Eligible(nint hwnd)
    {
        var name = new StringBuilder(256);
        return IsWindowVisible(hwnd) && GetWindow(hwnd, Owner) == 0 &&
            (unchecked((uint)GetWindowLong(hwnd, -16)) & Resizable) != 0 &&
            (unchecked((uint)GetWindowLong(hwnd, -20)) & ToolWindow) == 0 &&
            GetClassName(hwnd, name, name.Capacity) > 0 && name.ToString() == ClassName;
    }

    private static bool OwnerCurrent(Pin pin) => GetWindowThreadProcessId(pin.Handle, out var pid) == pin.Thread &&
        pid == pin.Pid && WaitForSingleObject(pin.Process, 0) == 258 &&
        GetProcessTimes(pin.Process, out var created, out _, out _, out _) && created == pin.Creation;

    private static bool IsCurrent(Pin pin) => OwnerCurrent(pin) && GetProp(pin.Handle, pin.Marker) == 1 && Eligible(pin.Handle);

    private static WindowDescriptor? Read(Pin pin)
    {
        if (!IsCurrent(pin)) return null;
        var state = IsIconic(pin.Handle) ? WindowState.Minimized : IsZoomed(pin.Handle) ? WindowState.Maximized : WindowState.Normal;
        DesktopRect? bounds = null;
        if (DwmGetWindowAttribute(pin.Handle, 9, out var frame, Marshal.SizeOf<NativeRect>()) == 0 &&
            frame.Right > frame.Left && frame.Bottom > frame.Top)
            bounds = new DesktopRect(frame.Left, frame.Top, (long)frame.Right - frame.Left, (long)frame.Bottom - frame.Top,
                CoordinateSpace.WindowsPhysicalPixels);
        if (GetForegroundWindow() == pin.Handle)
            state |= WindowState.Foreground;
        return IsCurrent(pin) ? new(pin.Identity, DateTimeOffset.FromFileTime(pin.Creation).ToUniversalTime(), bounds,
            state, WindowCapabilities.Observe | WindowCapabilities.Move | WindowCapabilities.Activate | WindowCapabilities.Restore, WindowReadiness.Ready) : null;
    }

    private static OperationResult<WindowObservation> Observe(Pin pin, WindowOperationContext context) => Read(pin) is { } window
        ? Result(OperationStatus.Succeeded, new WindowObservation(window, context.SnapshotRevision))
        : Result<WindowObservation>(OperationStatus.Unavailable, null, "Window observation is unavailable.");

    private static OperationResult<T> Result<T>(OperationStatus status, T? value, string? reason = null) =>
        new(status, EvidenceKind.Native, value, reason);

    public IDisposable Subscribe(Action<WindowEvent> onEvent)
    {
        Changed += onEvent;
        return new Subscription(() => Changed -= onEvent);
    }

    private sealed class Subscription(Action remove) : IDisposable
    {
        public void Dispose() => remove();
    }

    private sealed record Pin(WindowIdentity Identity, nint Handle, uint Thread, uint Pid, long Creation,
        SafeProcessHandle Process, string Marker)
    {
        public IDisposable? Events { get; set; }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            foreach (var pin in _pins.Values)
            {
                if (OwnerCurrent(pin) && GetProp(pin.Handle, pin.Marker) == 1) RemoveProp(pin.Handle, pin.Marker);
                pin.Events?.Dispose();
                pin.Process.Dispose();
            }
            _pins.Clear();
        }
    }
}

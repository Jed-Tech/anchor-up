using System.Collections.Immutable;
using System.Diagnostics;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Windows.WindowControl;

public sealed record FixtureLaunch(Process Process, int Number, nint HandshakeWindow);
public sealed record FixtureWindowRegistration(FixtureWindowKey Key, nint Handle, uint ThreadId);
public enum FixtureDesktopEventKind { Foreground, LocationChanged, MoveSizeStarted, Destroyed }
public sealed record FixtureDesktopEvent(nint Handle, uint ThreadId, FixtureDesktopEventKind Kind, uint NativeEventTime);

public interface IFixtureDesktop : IDisposable
{
    bool IsCurrent(FixtureWindowRegistration window);
    FixtureWindowSnapshot? ReadWindow(FixtureWindowRegistration window);
    DesktopRect? ReadVisibleBounds(nint handle);
    nint ReadForeground();
    ImmutableArray<nint> ReadZOrder();
    bool Restore(FixtureWindowRegistration window);
    bool Move(FixtureWindowRegistration window, DesktopRect outerBounds);
    bool Correct(FixtureWindowRegistration window, DesktopRect outerBounds) => false;
    bool PlaceBehind(FixtureWindowRegistration window, FixtureWindowRegistration higher, bool topmost, CancellationToken token) => false;
    bool Activate(FixtureWindowRegistration window, bool preserveTopmost);
    IDisposable Subscribe(Action<FixtureDesktopEvent> onEvent);
}

public sealed class RunScopedFixtureApi : IFixtureWindowApi, IDisposable
{
    private readonly IFixtureDesktop _desktop;
    private readonly ImmutableDictionary<FixtureWindowKey, FixtureWindowRegistration> _windows;
    private readonly ImmutableDictionary<nint, FixtureWindowRegistration> _byHandle;
    private readonly HashSet<FixtureWindowKey> _destroyed = [];
    private readonly object _gate = new();
    private readonly IDisposable _subscription;
    private event Action<FixtureWindowKey, WindowEventKind>? WindowChanged;
    private event Action<FixtureWindowKey, FixtureDesktopEvent>? Observed;
    private bool _disposed;

    /// <summary>Attaches to the controller's launched fixtures while it holds its desktop reservation.</summary>
    public static RunScopedFixtureApi AttachWindowsFixtures(Guid runId, string autoHotkeyPath,
        IEnumerable<FixtureLaunch> launched)
    {
        var desktop = Win32FixtureDesktop.Attach(runId, autoHotkeyPath, launched);
        try { return new(runId, desktop, desktop.Registrations, EvidenceKind.Native); }
        catch
        {
            desktop.Dispose();
            throw;
        }
    }

    public RunScopedFixtureApi(Guid runId, IFixtureDesktop desktop, IEnumerable<FixtureWindowRegistration> windows)
        : this(runId, desktop, windows, EvidenceKind.Simulated) { }

    private RunScopedFixtureApi(Guid runId, IFixtureDesktop desktop, IEnumerable<FixtureWindowRegistration> windows,
        EvidenceKind evidence)
    {
        _desktop = desktop;
        Evidence = evidence;
        _windows = windows.ToImmutableDictionary(item => item.Key);
        if (runId == Guid.Empty || _windows.IsEmpty || _windows.Values.Any(item => item.Key.RunId != runId ||
                item.Key.ProcessId <= 0 || item.Handle == 0 || item.ThreadId == 0) ||
            _windows.Values.Select(item => item.Key.Token).Distinct().Count() != _windows.Count)
            throw new ArgumentException("The registrations must identify distinct fixtures in this run.", nameof(windows));
        _byHandle = _windows.Values.ToImmutableDictionary(item => item.Handle);
        _subscription = desktop.Subscribe(OnEvent);
    }

    public EvidenceKind Evidence { get; }
    public ImmutableArray<FixtureWindowKey> Keys => [.. _windows.Keys];

    public FixtureWindowSnapshot? Read(FixtureWindowKey key)
    {
        lock (_gate)
        {
            if (FindCurrent(key) is not { } window)
                return null;
            var snapshot = _desktop.ReadWindow(window);
            return snapshot?.Key == key && FindCurrent(key) is not null ? snapshot : null;
        }
    }

    public ImmutableArray<FixtureWindowKey> ReadStack()
    {
        lock (_gate)
        {
            if (_disposed)
                return [];
            var order = _desktop.ReadZOrder();
            if (order.IsDefault)
                return [];
            return [.. order.Where(handle => _byHandle.TryGetValue(handle, out var window) &&
                FindCurrent(window.Key) is not null).Select(handle => _byHandle[handle].Key)];
        }
    }

    public bool RestoreWithoutActivation(FixtureWindowKey key)
    {
        lock (_gate)
            return FindCurrent(key) is { } window && _desktop.Restore(window);
    }

    public bool PositionWithoutActivation(FixtureWindowKey key, DesktopRect outerBounds)
    {
        lock (_gate)
            return IsNativeRectangle(outerBounds) && FindCurrent(key) is { } window && _desktop.Move(window, outerBounds);
    }

    public bool Correct(FixtureWindowKey key, DesktopRect outerBounds)
    {
        lock (_gate)
            return IsNativeRectangle(outerBounds) && FindCurrent(key) is { } window && _desktop.Correct(window, outerBounds);
    }

    public bool PlaceBehind(FixtureWindowKey key, FixtureWindowKey higher, bool topmost, CancellationToken token)
    {
        lock (_gate)
            return key != higher && FindCurrent(key) is { } window && FindCurrent(higher) is { } reference &&
                _desktop.PlaceBehind(window, reference, topmost, token);
    }

    public bool ActivateAndRaise(FixtureWindowKey key, bool preserveTopmost)
    {
        lock (_gate)
            return FindCurrent(key) is { } window && _desktop.Activate(window, preserveTopmost);
    }

    public IDisposable Subscribe(Action<FixtureWindowKey, WindowEventKind> onEvent)
    {
        WindowChanged += onEvent;
        return new Subscription(() => WindowChanged -= onEvent);
    }

    public FixtureMeasurementObserver CreateObserver(TimeProvider? clock = null) =>
        new(this, clock ?? TimeProvider.System);

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
                return;
            _disposed = true;
        }
        try { _subscription.Dispose(); }
        finally { _desktop.Dispose(); }
    }

    internal ImmutableArray<FixtureWindowMeasurement> Capture()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var current = _windows.Values.Where(window => FindCurrent(window.Key) is not null).ToHashSet();
            var foreground = _desktop.ReadForeground();
            var stack = _desktop.ReadZOrder();
            var measured = ImmutableArray.CreateBuilder<FixtureWindowMeasurement>(_windows.Count);
            foreach (var window in _windows.Values.OrderBy(window => window.Key.Token.Token, StringComparer.Ordinal))
            {
                var wasPresent = current.Contains(window);
                var bounds = wasPresent ? _desktop.ReadVisibleBounds(window.Handle) : null;
                var present = wasPresent && FindCurrent(window.Key) is not null;
                var position = present && !stack.IsDefault ? stack.IndexOf(window.Handle) : -1;
                measured.Add(new(window.Key, present, present ? bounds : null,
                    present && foreground != 0 ? foreground == window.Handle : null,
                    position >= 0 ? position : null));
            }
            return measured.ToImmutable();
        }
    }

    internal IDisposable Watch(Action<FixtureWindowKey, FixtureDesktopEvent> listener)
    {
        Observed += listener;
        return new Subscription(() => Observed -= listener);
    }

    private FixtureWindowRegistration? FindCurrent(FixtureWindowKey key) =>
        !_disposed && !_destroyed.Contains(key) && _windows.TryGetValue(key, out var window) && _desktop.IsCurrent(window)
            ? window : null;

    private void OnEvent(FixtureDesktopEvent change)
    {
        FixtureWindowKey key;
        lock (_gate)
        {
            if (_disposed || !_byHandle.TryGetValue(change.Handle, out var candidate) ||
                candidate.ThreadId != change.ThreadId || _destroyed.Contains(candidate.Key))
                return;
            key = candidate.Key;
            if (change.Kind == FixtureDesktopEventKind.Destroyed)
                _destroyed.Add(key);
            else if (FindCurrent(key) is null)
                return;
        }

        Observed?.Invoke(key, change);
        if (change.Kind == FixtureDesktopEventKind.Destroyed)
            WindowChanged?.Invoke(key, WindowEventKind.Closed);
        else if (change.Kind == FixtureDesktopEventKind.MoveSizeStarted)
            WindowChanged?.Invoke(key, WindowEventKind.ManuallyAdjusted);
    }

    private static bool IsNativeRectangle(DesktopRect bounds) =>
        bounds.Space == CoordinateSpace.WindowsPhysicalPixels && bounds.X is >= int.MinValue and <= int.MaxValue &&
        bounds.Y is >= int.MinValue and <= int.MaxValue && bounds.Width is > 0 and <= int.MaxValue &&
        bounds.Height is > 0 and <= int.MaxValue;

    private sealed class Subscription(Action remove) : IDisposable
    {
        private Action? _remove = remove;
        public void Dispose() => Interlocked.Exchange(ref _remove, null)?.Invoke();
    }
}

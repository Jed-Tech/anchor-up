using System.Collections.Concurrent;
using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Windows.WindowControl;

public sealed record FixtureWindowKey(Guid RunId, int ProcessId, DateTimeOffset ProcessStarted, WindowIdentity Token);

public sealed record FixtureWindowSnapshot(FixtureWindowKey Key, string Executable, string ClassName,
    string? ExecutablePath, bool Visible, bool Owned, uint Style, uint ExtendedStyle, bool Topmost,
    DesktopRect? OuterBounds, DesktopRect? VisibleBounds, WindowState State, WindowReadiness Readiness);

// The effect adapter must verify the full key again when dispatching each request.
// Stack entries are independent observations ordered from top to bottom.
public interface IFixtureWindowApi
{
    EvidenceKind Evidence => EvidenceKind.Simulated;
    FixtureWindowSnapshot? Read(FixtureWindowKey key);
    ImmutableArray<FixtureWindowKey> ReadStack();
    bool RestoreWithoutActivation(FixtureWindowKey key);
    bool PositionWithoutActivation(FixtureWindowKey key, DesktopRect outerBounds);
    bool Correct(FixtureWindowKey key, DesktopRect outerBounds) => false;
    bool PlaceBehind(FixtureWindowKey key, FixtureWindowKey higher, bool topmost, CancellationToken token) => false;
    bool ActivateAndRaise(FixtureWindowKey key, bool preserveTopmost);
    IDisposable Subscribe(Action<FixtureWindowKey, WindowEventKind> onEvent);
}

public sealed class FixtureWindowBackend : IWindowBackend, IBatchWindowBackend, IDisposable
{
    private const uint Resizable = 0x40000;
    private const uint ToolWindow = 0x80;
    private const CoordinateSpace Pixels = CoordinateSpace.WindowsPhysicalPixels;
    private readonly IFixtureWindowApi _api;
    private readonly ImmutableDictionary<WindowIdentity, FixtureWindowKey> _allowed;
    private readonly string _executable;
    private readonly string _className;
    private readonly string? _path;
    private readonly ConcurrentDictionary<FixtureWindowKey, byte> _released = new();
    private readonly ConcurrentDictionary<FixtureWindowKey, byte> _closed = new();
    private event Action<WindowEvent>? Changed;
    private readonly IDisposable _nativeEvents;
    private int _disposed;

    public FixtureWindowBackend(IFixtureWindowApi api, Guid runId,
        IEnumerable<FixtureWindowKey> allowed, string executable, string className, string? executablePath = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executable);
        ArgumentException.ThrowIfNullOrWhiteSpace(className);
        if (runId == Guid.Empty)
            throw new ArgumentException("A fixture run ID is required.", nameof(runId));
        (_api, _executable, _className, _path) = (api, executable, className, executablePath);
        _allowed = allowed.ToImmutableDictionary(key => key.Token);
        if (_allowed.IsEmpty || _allowed.Values.Any(key => key.RunId != runId || key.ProcessId <= 0))
            throw new ArgumentException("Every fixture window must belong to the specified run.", nameof(allowed));
        _nativeEvents = _api.Subscribe(OnWindowEvent);
    }

    public Task<OperationResult<ImmutableArray<WindowDescriptor>>> DiscoverAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        _released.Clear();
        var windows = ImmutableArray.CreateBuilder<WindowDescriptor>();
        foreach (var key in _allowed.Values)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (ReadEligible(key) is { } window)
                windows.Add(Describe(window));
        }
        return Task.FromResult(Result(OperationStatus.Succeeded, windows.ToImmutable()));
    }

    public Task<OperationResult<WindowObservation>> ObserveAsync(WindowIdentity identity, WindowOperationContext context,
        CancellationToken cancellationToken) =>
        WithCurrentAsync(identity, context, cancellationToken,
            (window, _) => Observe(window, context));

    public Task<OperationResult<WindowConstraints>> GetConstraintsAsync(WindowIdentity identity,
        WindowOperationContext context, CancellationToken cancellationToken) =>
        WithCurrentAsync(identity, context, cancellationToken, (_, _) => Result(OperationStatus.Succeeded,
            new WindowConstraints(ConstraintState.Unknown, null, context.Display, context.Space,
                context.SnapshotRevision, ConstraintEvidenceSource.Unavailable, "No minimum size has been measured.")));

    public Task<OperationResult<WindowObservation>> RestoreAsync(WindowIdentity identity, WindowOperationContext context,
        CancellationToken cancellationToken) =>
        WithCurrentAsync(identity, context, cancellationToken, (window, _) =>
        {
            if (_released.ContainsKey(window.Key))
                return Result<WindowObservation>(OperationStatus.Released, null, "Manual adjustment.");
            if (IsNormal(window.State))
                return Observe(window, context);
            return _api.RestoreWithoutActivation(window.Key)
                ? ObserveAfterEffect(window.Key, context)
                : Result<WindowObservation>(OperationStatus.Failed, null, "Restore request was denied.");
        });

    public Task<OperationResult<WindowObservation>> MoveAsync(WindowIdentity identity, WindowOperationContext context, ResolvedTarget target,
        CancellationToken cancellationToken)
    {
        return WithCurrentAsync(identity, context, cancellationToken, (window, display) =>
        {
            if (target.Display != context.Display || !target.IsCurrent(context.Snapshot) || target.Policy != SizingPolicy.StrictFixture)
                return Result<WindowObservation>(OperationStatus.Stale, null, "Invalid fixture destination.");
            if (!display.WorkArea.Contains(target.Bounds) || target.Constraints.Minimum is not { } minimum ||
                target.Bounds.Width < minimum.Width || target.Bounds.Height < minimum.Height)
                return Result<WindowObservation>(OperationStatus.Failed, null, "Target does not fit its display and measured constraints.");
            if (window.Readiness != WindowReadiness.Ready || !IsNormal(window.State) ||
                window.OuterBounds is not { } outer || window.VisibleBounds is not { } visible ||
                OuterTarget(outer, visible, target.Bounds) is not { } requested)
                return Result<WindowObservation>(OperationStatus.Failed, null, "Window frame or state is unsuitable for placement.");

            return _api.PositionWithoutActivation(window.Key, requested)
                ? ObserveAfterEffect(window.Key, context)
                : Result<WindowObservation>(OperationStatus.Failed, null, "Move request was denied.");
        });
    }

    public Task<OperationResult<WindowObservation>> ResizeWithoutActivationOrReorderAsync(DisplaySnapshot capture,
        WindowIdentity identity, ResolvedTarget target, CancellationToken token) =>
        Position(capture, identity, target, null, token);

    public Task<OperationResult<WindowObservation>> CorrectPositionAsync(DisplaySnapshot capture, WindowIdentity identity,
        ResolvedTarget destination, DesktopRect expectedSource, CancellationToken token) =>
        Position(capture, identity, destination, expectedSource, token);

    private Task<OperationResult<WindowObservation>> Position(DisplaySnapshot capture, WindowIdentity identity,
        ResolvedTarget target, DesktopRect? source, CancellationToken token)
    {
        var context = new WindowOperationContext(capture, target.Display);
        return WithCurrentAsync(identity, context, token, (window, _) =>
        {
            if (target.Policy != SizingPolicy.Resizable || !target.Fits(capture))
                return Result<WindowObservation>(OperationStatus.Stale, null, "Invalid placement target.");
            if (window.Readiness != WindowReadiness.Ready || !IsNormal(window.State) ||
                window.OuterBounds is not { } outer || window.VisibleBounds is not { } visible ||
                OuterTarget(outer, visible, target.Bounds) is not { } request)
                return Result<WindowObservation>(OperationStatus.Failed, null, "Frame unavailable.");
            if (_released.ContainsKey(window.Key) || source is { } expected && (expected != visible ||
                expected.Width != target.Bounds.Width || expected.Height != target.Bounds.Height))
                return Result<WindowObservation>(OperationStatus.Released, null, "Source changed.");
            token.ThrowIfCancellationRequested();
            return (source.HasValue ? _api.Correct(window.Key, request) : _api.PositionWithoutActivation(window.Key, request))
                ? ObserveAfterEffect(window.Key, context)
                : Result<WindowObservation>(OperationStatus.Failed, null, "Placement denied.");
        });
    }

    public Task<OperationResult<StackObservation>> ObserveStackAsync(DisplaySnapshot capture,
        ImmutableArray<WindowIdentity> identities, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!capture.Displays.Any(d => d.IsAvailable && d.Space == Pixels) || identities.IsDefaultOrEmpty ||
            identities.Distinct().Count() != identities.Length)
            return Task.FromResult(Result<StackObservation>(OperationStatus.Stale, null, "Invalid stack context."));
        var entries = ImmutableArray.CreateBuilder<StackEntry>();
        WindowIdentity? foreground = null;
        foreach (var key in _api.ReadStack().Reverse())
        {
            if (!identities.Contains(key.Token) || !_allowed.TryGetValue(key.Token, out var known) ||
                known != key || ReadEligible(key) is not { } window)
                continue;
            entries.Add(new(key.Token, window.Topmost ? WindowBand.Topmost : WindowBand.Normal));
            if (window.State.HasFlag(WindowState.Foreground))
                foreground = key.Token;
        }
        return Task.FromResult(entries.Count == identities.Length
            ? Result(OperationStatus.Succeeded, new StackObservation(entries.ToImmutable(), foreground))
            : Result<StackObservation>(OperationStatus.Unavailable, null, "Incomplete stack."));
    }

    public Task<OperationResult<StackObservation>> RestackWithinBandsAsync(DisplaySnapshot capture,
        ImmutableArray<StackEntry> order, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!capture.Displays.Any(d => d.IsAvailable && d.Space == Pixels) || order.IsDefaultOrEmpty ||
            order.DistinctBy(e => e.Identity).Count() != order.Length)
            return Task.FromResult(Result<StackObservation>(OperationStatus.Stale, null, "Invalid stack context."));
        ImmutableArray<WindowIdentity> ids = [.. order.Select(e => e.Identity)];
        return WindowStack.ApplyAsync(order, () => ObserveStackAsync(capture, ids, token), PlaceBehind, token);

        bool PlaceBehind(StackEntry entry, StackEntry higher) =>
            _allowed.TryGetValue(higher.Identity, out var reference) && ReadEligible(reference) is { } above &&
            IsNormal(above.State) && !_released.ContainsKey(reference) &&
            _allowed.TryGetValue(entry.Identity, out var key) && ReadEligible(key) is { } window &&
            IsNormal(window.State) && window.Topmost == (entry.Band == WindowBand.Topmost) &&
            !_released.ContainsKey(key) && above.Topmost == window.Topmost &&
            !token.IsCancellationRequested && _api.PlaceBehind(key, reference, window.Topmost, token);
    }

    public Task<OperationResult<WindowObservation>> ActivateAsync(WindowIdentity identity, WindowOperationContext context,
        CancellationToken cancellationToken) =>
        WithCurrentAsync(identity, context, cancellationToken, (before, _) =>
        {
            if (_released.ContainsKey(before.Key) || before.Readiness != WindowReadiness.Ready || !IsNormal(before.State) ||
                !_api.ActivateAndRaise(before.Key, before.Topmost))
                return Result<WindowObservation>(OperationStatus.Failed, null, "Activation request was denied.");
            if (ReadEligible(before.Key) is not { } after)
                return Result<WindowObservation>(OperationStatus.Unavailable, null, "Window changed during activation.");
            if (!after.State.HasFlag(WindowState.Foreground) || after.Topmost != before.Topmost)
                return Result(OperationStatus.Failed, new WindowObservation(Describe(after), context.SnapshotRevision),
                    "Observed foreground or topmost state did not match the request.");

            var stack = _api.ReadStack();
            var position = stack.IndexOf(after.Key);
            if (position < 0 || stack.Take(position).Any(key =>
                    _allowed.TryGetValue(key.Token, out var allowed) && allowed == key &&
                    ReadEligible(key)?.Topmost == after.Topmost))
                return Result(OperationStatus.Failed, new WindowObservation(Describe(after), context.SnapshotRevision),
                    "The target was not above the other fixtures in its topmost band.");
            return Observe(after, context);
        });

    public IDisposable Subscribe(Action<WindowEvent> onEvent)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        Changed += onEvent;
        return new Subscription(() => Changed -= onEvent);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
            _nativeEvents.Dispose();
    }

    private void OnWindowEvent(FixtureWindowKey key, WindowEventKind kind)
    {
        if (!_allowed.TryGetValue(key.Token, out var allowed) || allowed != key)
            return;
        if (kind == WindowEventKind.ManuallyAdjusted)
            _released.TryAdd(key, 0);
        if (kind == WindowEventKind.Closed)
            _closed.TryAdd(key, 0);
        if (kind == WindowEventKind.Closed || ReadEligible(key) is not null)
            Changed?.Invoke(new(key.Token, kind));
    }

    private Task<OperationResult<T>> WithCurrentAsync<T>(WindowIdentity identity, WindowOperationContext context,
        CancellationToken cancellationToken, Func<FixtureWindowSnapshot, DisplayDescriptor, OperationResult<T>> action) =>
        Task.FromResult(WithCurrent(identity, context, cancellationToken, action));

    private OperationResult<T> WithCurrent<T>(WindowIdentity identity, WindowOperationContext context,
        CancellationToken cancellationToken, Func<FixtureWindowSnapshot, DisplayDescriptor, OperationResult<T>> action)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (!_allowed.TryGetValue(identity, out var key))
            return Result<T>(OperationStatus.Unavailable, default, "Window is outside the fixture allowlist.");
        var display = context.Snapshot.Displays.FirstOrDefault(candidate => candidate.Id == context.Display);
        if (display is not { IsAvailable: true })
            return Result<T>(OperationStatus.Stale, default, "Display context changed.");
        if (display.Space != Pixels)
            return Result<T>(OperationStatus.Unavailable, default, "Windows fixture effects require physical pixels.");
        var window = ReadEligible(key);
        cancellationToken.ThrowIfCancellationRequested();
        return window is null ? Result<T>(OperationStatus.Unavailable, default, "Window is no longer eligible.")
            : action(window, display);
    }

    private FixtureWindowSnapshot? ReadEligible(FixtureWindowKey key)
    {
        if (_closed.ContainsKey(key))
            return null;
        var window = _api.Read(key);
        return window is { Visible: true, Owned: false } && window.Key == key &&
            (window.Style & Resizable) != 0 && (window.ExtendedStyle & ToolWindow) == 0 &&
            string.Equals(window.Executable, _executable, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(window.ClassName, _className, StringComparison.Ordinal) &&
            (string.IsNullOrEmpty(_path) || string.Equals(window.ExecutablePath, _path, StringComparison.OrdinalIgnoreCase))
            ? window : null;
    }

    private OperationResult<WindowObservation> ObserveAfterEffect(FixtureWindowKey key, WindowOperationContext context) =>
        ReadEligible(key) is { } window ? Observe(window, context)
            : Result<WindowObservation>(OperationStatus.Unavailable, null, "Window changed while applying the request.");

    private OperationResult<WindowObservation> Observe(FixtureWindowSnapshot window, WindowOperationContext context) =>
        Result(OperationStatus.Succeeded, new WindowObservation(Describe(window), context.SnapshotRevision));

    private static WindowDescriptor Describe(FixtureWindowSnapshot window) =>
        new(window.Key.Token, window.Key.ProcessStarted, window.VisibleBounds, window.State,
            WindowCapabilities.Observe | WindowCapabilities.Restore | WindowCapabilities.Move | WindowCapabilities.Activate,
            window.Readiness);

    private static bool IsNormal(WindowState state) => (state & (WindowState.Minimized | WindowState.Maximized)) == 0;

    private static DesktopRect? OuterTarget(DesktopRect outer, DesktopRect visible, DesktopRect target)
    {
        if (outer.Space != Pixels || visible.Space != Pixels || visible.Width <= 0 || visible.Height <= 0 ||
            outer.Width <= 0 || outer.Height <= 0)
            return null;
        var x = target.X + outer.X - visible.X;
        var y = target.Y + outer.Y - visible.Y;
        var width = target.Width + outer.Width - visible.Width;
        var height = target.Height + outer.Height - visible.Height;
        if (x < int.MinValue || x > int.MaxValue || y < int.MinValue || y > int.MaxValue ||
            width <= 0 || width > int.MaxValue || height <= 0 || height > int.MaxValue)
            return null;
        return new(x, y, width, height, Pixels);
    }

    private OperationResult<T> Result<T>(OperationStatus status, T? value, string? reason = null) =>
        new(status, _api.Evidence, value, reason);

    private sealed class Subscription(Action remove) : IDisposable
    {
        private Action? _remove = remove;
        public void Dispose() => Interlocked.Exchange(ref _remove, null)?.Invoke();
    }
}

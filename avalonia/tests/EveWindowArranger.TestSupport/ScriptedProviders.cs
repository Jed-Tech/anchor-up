using System.Collections.Concurrent;
using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.TestSupport;

internal sealed class Subscription(Action unsubscribe) : IDisposable
{
    private Action? _unsubscribe = unsubscribe;
    public void Dispose() => Interlocked.Exchange(ref _unsubscribe, null)?.Invoke();
}

public sealed class ScriptedDisplays(DisplaySnapshot snapshot, ImmutableArray<MonitorMatchResult> matches)
    : IDisplaySource, IMonitorBindingResolver
{
    private event Action<DisplaySnapshot>? Changed;
    private int _reads;
    public int Reads => Volatile.Read(ref _reads);
    public int ReadLimit { get; set; } = int.MaxValue;
    public int Resolutions { get; private set; }
    public ImmutableArray<MonitorMatchResult> ResolveSaved(ImmutableArray<MonitorBinding> bindings, DisplaySnapshot supplied)
    {
        MonitorBinding.ValidateCollection(bindings);
        Resolutions++;
        return [.. bindings.Select(binding =>
        {
            var result = matches.Single(match => match.BindingId == binding.Id);
            result.ValidateFor(binding, supplied);
            return result;
        })];
    }

    public DisplaySnapshot Current { get; private set; } = snapshot;

    public Task<DisplaySnapshot> GetSnapshotAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (Interlocked.Increment(ref _reads) > ReadLimit)
            throw new InvalidOperationException("Unexpected display acquisition beyond the scripted read limit.");
        return Task.FromResult(Current);
    }

    public IDisposable Subscribe(Action<DisplaySnapshot> onChanged)
    {
        Changed += onChanged;
        return new Subscription(() => Changed -= onChanged);
    }

    public void Publish(DisplaySnapshot next)
    {
        if (next.Revision <= Current.Revision)
            throw new ArgumentException("Publish a later topology revision.", nameof(next));
        Current = next;
        Changed?.Invoke(next);
    }

    public ImmutableArray<MonitorMatchResult> Resolve(ImmutableArray<EvidenceBinding> bindings, DisplaySnapshot supplied)
    {
        Resolutions++;
        return [.. bindings.Select(binding =>
        {
            var result = matches.Single(match => match.BindingId == binding.Id);
            foreach (var candidate in result.Candidates)
                supplied.RequireDisplay(candidate);
            return result;
        })];
    }
}

public sealed class ScriptedLayout(Func<LayoutRequest, LayoutResolution> resolve) : ILayoutResolver
{
    public int Calls { get; private set; }

    public LayoutResolution Resolve(LayoutRequest request)
    {
        Calls++;
        return resolve(request);
    }
}

public sealed class ScriptedWindows(DisplaySnapshot snapshot, WindowDescriptor window, WindowConstraints constraints)
    : IWindowBackend, IBatchWindowBackend
{
    private event Action<WindowEvent>? Changed;
    public int Reads { get; private set; }
    private readonly ConcurrentQueue<(string Method, WindowIdentity Identity, WindowOperationContext Context)> _effects = new();
    public int Operations => _effects.Count;
    public ImmutableArray<(string Method, WindowIdentity Identity, WindowOperationContext Context)> Effects => [.. _effects];
    public OperationStatus EffectStatus { get; init; } = OperationStatus.Succeeded;

    public Task<OperationResult<ImmutableArray<WindowDescriptor>>> DiscoverAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Reads++;
        return Task.FromResult(new OperationResult<ImmutableArray<WindowDescriptor>>(
            OperationStatus.Succeeded, EvidenceKind.Simulated, [window]));
    }

    public Task<OperationResult<WindowObservation>> ObserveAsync(WindowIdentity identity, WindowOperationContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Reads++;
        return Observe(identity, context, OperationStatus.Succeeded);
    }

    public Task<OperationResult<WindowConstraints>> GetConstraintsAsync(WindowIdentity identity, WindowOperationContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Reads++;
        var status = Status(identity, context);
        return Task.FromResult(new OperationResult<WindowConstraints>(status, EvidenceKind.Simulated,
            status == OperationStatus.Succeeded ? constraints : null));
    }

    public Task<OperationResult<WindowObservation>> RestoreAsync(WindowIdentity identity, WindowOperationContext context,
        CancellationToken cancellationToken) => Effect(nameof(RestoreAsync), identity, context, cancellationToken);

    public Task<OperationResult<WindowObservation>> ResizeWithoutActivationOrReorderAsync(DisplaySnapshot capture,
        WindowIdentity identity, ResolvedTarget target, CancellationToken token) =>
        MoveAsync(identity, new(capture, target.Display), target, token);

    public Task<OperationResult<WindowObservation>> CorrectPositionAsync(DisplaySnapshot capture, WindowIdentity identity,
        ResolvedTarget target, DesktopRect source, CancellationToken token) =>
        MoveAsync(identity, new(capture, target.Display), target, token);

    public Task<OperationResult<StackObservation>> RestackWithinBandsAsync(DisplaySnapshot capture,
        ImmutableArray<StackEntry> order, CancellationToken token) =>
        ObserveStackAsync(capture, [.. order.Select(entry => entry.Identity)], token);

    public Task<OperationResult<StackObservation>> ObserveStackAsync(DisplaySnapshot capture,
        ImmutableArray<WindowIdentity> identities, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return Task.FromResult(new OperationResult<StackObservation>(OperationStatus.Succeeded, EvidenceKind.Simulated,
            new([new(window.Identity, WindowBand.Normal)], window.State.HasFlag(WindowState.Foreground) ? window.Identity : null)));
    }

    public Task<OperationResult<WindowObservation>> MoveAsync(WindowIdentity identity, WindowOperationContext context, ResolvedTarget target,
        CancellationToken cancellationToken) =>
        Effect(nameof(MoveAsync), identity, context, cancellationToken);

    public Task<OperationResult<WindowObservation>> ActivateAsync(WindowIdentity identity, WindowOperationContext context,
        CancellationToken cancellationToken) => Effect(nameof(ActivateAsync), identity, context, cancellationToken);

    public IDisposable Subscribe(Action<WindowEvent> onEvent)
    {
        Changed += onEvent;
        return new Subscription(() => Changed -= onEvent);
    }

    public void Publish(WindowEvent observation) => Changed?.Invoke(observation);

    private Task<OperationResult<WindowObservation>> Effect(string method, WindowIdentity identity, WindowOperationContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _effects.Enqueue((method, identity, context));
        return Observe(identity, context, EffectStatus);
    }

    private Task<OperationResult<WindowObservation>> Observe(WindowIdentity identity, WindowOperationContext context, OperationStatus supplied)
    {
        var status = Status(identity, context);
        if (status == OperationStatus.Succeeded)
            status = supplied;
        return Task.FromResult(new OperationResult<WindowObservation>(status, EvidenceKind.Simulated,
            status == OperationStatus.Succeeded ? new(window, snapshot.Revision) : null,
            status == OperationStatus.Succeeded ? null : "Scripted window result."));
    }

    private OperationStatus Status(WindowIdentity identity, WindowOperationContext context)
    {
        if (identity != window.Identity)
            return OperationStatus.Unavailable;
        return context.SnapshotRevision == snapshot.Revision &&
            snapshot.Displays.Any(display => display.Id == context.Display && display.Space == context.Space)
            ? OperationStatus.Succeeded : OperationStatus.Stale;
    }
}

public sealed class ScriptedEngine(BatchOutcome completion, bool waitForCancel = false) : IArrangementEngine
{
    private event Action<BatchProgress>? Progress;
    private event Action<BatchOutcome>? Outcome;
    private readonly TaskCompletionSource _cancel = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private BatchProgress? _active;
    public int Starts { get; private set; }
    public int Cancels { get; private set; }
    public List<SessionReset> Resets { get; } = [];
    public void ApplyReset(SessionReset reset) => Resets.Add(reset);
    public ArrangeRequest? LastRequest { get; private set; }

    public ArrangementState ReadState() => new([], _active);

    public async Task<BatchOutcome> StartAsync(ArrangeRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Starts++;
        LastRequest = request;
        _active = Scenarios.S08Busy;
        try
        {
            Progress?.Invoke(_active);
            var result = completion;
            if (waitForCancel)
            {
                await _cancel.Task.WaitAsync(cancellationToken);
                result = Scenarios.S08Cancelled;
            }

            Outcome?.Invoke(result);
            return result;
        }
        finally
        {
            _active = null;
        }
    }

    public Task<OperationResult<Guid>> CancelAsync(Guid batchId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Cancels++;
        var cancelled = _active?.BatchId == batchId && _cancel.TrySetResult();
        return Task.FromResult(new OperationResult<Guid>(
            cancelled ? OperationStatus.Succeeded : OperationStatus.Unavailable, EvidenceKind.Simulated, batchId));
    }

    public IDisposable Subscribe(Action<BatchProgress> onProgress, Action<BatchOutcome> onOutcome)
    {
        Progress += onProgress;
        Outcome += onOutcome;
        return new Subscription(() => { Progress -= onProgress; Outcome -= onOutcome; });
    }
}

public sealed class ScriptedSettings(string root, string? json = null) : ISettingsStore
{
    private string? _json = json;
    public int Loads { get; private set; }
    public int Saves { get; private set; }

    public Task<SettingsResult> LoadAsync(string storageRoot, CancellationToken cancellationToken)
    {
        ValidateRoot(storageRoot, cancellationToken);
        Loads++;
        return Task.FromResult(ReadCurrent());
    }

    private SettingsResult ReadCurrent() => _json is null
        ? new(SettingsStatus.Absent, null, []) : SettingsJson.Read(_json);

    public Task<SettingsResult> SaveAsync(string storageRoot, AppSettingsV2 settings, CancellationToken cancellationToken)
    {
        ValidateRoot(storageRoot, cancellationToken);
        ArgumentNullException.ThrowIfNull(settings);
        Saves++;
        string proposed;
        try
        {
            proposed = SettingsJson.Write(settings);
        }
        catch (ArgumentException error)
        {
            return Task.FromResult(new SettingsResult(SettingsStatus.Invalid, null, [error.Message]));
        }
        var current = ReadCurrent();
        if (current.Status is not (SettingsStatus.Valid or SettingsStatus.Absent))
            return Task.FromResult(current);
        _json = proposed;
        return Task.FromResult(new SettingsResult(SettingsStatus.Valid, settings, []));
    }

    private void ValidateRoot(string storageRoot, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(root) || storageRoot != root)
            throw new ArgumentException("Use the fixture's explicit settings root.", nameof(storageRoot));
    }
}

public sealed class ScriptedShell : IAppShellAdapter
{
    private event Action<AppShellRequest>? Requested;
    public int Identifies { get; private set; }
    public int Activations { get; private set; }

    public Task<OperationResult<string>> IdentifyAsync(DisplaySnapshot snapshot, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Identifies++;
        return Unavailable();
    }

    public Task<OperationResult<string>> ActivateAsync(AppPreferences settings, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Activations++;
        return Unavailable();
    }

    public IDisposable Subscribe(Action<AppShellRequest> onRequest)
    {
        Requested += onRequest;
        return new Subscription(() => Requested -= onRequest);
    }

    public void Publish(AppShellRequest request) => Requested?.Invoke(request);
    public void Dispose() => Requested = null;

    private static Task<OperationResult<string>> Unavailable() =>
        Task.FromResult(new OperationResult<string>(OperationStatus.Unavailable, EvidenceKind.Simulated, null,
            "Desktop integration is unavailable in this fixture."));
}

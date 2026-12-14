using System.Collections.Immutable;
using System.Diagnostics;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Core.Arrangement;

public sealed partial class ArrangementEngine : IArrangementEngine, IDisposable
{
    private readonly object _gate = new();
    private readonly IDisplaySource _displays;
    private readonly IWindowBackend _windows;
    private readonly ILayoutResolver _layouts;
    private readonly TimeProvider _clock;
    private readonly bool _moveOnly;
    private readonly IDisposable _windowEvents;
    private readonly Dictionary<WindowIdentity, Reservation> _session = [];
    private ActiveBatch? _active;
    private long _nextPosition;
    private bool _disposed;
    private event Action<BatchProgress>? Progress;
    private event Action<BatchOutcome>? Outcome;

    public ArrangementEngine(IDisplaySource displays, IWindowBackend windows, ILayoutResolver layouts,
        TimeProvider? clock = null, bool moveOnly = false)
    {
        (_displays, _windows, _layouts, _clock) = (displays, windows, layouts, clock ?? TimeProvider.System);
        _moveOnly = moveOnly;
        _windowEvents = windows.Subscribe(OnWindowEvent);
    }

    public ArrangementState ReadState()
    {
        lock (_gate)
            return new([.. _session.Values.Select(entry => entry.Assignment).OrderBy(item => item.Sequence)], _active?.Progress());
    }

    public async Task<BatchOutcome> StartAsync(ArrangeRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        ActiveBatch batch;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_active is { } running)
                return running.Outcome(BatchStatus.Busy, "An arrangement is already active.");
            _active = batch = new(cancellation);
        }

        BatchOutcome result;
        string? reason = null;
        try
        {
            Publish(Progress, batch.Progress());
            reason = await PrepareAsync(batch, request, cancellation.Token).ConfigureAwait(false);
            if (reason is null)
            {
                foreach (var job in batch.Jobs)
                {
                    var placement = _moveOnly ? await PlaceMoveOnlyAsync(batch, job).ConfigureAwait(false)
                        : await PlaceAsync(batch, job).ConfigureAwait(false);
                    RecordResult(batch, placement);
                }
            }

        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            reason = "Arrangement cancelled.";
            foreach (var pending in batch.Jobs.Skip(batch.Results.Count))
                RecordResult(batch, new(pending.Identity, OperationStatus.Cancelled, pending.Target?.Bounds, null, 0, reason));
        }
        finally
        {
            lock (_gate)
            {
                var status = GetStatus(batch, reason);
                result = batch.Outcome(status, reason ?? (status == BatchStatus.Cancelled ? "Arrangement cancelled." : null));
                _active = null;
            }
            await batch.CancellationCallbacks.ConfigureAwait(false);
        }

        Publish(Outcome, result);
        return result;
    }

    public Task<OperationResult<Guid>> CancelAsync(Guid batchId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_active is not { } batch || batch.Id != batchId)
                return Task.FromResult(new OperationResult<Guid>(OperationStatus.Unavailable,
                    EvidenceKind.Simulated, batchId, "The batch is no longer active."));
            batch.Cancel();
            return Task.FromResult(new OperationResult<Guid>(OperationStatus.Succeeded, batch.Evidence, batchId));
        }
    }

    public IDisposable Subscribe(Action<BatchProgress> onProgress, Action<BatchOutcome> onOutcome)
    {
        Progress += onProgress;
        Outcome += onOutcome;
        return new Subscription(() =>
        {
            Progress -= onProgress;
            Outcome -= onOutcome;
        });
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
                return;
            _disposed = true;
            _active?.Cancel();
        }
        _windowEvents.Dispose();
    }

    private async Task<string?> PrepareAsync(ActiveBatch batch, ArrangeRequest request, CancellationToken token)
    {
        DisplaySnapshot snapshot;
        try
        {
            snapshot = await _displays.GetSnapshotAsync(token).ConfigureAwait(false);
        }
        catch (Exception error) when (error is not OperationCanceledException || !token.IsCancellationRequested)
        {
            batch.DisplayReadFailed = true;
            return $"Display information is unavailable. {error.Message}";
        }
        token.ThrowIfCancellationRequested();
        if (!Enum.IsDefined(request.Mode) || request.Intent is not ExplicitLayoutIntent intent)
            return "This engine requires an explicit fixture or MoveOnly layout.";
        if (snapshot.Revision != intent.ExpectedRevision)
            return "The requested topology revision is stale.";

        LayoutRequest layout;
        try
        {
            layout = new(intent.Definition, snapshot, intent.Matches, intent.Constraints);
        }
        catch (ArgumentException error)
        {
            return error.Message;
        }
        var resolution = _layouts.Resolve(layout);
        if (resolution.Status != LayoutStatus.Ready)
            return resolution.Findings.FirstOrDefault()?.Reason ?? "The layout has no ready targets.";
        var policy = _moveOnly ? SizingPolicy.MoveOnly : SizingPolicy.StrictFixture;
        if (!layout.Accepts(resolution, policy) || resolution.Targets.Any(target => !IsCurrent(target, snapshot)))
            return "A resolved target is stale, outside its display work area or inconsistent with the requested slots.";

        var discovered = await _windows.DiscoverAsync(token).ConfigureAwait(false);
        BatchProgress progress;
        lock (_gate)
        {
            token.ThrowIfCancellationRequested();
            batch.Evidence = discovered.Evidence;
            if (discovered.Status != OperationStatus.Succeeded)
                return discovered.Reason ?? "Window discovery failed.";

            if (request.Mode == ArrangeMode.All)
            {
                _session.Clear();
                _nextPosition = 0;
            }

            var jobs = ImmutableArray.CreateBuilder<Job>();
            foreach (var window in discovered.Value.OrderBy(window => window.ProcessStarted)
                         .ThenBy(window => window.Identity.Token, StringComparer.Ordinal)
                         .DistinctBy(window => window.Identity))
            {
                if (batch.Closed.Contains(window.Identity))
                    continue;
                _session.TryGetValue(window.Identity, out var reservation);
                if (reservation?.Status is OperationStatus.Succeeded or OperationStatus.Released
                    or OperationStatus.Cancelled)
                    continue;

                var sequence = reservation?.Assignment.Sequence ?? _nextPosition;
                var target = reservation is null
                    ? ReserveNext(layout.Definition, resolution.Targets)
                    : resolution.Targets.FirstOrDefault(target => target.Slot == reservation.Assignment.Slot);
                if (target is not null)
                    _session[window.Identity] = new(new(window.Identity, target.Slot, sequence,
                        target.SnapshotRevision, Released: false), null);
                jobs.Add(new(window.Identity, target, snapshot, reservation is null
                    ? "The layout has reached capacity." : "The reserved position is missing. Arrange all to reset assignments."));
            }
            batch.Jobs = jobs.ToImmutable();
            progress = batch.Progress();
        }
        Publish(Progress, progress);
        return null;
    }

    private ResolvedTarget? ReserveNext(LayoutDefinition definition, ImmutableArray<ResolvedTarget> targets)
    {
        if (_nextPosition >= targets.Length && (_moveOnly || definition.Overflow == OverflowPolicy.ReportCapacity))
            return null;
        return targets[(int)(_nextPosition++ % targets.Length)];
    }

    private static bool IsCurrent(ResolvedTarget target, DisplaySnapshot snapshot) =>
        target.Fits(snapshot);

    private void RecordResult(ActiveBatch batch, WindowResult result)
    {
        BatchProgress progress;
        lock (_gate)
        {
            if (batch.Closed.Contains(result.Identity))
                result = result with { Status = OperationStatus.Unavailable, Reason = "Window closed." };
            else if (batch.Adjusted.Contains(result.Identity))
                result = result with { Status = OperationStatus.Released, Reason = "Window manually adjusted." };

            if (_session.TryGetValue(result.Identity, out var reservation))
                _session[result.Identity] = new(reservation.Assignment with
                {
                    Released = result.Status is OperationStatus.Released or OperationStatus.Cancelled
                }, result.Status);
            batch.Results.Add(result with { Evidence = batch.Evidence });
            progress = batch.Progress();
        }
        Publish(Progress, progress);
    }

    private void OnWindowEvent(WindowEvent change)
    {
        lock (_gate)
        {
            switch (change.Kind)
            {
                case WindowEventKind.Closed:
                    _session.Remove(change.Identity);
                    _active?.Closed.Add(change.Identity);
                    break;
                case WindowEventKind.ManuallyAdjusted:
                    _active?.Adjusted.Add(change.Identity);
                    if (_session.TryGetValue(change.Identity, out var reservation))
                        _session[change.Identity] = new(reservation.Assignment with { Released = true },
                            OperationStatus.Released);
                    break;
            }
        }
    }

    private static BatchStatus GetStatus(ActiveBatch batch, string? reason)
    {
        var counts = batch.Counts();
        if (batch.Token.IsCancellationRequested || counts.Cancelled > 0)
            return BatchStatus.Cancelled;
        if (reason is not null || counts.Failed > 0)
            return BatchStatus.Failed;
        return counts.Released > 0 && counts.Completed == 0 ? BatchStatus.Released : BatchStatus.Completed;
    }

    private static void Publish<T>(Action<T>? observers, T value)
    {
        if (observers is null)
            return;
        foreach (Action<T> observer in observers.GetInvocationList())
        {
            try { observer(value); }
            catch (Exception error) { Trace.TraceError("Arrangement observer failed: {0}", error); }
        }
    }

    private sealed record Reservation(SessionAssignment Assignment, OperationStatus? Status);
    private sealed record Job(WindowIdentity Identity, ResolvedTarget? Target, DisplaySnapshot Snapshot, string UnassignedReason);

    private sealed class ActiveBatch(CancellationTokenSource cancellation)
    {
        public Guid Id { get; } = Guid.NewGuid();
        public EvidenceKind Evidence { get; set; } = EvidenceKind.Simulated;
        public bool DisplayReadFailed { get; set; }
        public ImmutableArray<Job> Jobs { get; set; } = [];
        public List<WindowResult> Results { get; } = [];
        public HashSet<WindowIdentity> Closed { get; } = [];
        public HashSet<WindowIdentity> Adjusted { get; } = [];
        public CancellationToken Token => cancellation.Token;
        public Task CancellationCallbacks { get; private set; } = Task.CompletedTask;

        public void Cancel()
        {
            if (!cancellation.IsCancellationRequested)
                CancellationCallbacks = cancellation.CancelAsync();
        }

        public BatchCounts Counts() => new(Jobs.Length - Results.Count,
            Results.Count(result => result.Status == OperationStatus.Succeeded),
            Results.Count(result => result.Status is OperationStatus.Failed or OperationStatus.Stale or OperationStatus.Unavailable),
            Results.Count(result => result.Status == OperationStatus.Released),
            Results.Count(result => result.Status == OperationStatus.Cancelled));

        public BatchProgress Progress() => new(Id, BatchStatus.Busy, Evidence, Counts(), [.. Results]);
        public BatchOutcome Outcome(BatchStatus status, string? reason) =>
            new(Id, status, Evidence, Counts(), [.. Results], reason, DisplayReadFailed);
    }

    private sealed class Subscription(Action remove) : IDisposable
    {
        private Action? _remove = remove;
        public void Dispose() => Interlocked.Exchange(ref _remove, null)?.Invoke();
    }
}

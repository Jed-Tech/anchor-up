using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Desktop.Foundation;

internal sealed class SampleEngine : IArrangementEngine
{
    private event Action<BatchProgress>? Progress;
    private event Action<BatchOutcome>? Outcome;
    private BatchProgress? _active;
    private CancellationTokenSource? _cancel;
    internal int Requests { get; private set; }

    // The foundation sample never retains window assignments.
    public void ApplyReset(SessionReset reset) { }

    public ArrangementState ReadState() => new([], _active);

    public async Task<BatchOutcome> StartAsync(ArrangeRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_active is not null)
            return new(_active.BatchId, BatchStatus.Busy, EvidenceKind.Simulated, _active.Counts, [], "Sample already running.");

        Requests++;
        var batchId = Guid.NewGuid();
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _cancel = cancel;
        _active = new(batchId, BatchStatus.Busy, EvidenceKind.Simulated, new(1, 0, 0, 0, 0), []);
        BatchOutcome result;
        try
        {
            Progress?.Invoke(_active);
            await Task.Delay(TimeSpan.FromMilliseconds(800), cancel.Token);
            result = request.Intent is not ExplicitLayoutIntent intent ||
                intent.Matches.Any(match => match.Status != MonitorMatchStatus.Resolved)
                ? new(batchId, BatchStatus.Failed, EvidenceKind.Simulated, new(0, 0, 1, 0, 0), [], "Sample monitor is unavailable.")
                : new(batchId, BatchStatus.Completed, EvidenceKind.Simulated, new(0, 1, 0, 0, 0), []);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            result = new(batchId, BatchStatus.Cancelled, EvidenceKind.Simulated, new(0, 0, 0, 0, 1), []);
        }
        finally
        {
            _active = null;
            _cancel = null;
        }

        Outcome?.Invoke(result);
        return result;
    }

    public Task<OperationResult<Guid>> CancelAsync(Guid batchId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var active = _active?.BatchId == batchId;
        if (active)
            _cancel?.Cancel();

        return Task.FromResult(new OperationResult<Guid>(active ? OperationStatus.Succeeded : OperationStatus.Unavailable,
            EvidenceKind.Simulated, batchId));
    }

    public IDisposable Subscribe(Action<BatchProgress> onProgress, Action<BatchOutcome> onOutcome)
    {
        Progress += onProgress;
        Outcome += onOutcome;
        return new Listener(() => { Progress -= onProgress; Outcome -= onOutcome; });
    }

    private sealed class Listener(Action unsubscribe) : IDisposable
    {
        private Action? _unsubscribe = unsubscribe;
        public void Dispose() => Interlocked.Exchange(ref _unsubscribe, null)?.Invoke();
    }
}

using System.Collections.Immutable;

namespace EveWindowArranger.Core.Contracts;

public enum ArrangeMode { All, New }
public sealed record ArrangeRequest(ArrangeMode Mode, LayoutRequest Layout);
public enum BatchStatus { Idle, Busy, Completed, Failed, Cancelled, Released }
public sealed record WindowResult(WindowIdentity Identity, OperationStatus Status, DesktopRect? Intended,
    DesktopRect? Observed, int Attempts, string? Reason = null);
public sealed record BatchCounts(int Pending, int Completed, int Failed, int Released, int Cancelled);
public sealed record BatchProgress(Guid BatchId, BatchStatus Status, EvidenceKind Evidence,
    BatchCounts Counts, ImmutableArray<WindowResult> Windows);
public sealed record BatchOutcome(Guid BatchId, BatchStatus Status, EvidenceKind Evidence,
    BatchCounts Counts, ImmutableArray<WindowResult> Windows, string? Reason = null);
public sealed record SessionAssignment(WindowIdentity Window, string PositionId, long SnapshotRevision, bool Released);
public sealed record ArrangementState(ImmutableArray<SessionAssignment> Assignments, BatchProgress? ActiveBatch);

public interface IArrangementEngine
{
    ArrangementState ReadState();
    Task<BatchOutcome> StartAsync(ArrangeRequest request, CancellationToken cancellationToken);
    Task<OperationResult<Guid>> CancelAsync(Guid batchId, CancellationToken cancellationToken);
    IDisposable Subscribe(Action<BatchProgress> onProgress, Action<BatchOutcome> onOutcome);
}

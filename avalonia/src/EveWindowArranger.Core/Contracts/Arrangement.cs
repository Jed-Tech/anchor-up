using System.Collections.Immutable;

namespace EveWindowArranger.Core.Contracts;

public enum ArrangeMode { All, New }
public abstract record ArrangementIntent;
public sealed record MonitorIntent(ImmutableArray<MonitorSettings>? Monitors) : ArrangementIntent;
public sealed record ExplicitLayoutIntent(LayoutDefinition Definition, long ExpectedRevision,
    ImmutableArray<MonitorMatchResult> Matches, ImmutableArray<WindowConstraints> Constraints) : ArrangementIntent;
public sealed record ArrangeRequest(ArrangeMode Mode, ArrangementIntent Intent);
public enum BatchStatus { Idle, Busy, Completed, Failed, Cancelled, Released }
public sealed record WindowResult(WindowIdentity Identity, OperationStatus Status, DesktopRect? Intended,
    DesktopRect? Observed, int Attempts, string? Reason = null, DesktopRect? Adjusted = null,
    EvidenceKind Evidence = EvidenceKind.Simulated);
public sealed record BatchCounts(int Pending, int Completed, int Failed, int Released, int Cancelled);
public sealed record BatchProgress(Guid BatchId, BatchStatus Status, EvidenceKind Evidence,
    BatchCounts Counts, ImmutableArray<WindowResult> Windows);
public sealed record BatchOutcome(Guid BatchId, BatchStatus Status, EvidenceKind Evidence,
    BatchCounts Counts, ImmutableArray<WindowResult> Windows, string? Reason = null, bool DisplayReadFailed = false);
public sealed record SessionAssignment(WindowIdentity Window, SlotKey Slot, long Sequence, long SnapshotRevision, bool Released);
public sealed record ArrangementState(ImmutableArray<SessionAssignment> Assignments, BatchProgress? ActiveBatch);

public interface IArrangementEngine
{
    ArrangementState ReadState();
    void ApplyReset(SessionReset reset);
    Task<BatchOutcome> StartAsync(ArrangeRequest request, CancellationToken cancellationToken);
    Task<OperationResult<Guid>> CancelAsync(Guid batchId, CancellationToken cancellationToken);
    IDisposable Subscribe(Action<BatchProgress> onProgress, Action<BatchOutcome> onOutcome);
}

using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Core.Arrangement;

public sealed partial class ArrangementEngine
{
    private async Task<WindowResult> PlaceMoveOnlyAsync(ActiveBatch batch, Job job)
    {
        WindowResult Result(OperationStatus status, string? reason, DesktopRect? intended = null,
            DesktopRect? observed = null, int attempts = 0) => new(job.Identity, status, intended, observed, attempts, reason);
        if (job.Target is not { } target)
            return Result(OperationStatus.Unavailable, job.UnassignedReason);
        if (target.Constraints.State != ConstraintState.MoveOnly)
            return Result(OperationStatus.Unavailable, "The preview is not a move-only destination.");
        if (_windows is not IMoveOnlyWindowBackend guarded)
            return Result(OperationStatus.Unavailable, "The window backend cannot validate the source frame.");
        var context = new WindowOperationContext(target.Display, target.Bounds.Space, target.SnapshotRevision);
        var token = batch.Token;
        token.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (batch.Closed.Contains(job.Identity)) return Result(OperationStatus.Unavailable, "Window closed.");
            if (batch.Adjusted.Contains(job.Identity)) return Result(OperationStatus.Released, "Window manually adjusted.");
        }
        var observation = await _windows.ObserveAsync(job.Identity, context, token).ConfigureAwait(false);
        if (observation.Status != OperationStatus.Succeeded || observation.Value is not { } current ||
            current.Window.Identity != job.Identity || current.SnapshotRevision != context.SnapshotRevision ||
            current.Window.Readiness != WindowReadiness.Ready ||
            (current.Window.State & (WindowState.Minimized | WindowState.Maximized)) != 0)
            return Result(OperationStatus.Unavailable, observation.Reason ?? "Window identity or state is unavailable.");
        var snapshot = await _displays.GetSnapshotAsync(token).ConfigureAwait(false);
        var plan = MoveOnlyTarget.Plan(target, snapshot, current.Window.VisibleBounds);
        if (plan.Status != OperationStatus.Succeeded || plan.Value is not { } destination)
            return Result(plan.Status, plan.Reason, observed: current.Window.VisibleBounds);
        lock (_gate)
        {
            token.ThrowIfCancellationRequested();
            if (batch.Closed.Contains(job.Identity)) return Result(OperationStatus.Unavailable, "Window closed.");
            if (batch.Adjusted.Contains(job.Identity)) return Result(OperationStatus.Released, "Window manually adjusted.");
        }
        var movement = await guarded.MoveUnchangedAsync(job.Identity,
            new(target.PositionId, target.Display, destination, target.Constraints, target.PermitsOverlap,
                target.Slot, target.Policy, target.Horizontal, target.Vertical),
            current.Window.VisibleBounds!.Value, token).ConfigureAwait(false);
        var after = movement.Value?.Window.VisibleBounds;
        if (movement.Status != OperationStatus.Succeeded || movement.Value?.Window.Identity != job.Identity ||
            movement.Value?.SnapshotRevision != context.SnapshotRevision || after is not { } actual || !Near(actual, destination))
            return Result(movement.Status == OperationStatus.Succeeded ? OperationStatus.Failed : movement.Status,
                movement.Reason ?? "The move could not be verified.", destination, after, 1);
        return Result(OperationStatus.Succeeded, null, destination, after, 1);
    }
}

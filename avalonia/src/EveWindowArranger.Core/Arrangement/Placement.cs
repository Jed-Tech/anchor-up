using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;

namespace EveWindowArranger.Core.Arrangement;

public sealed partial class ArrangementEngine
{
    private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(25);
    private static readonly TimeSpan Stability = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(6);

    private bool Released(ActiveBatch batch, WindowIdentity id)
    {
        batch.Token.ThrowIfCancellationRequested();
        lock (_gate)
            return batch.Adjusted.Contains(id) || batch.Closed.Contains(id);
    }

    private static bool Normal(WindowDescriptor window) =>
        (window.State & (WindowState.Minimized | WindowState.Maximized)) == 0;

    private static bool Near(DesktopRect a, DesktopRect b) =>
        a.Space == b.Space && Math.Abs(a.X - b.X) <= 2 && Math.Abs(a.Y - b.Y) <= 2 &&
        Math.Abs(a.X + a.Width - b.X - b.Width) <= 2 && Math.Abs(a.Y + a.Height - b.Y - b.Height) <= 2;

    private static bool AnchorVisible(Job job, DesktopRect frame)
    {
        var target = job.Target!;
        var work = job.Snapshot.RequireDisplay(target.Display).WorkArea;
        var x = frame.X + (target.Horizontal == HorizontalAnchor.Right ? frame.Width : 0);
        var y = frame.Y + (target.Vertical == VerticalAnchor.Bottom ? frame.Height : 0);
        return x >= work.X && x <= work.X + work.Width && y >= work.Y && y <= work.Y + work.Height;
    }

    private async Task RunBatchAsync(ActiveBatch batch)
    {
        // Native dispatch posts asynchronously. Await all settling loops before changing Z order.
        var results = await Task.WhenAll(batch.Jobs.Select(job => PlaceAsync(batch, job))).ConfigureAwait(false);
        var ready = batch.Jobs.Where((job, i) => results[i].Status == OperationStatus.Succeeded &&
            !Released(batch, job.Identity)).ToArray();
        if (ready.Length > 0)
        {
            var (failure, focusOnly) = await FinishAsync(batch, ready).ConfigureAwait(false);
            for (var i = 0; i < results.Length; i++)
            {
                if (results[i].Status != OperationStatus.Succeeded)
                    continue;
                var job = batch.Jobs[i];
                if (Released(batch, job.Identity))
                    continue;
                var final = await _windows.ObserveAsync(job.Identity, new(job.Snapshot, job.Target!.Display),
                    batch.Token).ConfigureAwait(false);
                var window = final.Value?.Window;
                var observed = window?.VisibleBounds;
                if (window is not null && !Normal(window))
                {
                    results[i] = results[i] with { Status = OperationStatus.Released,
                        Reason = "Window state changed.", Observed = observed };
                    continue;
                }
                var reason = final.Status != OperationStatus.Succeeded || window?.Identity != job.Identity ||
                    final.Value?.SnapshotRevision != job.Snapshot.Revision || observed is not { } frame ||
                    !Near(frame, results[i].Adjusted ?? job.Target.Bounds) || !AnchorVisible(job, frame) ||
                    frame.Width < job.Target.Bounds.Width - 2 || frame.Height < job.Target.Bounds.Height - 2
                    ? "Final frame could not be verified." : focusOnly && job != batch.Jobs[^1] ? null : failure;
                results[i] = results[i] with { Observed = observed, Reason = reason,
                    Status = reason is null ? OperationStatus.Succeeded : OperationStatus.Failed };
            }
        }
        foreach (var result in results)
            RecordResult(batch, result);
    }

    private async Task<(string? Reason, bool FocusOnly)> FinishAsync(ActiveBatch batch, Job[] ready)
    {
        var snapshot = ready[0].Snapshot;
        var token = batch.Token;
        ImmutableArray<WindowIdentity> ids = [.. ready.Select(j => j.Identity)];
        var initial = await _batchWindows.ObserveStackAsync(snapshot, ids, token).ConfigureAwait(false);
        if (initial.Status != OperationStatus.Succeeded || initial.Value is not { } before ||
            before.BottomToTop.IsDefault || before.BottomToTop.Length != ids.Length ||
            !ids.ToHashSet().SetEquals(before.BottomToTop.Select(e => e.Identity)))
            return ("Initial window order is unavailable.", false);
        var entries = before.BottomToTop.ToDictionary(e => e.Identity);
        ImmutableArray<StackEntry> order = [.. ids.Select(id => entries[id]).OrderBy(e => e.Band)];
        if (ids.Any(id => Released(batch, id)))
            return ("Window changed before stacking.", false);
        if (!order.SequenceEqual(before.BottomToTop))
        {
            var stack = await _batchWindows.RestackWithinBandsAsync(snapshot, order, token).ConfigureAwait(false);
            if (stack.Status != OperationStatus.Succeeded)
                return (stack.Reason ?? "Restacking failed.", false);
        }

        var last = ready[^1];
        string? focusFailure = null;
        if (last == batch.Jobs[^1] && !Released(batch, last.Identity))
        {
            var activation = await _windows.ActivateAsync(last.Identity, new(snapshot, last.Target!.Display), token)
                .ConfigureAwait(false);
            if (activation.Status != OperationStatus.Succeeded)
                focusFailure = activation.Reason ?? "Activation request was denied.";
        }
        // User input can revoke foreground permission. Do not take focus back by
        // force, and still verify the independently requested stack.
        await Task.Delay(Stability, _clock, token).ConfigureAwait(false);
        var check = await _batchWindows.ObserveStackAsync(snapshot, ids, token).ConfigureAwait(false);
        if (check.Status != OperationStatus.Succeeded || check.Value is not { } after ||
            after.BottomToTop.IsDefault || !order.SequenceEqual(after.BottomToTop))
            return (focusFailure is null ? "Final stacking verification failed." :
                $"Final stacking verification failed. {focusFailure}", false);
        if (last == batch.Jobs[^1] && after.Foreground != last.Identity)
            focusFailure ??= "Foreground verification failed.";
        return (focusFailure, true);
    }

    private async Task<WindowResult> PlaceAsync(ActiveBatch batch, Job job)
    {
        var id = job.Identity;
        var target = job.Target;
        DesktopRect? observed = null, adjusted = null;
        WindowResult Result(OperationStatus status, string? reason) =>
            new(id, status, target?.Bounds, observed, job.Attempts, reason, adjusted);
        if (target is null)
            return Result(OperationStatus.Unavailable, "Reserved position unavailable. Arrange all to reset assignments.");
        var context = new WindowOperationContext(job.Snapshot, target.Display);
        var token = batch.Token;
        var start = _clock.GetTimestamp();
        var changed = start;
        var restoring = false;
        var wasNormal = false;
        var dispatch = true;
        DesktopRect? postedFrom = null;
        while (_clock.GetElapsedTime(start) < Budget)
        {
            if (Released(batch, id))
                return Result(OperationStatus.Released, "Manual adjustment.");
            var read = await _windows.ObserveAsync(id, context, token).ConfigureAwait(false);
            if (read.Status != OperationStatus.Succeeded)
                return Result(read.Status, read.Reason);
            if (read.Value is not { Window: var window } || window.Identity != id ||
                read.Value.SnapshotRevision != job.Snapshot.Revision)
                return Result(OperationStatus.Stale, "Window or snapshot changed.");
            if (Released(batch, id))
                return Result(OperationStatus.Released, "Manual adjustment.");
            if (!Normal(window))
            {
                if (wasNormal)
                    return Result(OperationStatus.Released, "Window state changed.");
                if (!restoring)
                {
                    restoring = true;
                    var restore = await _windows.RestoreAsync(id, context, token).ConfigureAwait(false);
                    if (restore.Status != OperationStatus.Succeeded)
                        return Result(restore.Status, restore.Reason);
                }
            }
            else if (window.Readiness == WindowReadiness.Ready && window.VisibleBounds is { } frame)
            {
                wasNormal = true;
                if (frame.Space != context.Space || frame.Width <= 0 || frame.Height <= 0)
                    return Result(OperationStatus.Failed, "Invalid visible frame.");
                if (observed != frame)
                {
                    observed = frame;
                    changed = _clock.GetTimestamp();
                }
                if (!dispatch && _clock.GetElapsedTime(changed) >= Stability)
                {
                    if (Near(frame, adjusted ?? target.Bounds) && AnchorVisible(job, frame) &&
                        frame.Width >= target.Bounds.Width - 2 && frame.Height >= target.Bounds.Height - 2)
                        return Result(OperationStatus.Succeeded, null);
                    // Async SetWindowPos may still be queued. Do not treat an unchanged
                    // source as the settled response after just one stability interval.
                    if (postedFrom == frame && _clock.GetElapsedTime(changed) < TimeSpan.FromSeconds(1))
                    {
                        await Task.Delay(Poll, _clock, token).ConfigureAwait(false);
                        continue;
                    }
                    if (frame.Width >= target.Bounds.Width - 2 && frame.Height >= target.Bounds.Height - 2 &&
                        (frame.Width > target.Bounds.Width || frame.Height > target.Bounds.Height))
                    {
                        adjusted = LayoutProjection.AtAnchor(target, frame.Width, frame.Height);
                        if (Near(frame, adjusted.Value) && AnchorVisible(job, frame))
                            return Result(OperationStatus.Succeeded, null);
                    }
                    else if (adjusted.HasValue)
                        return Result(OperationStatus.Failed, "Client size changed during correction.");
                    dispatch = true;
                }
                if (dispatch)
                {
                    if (job.Attempts >= 4 || _clock.GetElapsedTime(start) >= Budget)
                        break;
                    postedFrom = frame;
                    job.Attempts++;
                    var move = adjusted is { } bounds
                        ? await _batchWindows.CorrectPositionAsync(job.Snapshot, id,
                            new(target.PositionId, target.Display, bounds, target.Constraints, true, target.Slot,
                                target.Policy, target.Horizontal, target.Vertical), frame, token).ConfigureAwait(false)
                        : await _batchWindows.ResizeWithoutActivationOrReorderAsync(job.Snapshot, id, target, token)
                            .ConfigureAwait(false);
                    if (move.Status != OperationStatus.Succeeded)
                        return Result(move.Status, move.Reason);
                    changed = _clock.GetTimestamp();
                    dispatch = false;
                }
            }
            await Task.Delay(Poll, _clock, token).ConfigureAwait(false);
        }
        return Result(OperationStatus.Failed, "Placement did not settle within the allowed time or attempts.");
    }
}

using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Core.Arrangement;

public sealed partial class ArrangementEngine
{
    private static readonly TimeSpan ActiveDeadline = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan StablePeriod = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan ObserveInterval = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan RetryInterval = TimeSpan.FromMilliseconds(350);
    private static readonly TimeSpan RestoreInterval = TimeSpan.FromMilliseconds(250);
    private const int MoveLimit = 4;
    private const int PixelTolerance = 2;

    private async Task<WindowResult> PlaceAsync(ActiveBatch batch, Job job)
    {
        DesktopRect? observed = null;
        var attempts = 0;
        var retryReason = "Placement did not settle within six seconds.";
        WindowResult Result(OperationStatus status, string? reason) =>
            new(job.Identity, status, job.Target?.Bounds, observed, attempts, reason);

        if (batch.Token.IsCancellationRequested)
            return Result(OperationStatus.Cancelled, "Arrangement cancelled.");
        if (job.Target is not { } target)
            return Result(OperationStatus.Failed, job.UnassignedReason);

        using var timeout = new CancellationTokenSource(ActiveDeadline, _clock);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(batch.Token, timeout.Token);
        var token = linked.Token;
        var context = new WindowOperationContext(target.Display, target.Bounds.Space, target.SnapshotRevision);
        var restored = false;
        long? stableSince = null;

        async Task<WindowResult?> CheckAsync()
        {
            token.ThrowIfCancellationRequested();
            var snapshot = await _displays.GetSnapshotAsync(token).ConfigureAwait(false);
            lock (_gate)
            {
                token.ThrowIfCancellationRequested();
                if (batch.Closed.Contains(job.Identity))
                    return Result(OperationStatus.Unavailable, "Window closed.");
                if (batch.Adjusted.Contains(job.Identity))
                    return Result(OperationStatus.Released, "Window manually adjusted.");
            }
            return IsCurrent(target, snapshot) ? null : Result(OperationStatus.Stale, "Display topology changed.");
        }

        try
        {
            while (true)
            {
                if (await CheckAsync().ConfigureAwait(false) is { } stopped)
                    return stopped;
                var observation = await _windows.ObserveAsync(job.Identity, context, token).ConfigureAwait(false);
                if (IsTerminal(observation.Status))
                    return Result(observation.Status, observation.Reason);
                if (observation.Status != OperationStatus.Succeeded || observation.Value is not { } current ||
                    current.Window.Readiness != WindowReadiness.Ready)
                {
                    stableSince = null;
                    retryReason = observation.Reason ?? "Window is not ready.";
                    await Task.Delay(RetryInterval, _clock, token).ConfigureAwait(false);
                    continue;
                }
                if (current.SnapshotRevision != context.SnapshotRevision || current.Window.Identity != job.Identity)
                    return Result(OperationStatus.Stale, "Window observation identity or revision changed.");

                observed = current.Window.VisibleBounds;
                if ((current.Window.State & (WindowState.Minimized | WindowState.Maximized)) != 0)
                {
                    if (attempts > 0)
                        return Result(OperationStatus.Released, "Window was minimized or maximized during placement.");
                    if (!restored)
                    {
                        if (await CheckAsync().ConfigureAwait(false) is { } beforeRestore)
                            return beforeRestore;
                        var restore = await _windows.RestoreAsync(job.Identity, context, token).ConfigureAwait(false);
                        if (IsTerminal(restore.Status))
                            return Result(restore.Status, restore.Reason);
                        restored = restore.Status == OperationStatus.Succeeded;
                        retryReason = restore.Reason ?? "Window did not leave its minimized or maximized state.";
                    }
                    await Task.Delay(RestoreInterval, _clock, token).ConfigureAwait(false);
                    continue;
                }

                if (attempts > 0 && observed is { } bounds && Near(bounds, target.Bounds))
                {
                    stableSince ??= _clock.GetTimestamp();
                    if (_clock.GetElapsedTime(stableSince.Value) >= StablePeriod)
                    {
                        if (await CheckAsync().ConfigureAwait(false) is { } beforeActivation)
                            return beforeActivation;
                        var activation = await _windows.ActivateAsync(job.Identity, context, token).ConfigureAwait(false);
                        if (IsTerminal(activation.Status))
                            return Result(activation.Status, activation.Reason);
                        if (activation.Status == OperationStatus.Succeeded)
                        {
                            var confirmed = await _windows.ObserveAsync(job.Identity, context, token).ConfigureAwait(false);
                            if (IsTerminal(confirmed.Status))
                                return Result(confirmed.Status, confirmed.Reason);
                            if (confirmed.Status == OperationStatus.Succeeded && confirmed.Value is { } confirmation &&
                                confirmation.SnapshotRevision == context.SnapshotRevision &&
                                confirmation.Window.Identity == job.Identity &&
                                confirmation.Window.State.HasFlag(WindowState.Foreground) &&
                                confirmation.Window.VisibleBounds is { } finalBounds && Near(finalBounds, target.Bounds))
                            {
                                observed = finalBounds;
                                return await CheckAsync().ConfigureAwait(false) ?? Result(OperationStatus.Succeeded, null);
                            }
                        }
                        retryReason = activation.Reason ?? "Foreground and geometry could not be verified.";
                        stableSince = null;
                        await Task.Delay(RetryInterval, _clock, token).ConfigureAwait(false);
                        continue;
                    }
                }
                else
                {
                    stableSince = null;
                    if (attempts < MoveLimit)
                    {
                        if (await CheckAsync().ConfigureAwait(false) is { } beforeMove)
                            return beforeMove;
                        attempts++;
                        var movement = await _windows.MoveAsync(job.Identity, target, token).ConfigureAwait(false);
                        if (IsTerminal(movement.Status))
                            return Result(movement.Status, movement.Reason);
                        if (movement.Status != OperationStatus.Succeeded)
                        {
                            retryReason = movement.Reason ?? "Move failed.";
                            await Task.Delay(RetryInterval, _clock, token).ConfigureAwait(false);
                            continue;
                        }
                        retryReason = "Placement did not settle within six seconds.";
                    }
                }
                await Task.Delay(ObserveInterval, _clock, token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (batch.Token.IsCancellationRequested)
        {
            return Result(OperationStatus.Cancelled, "Arrangement cancelled.");
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            return Result(OperationStatus.Failed, retryReason);
        }
    }

    private static bool IsTerminal(OperationStatus status) =>
        status is OperationStatus.Stale or OperationStatus.Unavailable or OperationStatus.Released or OperationStatus.Cancelled;

    private static bool Near(DesktopRect actual, DesktopRect expected) =>
        actual.Space == expected.Space &&
        Math.Abs(actual.X - expected.X) <= PixelTolerance &&
        Math.Abs(actual.Y - expected.Y) <= PixelTolerance &&
        Math.Abs(actual.X + actual.Width - expected.X - expected.Width) <= PixelTolerance &&
        Math.Abs(actual.Y + actual.Height - expected.Y - expected.Height) <= PixelTolerance;
}

namespace EveWindowArranger.Core.Tests.Arrangement;

internal sealed class ManualPlacementTime : TimeProvider
{
    private readonly object _gate = new();
    private readonly HashSet<ScheduledTimer> _timers = [];
    private long _now;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;
    public override long GetTimestamp() => Interlocked.Read(ref _now);

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ScheduledTimer(this, callback, state);
        timer.Change(dueTime, period);
        return timer;
    }

    internal async Task<T> Complete<T>(Task<T> task)
    {
        // Advance single one-shot timers in delivery order. Cancellation may resume
        // the test subject asynchronously before it schedules its next timer.
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!task.IsCompleted)
        {
            limit.Token.ThrowIfCancellationRequested();
            if (!AdvanceNext())
                await Task.Delay(1, limit.Token);
        }
        return await task;
    }

    private bool AdvanceNext()
    {
        ScheduledTimer? next;
        lock (_gate)
        {
            next = _timers.MinBy(timer => timer.Due);
            if (next is null)
                return false;
            _timers.Remove(next);
            Interlocked.Exchange(ref _now, next.Due);
        }
        next.Fire();
        return true;
    }

    private sealed class ScheduledTimer(ManualPlacementTime owner, TimerCallback callback, object? state) : ITimer
    {
        private bool _disposed;
        public long Due { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            if (period != Timeout.InfiniteTimeSpan)
                throw new NotSupportedException("Placement schedules only one-shot timers.");
            lock (owner._gate)
            {
                if (_disposed)
                    return false;
                owner._timers.Remove(this);
                if (dueTime != Timeout.InfiniteTimeSpan)
                {
                    Due = owner.GetTimestamp() + dueTime.Ticks;
                    owner._timers.Add(this);
                }
                return true;
            }
        }

        public void Fire() => callback(state);

        public void Dispose()
        {
            lock (owner._gate)
            {
                _disposed = true;
                owner._timers.Remove(this);
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}

using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Windows.WindowControl;

public sealed record FixtureWindowMeasurement(FixtureWindowKey Target, bool Present, DesktopRect? VisibleBounds,
    bool? Foreground, int? StackPosition);
public sealed record FixtureMeasurementFrame(long Sequence, DateTimeOffset ObservedAt,
    ImmutableArray<FixtureWindowMeasurement> Windows);
public sealed record FixtureEventMeasurement(long Sequence, DateTimeOffset ObservedAt, FixtureWindowKey Target,
    FixtureDesktopEventKind Kind, uint NativeEventTime);

public sealed class FixtureMeasurementObserver : IDisposable
{
    private readonly RunScopedFixtureApi _api;
    private readonly TimeProvider _clock;
    private readonly IDisposable _subscription;
    private readonly object _gate = new();
    private readonly List<FixtureEventMeasurement> _events = [];
    private long _sequence;
    private bool _disposed;

    internal FixtureMeasurementObserver(RunScopedFixtureApi api, TimeProvider clock)
    {
        (_api, _clock) = (api, clock);
        _subscription = api.Watch(OnEvent);
    }

    // A frame samples USER32/DWM directly through the probe. Stack positions are
    // zero-based desktop positions, including gaps occupied by unrelated windows.
    public FixtureMeasurementFrame Capture()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            var readings = _api.Capture();
            return new(++_sequence, _clock.GetUtcNow(), readings);
        }
    }

    public ImmutableArray<FixtureEventMeasurement> ReadEvents()
    {
        lock (_gate)
            return [.. _events];
    }

    public void Dispose()
    {
        lock (_gate)
            _disposed = true;
        _subscription.Dispose();
    }

    private void OnEvent(FixtureWindowKey key, FixtureDesktopEvent change)
    {
        lock (_gate)
        {
            if (!_disposed)
                _events.Add(new(++_sequence, _clock.GetUtcNow(), key, change.Kind, change.NativeEventTime));
        }
    }
}

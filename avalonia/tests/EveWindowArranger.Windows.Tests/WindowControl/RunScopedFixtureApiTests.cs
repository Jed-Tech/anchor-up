using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Windows.WindowControl;
using Xunit;

namespace EveWindowArranger.Windows.Tests.WindowControl;

public sealed class RunScopedFixtureApiTests
{
    private static readonly Guid Run = Guid.Parse("68b77aa5-3e57-46d4-83a9-0e31aab55d1c");
    private static readonly FixtureWindowRegistration First = Registration(100, 27, 43, "first");
    private static readonly FixtureWindowRegistration Second = Registration(101, 28, 44, "second");
    private static readonly DesktopRect Requested = Rect(-10, 25, 820, 640);

    [Fact]
    public void DispatchRequiresTheFullKeyAndOnlyUsesTheRegisteredHandle()
    {
        var desktop = new TestDesktop(First, Second);
        using var api = Open(desktop);
        var wrongRun = First.Key with { RunId = Guid.NewGuid() };
        var wrongProcess = First.Key with { ProcessId = Second.Key.ProcessId };
        var wrongStart = First.Key with { ProcessStarted = First.Key.ProcessStarted.AddTicks(1) };
        var unknownWindow = First.Key with { Token = new("unregistered") };
        foreach (var key in new[] { wrongRun, wrongProcess, wrongStart, unknownWindow })
        {
            Assert.Null(api.Read(key));
            Assert.False(api.RestoreWithoutActivation(key));
            Assert.False(api.PositionWithoutActivation(key, Requested));
            Assert.False(api.ActivateAndRaise(key, true));
        }
        Assert.Empty(desktop.Effects);
        Assert.Equal(EvidenceKind.Simulated, api.Evidence);
        Assert.True(api.RestoreWithoutActivation(First.Key));
        Assert.True(api.PositionWithoutActivation(Second.Key, Requested));
        Assert.True(api.ActivateAndRaise(First.Key, true));
        Assert.Collection(desktop.Effects,
            effect => Assert.Equal(new Effect(First, "restore"), effect),
            effect => Assert.Equal(new Effect(Second, "move", Requested), effect),
            effect => Assert.Equal(new Effect(First, "activate", PreserveTopmost: true), effect));
    }

    [Fact]
    public void ReuseAndDestroyRevokeTheFixtureEvenWhenTheHandleRemainsReadable()
    {
        var desktop = new TestDesktop(First, Second);
        using var api = Open(desktop);
        using var observer = api.CreateObserver();
        var events = new List<(FixtureWindowKey, WindowEventKind)>();
        using var subscription = api.Subscribe((key, kind) => events.Add((key, kind)));

        desktop.Live[First.Handle] = First with { Key = First.Key with { Token = new("reused") } };
        Assert.False(api.PositionWithoutActivation(First.Key, Requested));
        Assert.Null(api.Read(First.Key));
        desktop.Emit(new(Second.Handle, First.ThreadId, FixtureDesktopEventKind.Destroyed, 8));
        Assert.Empty(events);

        desktop.Emit(new(Second.Handle, Second.ThreadId, FixtureDesktopEventKind.Destroyed, 9));
        desktop.Emit(new(Second.Handle, Second.ThreadId, FixtureDesktopEventKind.Foreground, 10));
        Assert.False(api.ActivateAndRaise(Second.Key, false));
        Assert.False(api.RestoreWithoutActivation(Second.Key));
        Assert.Empty(api.ReadStack());
        Assert.Empty(desktop.Effects);
        Assert.Equal((Second.Key, WindowEventKind.Closed), Assert.Single(events));
        Assert.Equal(FixtureDesktopEventKind.Destroyed, Assert.Single(observer.ReadEvents()).Kind);
        Assert.All(observer.Capture().Windows, measurement => Assert.False(measurement.Present));
    }

    [Fact]
    public void CapturesGeometryForegroundAndStackOrderIndependentlyOfAcceptedEffects()
    {
        var desktop = new TestDesktop(First, Second) { Foreground = First.Handle, ZOrder = [888, First.Handle, Second.Handle] };
        using var api = Open(desktop);
        using var observer = api.CreateObserver();
        var before = observer.Capture();
        Assert.True(api.PositionWithoutActivation(Second.Key, Requested));
        Assert.True(api.ActivateAndRaise(Second.Key, false));
        Assert.Empty(observer.ReadEvents());
        var unchanged = observer.Capture();
        Assert.Equal(before.Windows.ToArray(), unchanged.Windows.ToArray());

        var actual = Rect(-7, 23, 810, 635);
        desktop.Bounds[Second.Handle] = actual;
        desktop.Emit(new(Second.Handle, Second.ThreadId, FixtureDesktopEventKind.LocationChanged, 150));
        desktop.Foreground = Second.Handle;
        desktop.ZOrder = [888, Second.Handle, First.Handle];
        desktop.Emit(new(Second.Handle, Second.ThreadId, FixtureDesktopEventKind.Foreground, 153));
        var after = observer.Capture();
        var second = Assert.Single(after.Windows, window => window.Target == Second.Key);
        Assert.Equal(actual, second.VisibleBounds);
        Assert.True(second.Foreground);
        Assert.Equal(1, second.StackPosition);
        var first = Assert.Single(after.Windows, window => window.Target == First.Key);
        Assert.False(first.Foreground);
        Assert.Equal(2, first.StackPosition);
        Assert.Equal(new[] { Second.Key, First.Key }, api.ReadStack().ToArray());
        Assert.Collection(observer.ReadEvents(),
            movement => Assert.Equal((3L, FixtureDesktopEventKind.LocationChanged, 150U),
                (movement.Sequence, movement.Kind, movement.NativeEventTime)),
            foreground => Assert.Equal((4L, FixtureDesktopEventKind.Foreground, 153U),
                (foreground.Sequence, foreground.Kind, foreground.NativeEventTime)));
        Assert.Equal(5, after.Sequence);
    }

    [Fact]
    public void InvalidatedSamplesWithholdGeometryAndAbsentDesktopDataStaysUnknown()
    {
        var desktop = new TestDesktop(First, Second) { ZOrder = default, Foreground = 0 };
        using var api = Open(desktop);
        using var observer = api.CreateObserver();
        desktop.OnMeasure = handle =>
        {
            if (handle == Second.Handle)
                desktop.Live.Remove(handle);
        };
        var frame = observer.Capture();
        var first = Assert.Single(frame.Windows, measurement => measurement.Target == First.Key);
        Assert.True(first.Present);
        Assert.Null(first.Foreground);
        Assert.Null(first.StackPosition);
        var second = Assert.Single(frame.Windows, measurement => measurement.Target == Second.Key);
        Assert.False(second.Present);
        Assert.Null(second.VisibleBounds);
        Assert.Null(second.Foreground);
        Assert.Null(second.StackPosition);
    }

    [Fact]
    public void DisposingStopsDispatchAndUnsubscribesWithoutReportingUnrelatedEvents()
    {
        var desktop = new TestDesktop(First, Second);
        using var api = Open(desktop);
        using var observer = api.CreateObserver();
        var events = new List<(FixtureWindowKey, WindowEventKind)>();
        using var subscription = api.Subscribe((key, kind) => events.Add((key, kind)));
        desktop.Emit(new(700, First.ThreadId, FixtureDesktopEventKind.LocationChanged, 9));
        desktop.Emit(new(First.Handle, First.ThreadId, FixtureDesktopEventKind.MoveSizeStarted, 10));
        Assert.Equal((First.Key, WindowEventKind.ManuallyAdjusted), Assert.Single(events));

        observer.Dispose();
        desktop.Emit(new(First.Handle, First.ThreadId, FixtureDesktopEventKind.Foreground, 11));
        Assert.Single(observer.ReadEvents());
        api.Dispose();
        Assert.True(desktop.Disposed);
        Assert.Equal(0, desktop.Subscriptions);
        Assert.False(api.ActivateAndRaise(First.Key, false));
        Assert.Empty(desktop.Effects);
    }

    [Fact]
    public void ForeignAndDuplicateRegistrationsAreRejectedBeforeSubscribing()
    {
        var desktop = new TestDesktop(First, Second);
        var duplicateHandle = Second with { Handle = First.Handle };
        var duplicateToken = Second with { Key = Second.Key with { Token = First.Key.Token } };
        Assert.Throws<ArgumentException>(() => new RunScopedFixtureApi(Guid.NewGuid(), desktop, [First]));
        Assert.Throws<ArgumentException>(() => new RunScopedFixtureApi(Run, desktop, [First, duplicateHandle]));
        Assert.Throws<ArgumentException>(() => new RunScopedFixtureApi(Run, desktop, [First, duplicateToken]));
        Assert.False(OpenAndRejectNonWindowsRect(desktop));
        Assert.Empty(desktop.Effects);
        Assert.Equal(0, desktop.Subscriptions);
    }

    private static bool OpenAndRejectNonWindowsRect(TestDesktop desktop)
    {
        using var api = Open(desktop);
        return api.PositionWithoutActivation(First.Key, new(1, 1, 20, 30, CoordinateSpace.MacDesktopPoints));
    }

    private static RunScopedFixtureApi Open(TestDesktop desktop) => new(Run, desktop, [First, Second]);

    private static FixtureWindowRegistration Registration(int pid, int handle, uint thread, string token) =>
        new(new(Run, pid, DateTimeOffset.UnixEpoch.AddSeconds(pid), new(token)), handle, thread);

    private static DesktopRect Rect(int x, int y, int width, int height) =>
        new(x, y, width, height, CoordinateSpace.WindowsPhysicalPixels);

    private sealed record Effect(FixtureWindowRegistration Target, string Kind, DesktopRect? OuterBounds = null,
        bool? PreserveTopmost = null);

    private sealed class TestDesktop(params FixtureWindowRegistration[] fixtures) : IFixtureDesktop
    {
        private event Action<FixtureDesktopEvent>? Changed;
        public Dictionary<nint, FixtureWindowRegistration> Live { get; } = fixtures.ToDictionary(window => window.Handle);
        public Dictionary<nint, DesktopRect> Bounds { get; } = fixtures.ToDictionary(window => window.Handle,
            _ => Rect(5, 20, 800, 600));
        public ImmutableArray<nint> ZOrder { get; set; } = [.. fixtures.Select(window => window.Handle)];
        public List<Effect> Effects { get; } = [];
        public int Subscriptions { get; private set; }
        public nint Foreground { get; set; }
        public Action<nint>? OnMeasure { get; set; }
        public bool Disposed { get; private set; }

        public bool IsCurrent(FixtureWindowRegistration window) => Live.GetValueOrDefault(window.Handle) == window;

        public FixtureWindowSnapshot? ReadWindow(FixtureWindowRegistration window) => IsCurrent(window)
            ? new(window.Key, "AutoHotkey64.exe", "AutoHotkeyGUI", null, true, false, 0x40000, 0, false,
                Rect(100, 100, 200, 200), Rect(200, 200, 200, 200), WindowState.Normal, WindowReadiness.Ready)
            : null;

        public DesktopRect? ReadVisibleBounds(nint handle)
        {
            OnMeasure?.Invoke(handle);
            return Bounds[handle];
        }

        public nint ReadForeground() => Foreground;
        public ImmutableArray<nint> ReadZOrder() => ZOrder;

        public bool Restore(FixtureWindowRegistration window)
        {
            Effects.Add(new(window, "restore"));
            return true;
        }

        public bool Move(FixtureWindowRegistration window, DesktopRect outerBounds)
        {
            Effects.Add(new(window, "move", outerBounds));
            return true;
        }

        public bool Activate(FixtureWindowRegistration window, bool preserveTopmost)
        {
            Effects.Add(new(window, "activate", PreserveTopmost: preserveTopmost));
            return true;
        }

        public void Emit(FixtureDesktopEvent change) => Changed?.Invoke(change);

        public IDisposable Subscribe(Action<FixtureDesktopEvent> onEvent)
        {
            Changed += onEvent;
            Subscriptions++;
            return new Subscription(() =>
            {
                Changed -= onEvent;
                Subscriptions--;
            });
        }

        public void Dispose() => Disposed = true;

        private sealed class Subscription(Action remove) : IDisposable
        {
            public void Dispose() => remove();
        }
    }
}

using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Windows.WindowControl;
using Xunit;

namespace EveWindowArranger.Windows.Tests.WindowControl;

public sealed class FixtureWindowBackendTests
{
    private static readonly Guid Run = Guid.Parse("494bf88c-9ffc-41e1-850d-2819f6729a6a");
    private static readonly DisplayId Display = new("fixture-display");
    private static readonly FixtureWindowKey First = new(Run, 102, DateTimeOffset.UnixEpoch, new("fixture-1"));
    private static readonly FixtureWindowKey Second = new(Run, 103, DateTimeOffset.UnixEpoch.AddSeconds(1), new("fixture-2"));
    private static readonly WindowOperationContext Context = new(Capture(1), Display);
    private static readonly WindowConstraints Minimum = new(ConstraintState.Known,
        new(160, 90, Context.Space), Display, Context.Space, 1, ConstraintEvidenceSource.Simulated, "Fixture only.");
    private static readonly ResolvedTarget Target = new("fixture-position", Display, Rect(-1500, 0, 800, 880), Minimum, true, new("fixture", 0));
    private static readonly CancellationToken Token = CancellationToken.None;

    [Theory]
    [InlineData("hidden")]
    [InlineData("owned")]
    [InlineData("tool")]
    [InlineData("fixed")]
    [InlineData("executable")]
    [InlineData("class")]
    [InlineData("path")]
    public async Task DiscoveryAndEffectsBothRejectIneligibleWindows(string failure)
    {
        var api = new FixtureApi(First);
        using var backend = Open(api, First);
        var window = api.Windows[First];
        api.Windows[First] = failure switch
        {
            "hidden" => window with { Visible = false },
            "owned" => window with { Owned = true },
            "tool" => window with { ExtendedStyle = 0x80 },
            "fixed" => window with { Style = 0 },
            "executable" => window with { Executable = "launcher.exe" },
            "class" => window with { ClassName = "Launcher" },
            "path" => window with { ExecutablePath = @"C:\Other\fixture.exe" },
            _ => throw new ArgumentException("Invalid fixture case.", nameof(failure))
        };
        Assert.Empty((await backend.DiscoverAsync(Token)).Value);
        Assert.Equal(OperationStatus.Unavailable, (await backend.MoveAsync(First.Token, Context, Target, Token)).Status);
        Assert.Empty(api.Effects);
    }

    [Theory]
    [InlineData("process start")]
    [InlineData("process id")]
    [InlineData("window generation")]
    [InlineData("run")]
    public async Task ReplacementIdentityCannotInheritAnOldFixturePermission(string change)
    {
        var api = new FixtureApi(First, Second);
        using var backend = Open(api, First);
        Assert.Single((await backend.DiscoverAsync(Token)).Value);
        var replacement = change switch
        {
            "process start" => First with { ProcessStarted = First.ProcessStarted.AddTicks(1) },
            "process id" => First with { ProcessId = First.ProcessId + 1 },
            "window generation" => First with { Token = new("replacement") },
            "run" => First with { RunId = Guid.NewGuid() },
            _ => throw new ArgumentException("Invalid fixture case.", nameof(change))
        };
        api.Windows[First] = api.Windows[First] with { Key = replacement };
        Assert.Equal(OperationStatus.Unavailable, (await backend.ActivateAsync(First.Token, Context, Token)).Status);
        Assert.Equal(OperationStatus.Unavailable, (await backend.RestoreAsync(Second.Token, Context, Token)).Status);
        Assert.Empty(api.Effects);
    }

    [Fact]
    public async Task MovementConvertsAsymmetricInsetsAndReportsMeasuredVisibleBounds()
    {
        var api = new FixtureApi(First);
        using var backend = Open(api, First);
        var result = await backend.MoveAsync(First.Token, Context, Target, Token);
        Assert.Equal(OperationStatus.Succeeded, result.Status);
        Assert.Equal(EvidenceKind.Simulated, result.Evidence);
        Assert.Equal(Rect(-1508, -3, 816, 890), api.LastOuter);
        Assert.Equal(Rect(-1192, 43, 284, 190), result.Value?.Window.VisibleBounds);
        Assert.Equal("position", Assert.Single(api.Effects));
    }

    [Fact]
    public async Task R2_08_FixtureRejectsOtherPoliciesAndUnavailableSurfaces()
    {
        var api = new FixtureApi(First);
        using var backend = Open(api, First);
        Assert.IsAssignableFrom<IBatchWindowBackend>(backend);
        var target = new ResolvedTarget(Target.PositionId, Display, Target.Bounds, Minimum, true, Target.Slot,
            SizingPolicy.Resizable);
        Assert.Equal(OperationStatus.Stale, (await backend.MoveAsync(First.Token, Context, target, Token)).Status);
        Assert.Equal(OperationStatus.Stale, (await backend.MoveAsync(First.Token, UnavailableContext(), Target, Token)).Status);
        Assert.Empty(api.Effects);
    }

    [Fact]
    public async Task R2_08_WindowsBackendRejectsInvalidContextsBeforeNativeAccess()
    {
        IWindowBackend backend = new WindowsWindowBackend();
        var batch = Assert.IsAssignableFrom<IBatchWindowBackend>(backend);
        var resizable = new ResolvedTarget(Target.PositionId, Display, Target.Bounds, Minimum, true, Target.Slot,
            SizingPolicy.Resizable);
        var points = new DesktopRect(0, 0, 800, 600, CoordinateSpace.MacDesktopPoints);
        var mac = new DisplaySnapshot(1, [new(Display, new(), points, points, new(1600, 1200), 2, true)]);
        foreach (var context in new WindowOperationContext[] { new(new(1, []), Display), UnavailableContext(), new(mac, Display) })
        {
            Assert.Equal(OperationStatus.Stale, (await backend.ObserveAsync(First.Token, context, Token)).Status);
            Assert.Equal(OperationStatus.Stale, (await backend.MoveAsync(First.Token, context, resizable, Token)).Status);
        }
        foreach (var capture in new[] { new DisplaySnapshot(1, []), UnavailableContext().Snapshot, mac })
        {
            Assert.Equal(OperationStatus.Stale,
                (await batch.ResizeWithoutActivationOrReorderAsync(capture, First.Token, resizable, Token)).Status);
            Assert.Equal(OperationStatus.Stale,
                (await batch.CorrectPositionAsync(capture, First.Token, resizable, Target.Bounds, Token)).Status);
            Assert.Equal(OperationStatus.Stale,
                (await batch.RestackWithinBandsAsync(capture, [new(First.Token, WindowBand.Normal)], Token)).Status);
            Assert.Equal(OperationStatus.Stale,
                (await batch.ObserveStackAsync(capture, [First.Token], Token)).Status);
        }
    }

    private static WindowOperationContext UnavailableContext()
    {
        var bounds = Context.Snapshot.RequireDisplay(Display).Bounds;
        return new(new(1, [new(Display, new(), bounds, bounds, new(1600, 940), 1, true,
            unavailableReason: SurfaceUnavailableReason.UncertainMapping)]), Display);
    }

    [Fact]
    public async Task ContextAndWorkAreaAreCheckedBeforeEffects()
    {
        var api = new FixtureApi(First);
        using var backend = Open(api, First);
        var outside = new ResolvedTarget("outside", Display, Rect(-1500, 0, 800, 901), Minimum, true, Target.Slot);
        Assert.Equal(OperationStatus.Failed, (await backend.MoveAsync(First.Token, Context, outside, Token)).Status);
        var smaller = new ResolvedTarget("undersize", Display, Rect(-1500, 0, 159, 90), Minimum, true, Target.Slot);
        Assert.Equal(OperationStatus.Failed, (await backend.MoveAsync(First.Token, Context, smaller, Token)).Status);
        var later = new WindowOperationContext(Capture(2), Display);
        Assert.Equal(OperationStatus.Stale, (await backend.MoveAsync(First.Token, later, Target, Token)).Status);
        var missing = new WindowOperationContext(new(2, []), Display);
        Assert.Equal(OperationStatus.Stale, (await backend.ActivateAsync(First.Token, missing, Token)).Status);
        Assert.Empty(api.Effects);
    }

    [Fact]
    public async Task RestoreIsExplicitAndUnknownMinimumIsReported()
    {
        var api = new FixtureApi(First);
        using var backend = Open(api, First);
        api.Windows[First] = api.Windows[First] with { State = WindowState.Minimized };
        var constraints = await backend.GetConstraintsAsync(First.Token, Context, Token);
        Assert.Equal(ConstraintState.Unknown, constraints.Value?.State);
        Assert.Null(constraints.Value?.Minimum);
        Assert.Equal(OperationStatus.Failed, (await backend.MoveAsync(First.Token, Context, Target, Token)).Status);
        Assert.Empty(api.Effects);
        var restore = await backend.RestoreAsync(First.Token, Context, Token);
        Assert.Equal(WindowState.Normal, restore.Value?.Window.State);
        Assert.Equal("restore", Assert.Single(api.Effects));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ActivationVerifiesForegroundStackAndPreservesTopmostBand(bool topmost)
    {
        var api = new FixtureApi(First, Second);
        using var backend = Open(api, First, Second);
        api.Windows[First] = api.Windows[First] with { Topmost = topmost };
        api.Windows[Second] = api.Windows[Second] with { Topmost = topmost };
        api.Stack = [First, Second];
        Assert.Equal(OperationStatus.Failed, (await backend.ActivateAsync(Second.Token, Context, Token)).Status);
        api.Windows[Second] = api.Windows[Second] with { State = WindowState.Foreground };
        Assert.Equal(OperationStatus.Failed, (await backend.ActivateAsync(Second.Token, Context, Token)).Status);
        api.Stack = [Second, First];
        Assert.Equal(OperationStatus.Succeeded, (await backend.ActivateAsync(Second.Token, Context, Token)).Status);
        Assert.Equal(topmost, api.TopmostRequest);
        api.FlipTopmostOnActivation = true;
        Assert.Equal(OperationStatus.Failed, (await backend.ActivateAsync(Second.Token, Context, Token)).Status);
    }

    [Fact]
    public async Task LaterNormalWindowCanBecomeForegroundWithAnEarlierTopmostWindowAboveIt()
    {
        var api = new FixtureApi(First, Second);
        using var backend = Open(api, First, Second);
        api.Windows[First] = api.Windows[First] with { Topmost = true };
        api.Windows[Second] = api.Windows[Second] with { State = WindowState.Foreground };
        api.Stack = [First, Second];
        Assert.Equal(OperationStatus.Succeeded, (await backend.ActivateAsync(Second.Token, Context, Token)).Status);
        Assert.False(api.TopmostRequest);
    }

    [Fact]
    public async Task CancellationAndDestroyedIdentityStopFixtureEffects()
    {
        var api = new FixtureApi(First, Second);
        using var backend = Open(api, First);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => backend.MoveAsync(First.Token, Context, Target, cancellation.Token));
        var changes = new List<WindowEvent>();
        using (backend.Subscribe(changes.Add))
        {
            api.Notify(Second, WindowEventKind.ManuallyAdjusted);
            api.Notify(First, WindowEventKind.ManuallyAdjusted);
            api.Notify(First, WindowEventKind.Closed);
            Assert.Equal(new[] { WindowEventKind.ManuallyAdjusted, WindowEventKind.Closed }, changes.Select(change => change.Kind));
        }
        Assert.Empty((await backend.DiscoverAsync(Token)).Value);
        Assert.Equal(OperationStatus.Unavailable, (await backend.MoveAsync(First.Token, Context, Target, Token)).Status);
        Assert.Empty(api.Effects);
    }

    [Fact]
    public async Task BatchPlacementConvertsTheVisibleFloorAndCorrectsOnlyAnUnchangedFrame()
    {
        var api = new FixtureApi(First);
        using var backend = Open(api, First);
        var target = new ResolvedTarget("floor", Display, Rect(-1600, 0, 640, 480), Minimum, true,
            Target.Slot, SizingPolicy.Resizable);
        var resize = await backend.ResizeWithoutActivationOrReorderAsync(Context.Snapshot, First.Token, target, Token);
        Assert.Equal(OperationStatus.Succeeded, resize.Status);
        Assert.Equal(Rect(-1608, -3, 656, 490), api.LastOuter);
        var source = Rect(-1200, 40, 640, 480);
        api.Windows[First] = api.Windows[First] with { VisibleBounds = source, OuterBounds = Rect(-1208, 37, 656, 490) };
        Assert.Equal(OperationStatus.Released, (await backend.CorrectPositionAsync(Context.Snapshot,
            First.Token, target, target.Bounds, Token)).Status);
        Assert.Equal(OperationStatus.Succeeded, (await backend.CorrectPositionAsync(Context.Snapshot,
            First.Token, target, source, Token)).Status);
        api.Notify(First, WindowEventKind.ManuallyAdjusted);
        Assert.Equal(OperationStatus.Released, (await backend.CorrectPositionAsync(Context.Snapshot,
            First.Token, target, source, Token)).Status);
        Assert.Equal(new[] { "position", "correct" }, api.Effects);
    }

    [Fact]
    public async Task RestackObservesNativeOrderAndRetainsTheTopmostBand()
    {
        var api = new FixtureApi(First, Second);
        using var backend = Open(api, First, Second);
        api.Windows[First] = api.Windows[First] with { Topmost = true };
        ImmutableArray<StackEntry> order = [new(Second.Token, WindowBand.Normal), new(First.Token, WindowBand.Topmost)];
        var result = await backend.RestackWithinBandsAsync(Context.Snapshot, order, Token);
        Assert.Equal(OperationStatus.Succeeded, result.Status);
        Assert.Equal(order.ToArray(), result.Value!.BottomToTop.ToArray());
        Assert.Null(result.Value.Foreground);
        Assert.Empty(api.Effects);
        api.Windows[First] = api.Windows[First] with { Topmost = false };
        order = [new(First.Token, WindowBand.Normal), new(Second.Token, WindowBand.Normal)];
        api.Notify(Second, WindowEventKind.ManuallyAdjusted);
        Assert.Equal(OperationStatus.Failed, (await backend.RestackWithinBandsAsync(Context.Snapshot, order, Token)).Status);
        Assert.Empty(api.Effects);
    }

    [Fact]
    public async Task ReversedFiveAndSixMovesOnlyFiveBehindSix()
    {
        ImmutableArray<StackEntry> order = [.. Enumerable.Range(1, 7)
            .Select(i => new StackEntry(new(i.ToString()), WindowBand.Normal))];
        var actual = order.ToList();
        (actual[4], actual[5]) = (actual[5], actual[4]);
        StackEntry? pending = null, reference = null;
        var posted = new List<string>();
        var reads = 0;
        var result = await WindowStack.ApplyAsync(order, Observe, (entry, higher) =>
        {
            Assert.Null(pending);
            pending = entry;
            reference = higher;
            posted.Add($"{entry.Identity.Token} behind {higher.Identity.Token}");
            reads = 0;
            return true;
        }, Token);
        Assert.Equal(OperationStatus.Succeeded, result.Status);
        Assert.Equal(new[] { "5 behind 6" }, posted);
        Assert.Equal(order.ToArray(), actual);

        Task<OperationResult<StackObservation>> Observe()
        {
            if (pending is not null && ++reads == 2)
            {
                actual.Remove(pending);
                actual.Insert(actual.IndexOf(reference!), pending);
                pending = null;
            }
            return Task.FromResult(new OperationResult<StackObservation>(OperationStatus.Succeeded,
                EvidenceKind.Simulated, new([.. actual], null)));
        }
    }

    [Fact]
    public async Task ReordersEachBandWithoutUsingACrossBandReference()
    {
        ImmutableArray<StackEntry> desired = [.. Enumerable.Range(1, 6)
            .Select(i => new StackEntry(new(i.ToString()), i <= 3 ? WindowBand.Normal : WindowBand.Topmost))];
        var stack = desired.OrderBy(e => e.Band).ThenByDescending(e => e.Identity.Token).ToList();
        var result = await WindowStack.ApplyAsync(desired,
            () => Task.FromResult(new OperationResult<StackObservation>(OperationStatus.Succeeded,
                EvidenceKind.Simulated, new([.. stack], null))),
            (lower, higher) =>
            {
                Assert.Equal(higher.Band, lower.Band);
                stack.Remove(lower);
                stack.Insert(stack.IndexOf(higher), lower);
                return true;
            }, Token);
        Assert.Equal(OperationStatus.Succeeded, result.Status);
        Assert.Equal(desired.ToArray(), stack);
    }

    [Fact]
    public async Task CancellationDuringQueuedRestackStopsTheNextRequest()
    {
        using var stop = new CancellationTokenSource();
        ImmutableArray<StackEntry> order = [new(new("1"), WindowBand.Normal),
            new(new("2"), WindowBand.Normal), new(new("3"), WindowBand.Normal)];
        var posts = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => WindowStack.ApplyAsync(order,
            () => Task.FromResult(new OperationResult<StackObservation>(OperationStatus.Succeeded,
                EvidenceKind.Simulated, new([.. order.Reverse()], null))),
            (_, _) => { posts++; stop.Cancel(); return true; }, stop.Token));
        Assert.Equal(1, posts);
    }

    private static FixtureWindowBackend Open(FixtureApi api, params FixtureWindowKey[] keys) =>
        new(api, Run, keys, "fixture.exe", "Fixture", @"C:\Fixture\fixture.exe");

    private static DesktopRect Rect(int x, int y, int w, int h) => new(x, y, w, h, CoordinateSpace.WindowsPhysicalPixels);

    private static DisplaySnapshot Capture(long revision) => new(revision,
        [new(Display, new(), Rect(-1600, 0, 1600, 940), Rect(-1600, 0, 1600, 900), new(1600, 940), 1.5, true)]);

    private sealed class FixtureApi(params FixtureWindowKey[] keys) : IFixtureWindowApi
    {
        private event Action<FixtureWindowKey, WindowEventKind>? Changed;
        public Dictionary<FixtureWindowKey, FixtureWindowSnapshot> Windows { get; } = keys.ToDictionary(key => key,
            key => new FixtureWindowSnapshot(key, "FIXTURE.EXE", "Fixture", @"c:\fixture\fixture.exe", true, false,
                0x40000, 0, false, Rect(-1200, 40, 300, 200), Rect(-1192, 43, 284, 190), WindowState.Normal,
                WindowReadiness.Ready));
        public ImmutableArray<FixtureWindowKey> Stack { get; set; } = [.. keys];
        public List<string> Effects { get; } = [];
        public DesktopRect? LastOuter { get; private set; }
        public bool TopmostRequest { get; private set; }
        public bool FlipTopmostOnActivation { get; set; }

        public FixtureWindowSnapshot? Read(FixtureWindowKey key) => Windows.GetValueOrDefault(key);
        public ImmutableArray<FixtureWindowKey> ReadStack() => Stack;
        public void Notify(FixtureWindowKey key, WindowEventKind kind) => Changed?.Invoke(key, kind);

        public bool RestoreWithoutActivation(FixtureWindowKey key)
        {
            Effects.Add("restore");
            Windows[key] = Windows[key] with { State = WindowState.Normal };
            return true;
        }

        public bool PositionWithoutActivation(FixtureWindowKey key, DesktopRect outerBounds)
        {
            Effects.Add("position");
            LastOuter = outerBounds;
            return true;
        }

        public bool Correct(FixtureWindowKey key, DesktopRect outerBounds)
        {
            Effects.Add("correct");
            LastOuter = outerBounds;
            return true;
        }

        public bool PlaceBehind(FixtureWindowKey key, FixtureWindowKey higher, bool topmost, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Effects.Add(topmost ? "topmost" : "normal");
            Stack = Stack.Remove(key);
            Stack = Stack.Insert(Stack.IndexOf(higher) + 1, key);
            return true;
        }

        public bool ActivateAndRaise(FixtureWindowKey key, bool preserveTopmost)
        {
            Effects.Add("activate");
            TopmostRequest = preserveTopmost;
            if (FlipTopmostOnActivation)
                Windows[key] = Windows[key] with { Topmost = !Windows[key].Topmost };
            return true;
        }

        public IDisposable Subscribe(Action<FixtureWindowKey, WindowEventKind> onEvent)
        {
            Changed += onEvent;
            return new Listener(() => Changed -= onEvent);
        }

        private sealed class Listener(Action remove) : IDisposable
        {
            public void Dispose() => remove();
        }
    }
}

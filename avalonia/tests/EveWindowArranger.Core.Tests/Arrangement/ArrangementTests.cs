using System.Collections.Immutable;
using EveWindowArranger.Core.Arrangement;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;
using EveWindowArranger.TestSupport;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Core.Tests.Arrangement;

public sealed class ArrangementTests
{
    [Fact]
    public async Task MoveOnlyPlacesNewClientWithoutMovingThePreviouslyPlacedClient()
    {
        var definition = new LayoutDefinition("move", ImmutableDictionary<string, double>.Empty,
            [new("first", "m1", new(0, 0, 1, 1)), new("second", "m2", new(0, 0, 1, 1))],
            OverflowPolicy.ReportCapacity, OverlapPolicy.Disallow);
        var request = new LayoutRequest(definition, S01,
            [new("m1", MonitorMatchStatus.Resolved, [Left]), new("m2", MonitorMatchStatus.Resolved, [Right])], []);
        var windows = new TestWindows(new ManualPlacementTime());
        windows.Add(1);
        var capture = new DisplaySnapshot(S01.Revision, S01.Displays);
        var displays = new ScriptedDisplays(capture, []) { ReadLimit = 1 };
        using var engine = new ArrangementEngine(displays, windows, new MoveOnlyLayoutResolver(), moveOnly: true);
        Assert.Equal(BatchStatus.Completed, (await engine.StartAsync(new(ArrangeMode.All, request.ExplicitIntent()), CancellationToken.None)).Status);
        Assert.Equal(1, displays.Reads);
        displays.ReadLimit = 2;
        windows.SetBounds(1, new(70, 80, 1100, 760, Pixels));
        windows.Add(2);
        var next = await engine.StartAsync(new(ArrangeMode.New, request.ExplicitIntent()), CancellationToken.None);
        Assert.Equal(new DesktopRect(1920, 0, 1100, 760, Pixels), Assert.Single(next.Windows).Observed);
        Assert.Equal(new[] { "1:move", "2:move" }, windows.Effects.Select(effect => effect.Label));
        Assert.Equal(2, displays.Reads);
        displays.ReadLimit = 3;
        var all = await engine.StartAsync(new(ArrangeMode.All, request.ExplicitIntent()), CancellationToken.None);
        Assert.Equal(3, displays.Reads);
        Assert.NotEmpty(windows.Captures);
        Assert.All(windows.Captures, observed => Assert.Same(capture, observed));
        Assert.Equal(2, all.Counts.Completed);
        Assert.Equal(new[] { "1:move", "2:move", "1:move", "2:move" }, windows.Effects.Select(effect => effect.Label));
    }

    [Fact]
    public async Task MoveOnlyCancellationReleasesPendingJobsWithoutRetryingOnNew()
    {
        using var cancellation = new CancellationTokenSource();
        var windows = new TestWindows(new ManualPlacementTime());
        windows.Add(1);
        windows.Add(2);
        var displays = new ScriptedDisplays(S01, []);
        using var engine = new ArrangementEngine(displays, windows, new MoveOnlyLayoutResolver(), moveOnly: true);
        var definition = new LayoutDefinition("move", ImmutableDictionary<string, double>.Empty,
            [new("first", "m1", new(0, 0, 1, 1)), new("second", "m2", new(0, 0, 1, 1))],
            OverflowPolicy.ReportCapacity, OverlapPolicy.Disallow);
        var intent = new ExplicitLayoutIntent(definition, S01.Revision,
            [new("m1", MonitorMatchStatus.Resolved, [Left]), new("m2", MonitorMatchStatus.Resolved, [Right])], []);
        using var subscription = engine.Subscribe(progress =>
        {
            if (progress.Counts.Pending == 2)
                cancellation.Cancel();
        }, _ => { });
        var result = await engine.StartAsync(new(ArrangeMode.All, intent), cancellation.Token);
        Assert.Equal(BatchStatus.Cancelled, result.Status);
        Assert.Equal(0, result.Counts.Pending);
        Assert.Equal(2, result.Counts.Cancelled);
        Assert.Equal(2, engine.ReadState().Assignments.Length);
        Assert.All(engine.ReadState().Assignments, assignment => Assert.True(assignment.Released));
        Assert.Empty((await engine.StartAsync(new(ArrangeMode.New, intent), CancellationToken.None)).Windows);
        Assert.Empty(windows.Effects);
        Assert.Equal(2, (await engine.StartAsync(new(ArrangeMode.All, intent), CancellationToken.None)).Counts.Completed);
    }

    [Fact]
    public async Task MoveOnlyPreservesSizeAndNeverRestoresOrActivates()
    {
        var definition = new LayoutDefinition("move", ImmutableDictionary<string, double>.Empty,
            [new("whole", "m1", new(0, 0, 1, 1))], OverflowPolicy.ReportCapacity, OverlapPolicy.Disallow);
        var request = new LayoutRequest(definition, S01, [new("m1", MonitorMatchStatus.Resolved, [Left])], []);
        var displays = new ScriptedDisplays(S01, []);
        var windows = new TestWindows(new ManualPlacementTime());
        windows.Add(1);
        using var engine = new ArrangementEngine(displays, windows, new MoveOnlyLayoutResolver(), moveOnly: true);
        var result = await engine.StartAsync(new(ArrangeMode.All, request.ExplicitIntent()), CancellationToken.None);
        Assert.Equal(BatchStatus.Completed, result.Status);
        Assert.Equal(new DesktopRect(0, 0, 1100, 760, Pixels), Assert.Single(result.Windows).Observed);
        Assert.Equal(new[] { "1:move" }, windows.Effects.Select(effect => effect.Label));
        windows.SetBounds(1, new(70, 80, 1100, 760, Pixels));
        Assert.Empty((await engine.StartAsync(new(ArrangeMode.New, request.ExplicitIntent()), CancellationToken.None)).Windows);
        var reset = await engine.StartAsync(new(ArrangeMode.All, request.ExplicitIntent()), CancellationToken.None);
        Assert.Equal(new DesktopRect(0, 0, 1100, 760, Pixels), Assert.Single(reset.Windows).Observed);
        windows.SetState(1, WindowState.Minimized);
        var skipped = await engine.StartAsync(new(ArrangeMode.All, request.ExplicitIntent()), CancellationToken.None);
        Assert.Equal(OperationStatus.Unavailable, Assert.Single(skipped.Windows).Status);
        Assert.Equal(2, windows.Effects.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MoveOnlyReportsChangedSourceOrRejectedMove(bool changeSource)
    {
        var definition = new LayoutDefinition("move", ImmutableDictionary<string, double>.Empty,
            [new("whole", "m1", new(0, 0, 1, 1))], OverflowPolicy.ReportCapacity, OverlapPolicy.Disallow);
        var request = new LayoutRequest(definition, S01, [new("m1", MonitorMatchStatus.Resolved, [Left])], []);
        var windows = new TestWindows(new ManualPlacementTime()) { ChangeBeforeMove = changeSource, RejectMove = !changeSource };
        windows.Add(1);
        using var engine = new ArrangementEngine(new ScriptedDisplays(S01, []), windows, new MoveOnlyLayoutResolver(), moveOnly: true);
        var result = await engine.StartAsync(new(ArrangeMode.All, request.ExplicitIntent()), CancellationToken.None);
        var window = Assert.Single(result.Windows);
        Assert.Equal(changeSource ? OperationStatus.Released : OperationStatus.Failed, window.Status);
        Assert.NotNull(window.Reason);
        Assert.Empty(windows.Effects);
    }

    private static readonly ResolvedTarget[] Targets =
    [
        new("m1-left", Left, new(0, 0, 1040, 1040, Pixels), InstallationMinimum, true, new("m1", 0)),
        new("m1-right", Left, new(880, 0, 1040, 1040, Pixels), InstallationMinimum, true, new("m1", 1)),
        new("m2-left", Right, new(1920, 0, 1040, 1040, Pixels), Minimum(Right), true, new("m2", 0)),
        new("m2-right", Right, new(2800, 0, 1040, 1040, Pixels), Minimum(Right), true, new("m2", 1))
    ];

    [Fact]
    public async Task R2_09_ReconnectPreservesExistingReservationsUntilAll()
    {
        var clock = new ManualPlacementTime();
        var windows = new TestWindows(clock);
        var displays = new ScriptedDisplays(S01, []);
        using var engine = new ArrangementEngine(displays, windows, new AdaptiveLayoutResolver(), clock);
        Task<BatchOutcome> Run(ArrangeMode mode)
        {
            var snapshot = displays.Current;
            var definition = snapshot.Displays.Length == 2 ? Compatibility : new LayoutDefinition("single",
                Compatibility.Parameters, [.. Compatibility.Positions.Take(2)], OverflowPolicy.RepeatAndStack, OverlapPolicy.Allow);
            var intent = new ExplicitLayoutIntent(definition, snapshot.Revision,
                [.. snapshot.Displays.Select(display => new MonitorMatchResult(display.Id == Left ? "m1" : "m2",
                    MonitorMatchStatus.Resolved, [display.Id]))],
                [.. snapshot.Displays.Select(display => new WindowConstraints(ConstraintState.Known, new(1040, 739, Pixels),
                    display.Id, Pixels, snapshot.Revision, ConstraintEvidenceSource.Simulated, "Fixture minimum."))]);
            return clock.Complete(engine.StartAsync(new(mode, intent), TestContext.Current.CancellationToken));
        }

        foreach (var client in Enumerable.Range(1, 4))
            windows.Add(client);
        Assert.Equal(4, (await Run(ArrangeMode.All)).Counts.Completed);
        var initial = engine.ReadState().Assignments;
        displays.Publish(new(2, [S01.Displays[0]]));
        windows.Add(5);
        var added = Assert.Single((await Run(ArrangeMode.New)).Windows);
        Assert.Equal("5", added.Identity.Token);
        Assert.Equal(Targets[0].Bounds, added.Observed);
        Assert.Equal(initial.AsEnumerable(), engine.ReadState().Assignments.Take(4));
        displays.Publish(new(3, S01.Displays));
        Assert.Empty((await Run(ArrangeMode.New)).Windows);
        Assert.Equal(5, (await Run(ArrangeMode.All)).Counts.Completed);
        Assert.All(engine.ReadState().Assignments, item => Assert.Equal(3, item.SnapshotRevision));
    }

    [Fact]
    public async Task ExplicitRequestsArrangeOldestFirstAndResetOnlyForAll()
    {
        using var fixture = new Fixture([5, 2, 4, 1, 3]);
        Assert.Empty(fixture.Engine.ReadState().Assignments);
        Assert.Empty(fixture.Windows.Effects);
        Assert.Equal(0, fixture.Displays.Reads);

        var initial = await fixture.Run(ArrangeMode.New);
        Assert.Equal(BatchStatus.Completed, initial.Status);
        Assert.Equal(EvidenceKind.Simulated, initial.Evidence);
        Assert.Equal(5, initial.Counts.Completed);
        var assignments = fixture.Engine.ReadState().Assignments;
        Assert.Equal(new long[] { 0, 1, 2, 3, 4 }, assignments.Select(item => item.Sequence));
        Assert.Equal(Targets[0].Slot, assignments[4].Slot);
        Assert.Equal(new[] { "1:move", "1:activate", "2:move", "2:activate", "3:move", "3:activate",
            "4:move", "4:activate", "5:move", "5:activate" }, fixture.Windows.Effects.Select(effect => effect.Label));
        Assert.Equal(new[] { Targets[0].Bounds, Targets[1].Bounds, Targets[2].Bounds, Targets[3].Bounds, Targets[0].Bounds },
            initial.Windows.Select(result => result.Observed!.Value));
        Assert.Equal("5", fixture.Windows.Foreground!.Token);
        Assert.All(fixture.Windows.Effects.Chunk(2), pair =>
            Assert.True(pair[1].Time - pair[0].Time >= TimeSpan.FromMilliseconds(100)));

        fixture.Windows.Notify(2, WindowEventKind.Closed);
        fixture.Windows.Add(6);
        var next = await fixture.Run(ArrangeMode.New);
        Assert.Equal(Targets[1].Bounds, Assert.Single(next.Windows).Intended);
        Assert.Equal(new long[] { 0, 2, 3, 4, 5 }, fixture.Engine.ReadState().Assignments.Select(item => item.Sequence));
        Assert.DoesNotContain(fixture.Engine.ReadState().Assignments, entry => entry.Window.Token == "2");

        var reset = await fixture.Run(ArrangeMode.All);
        Assert.Equal(Targets[1].Bounds, reset.Windows.Single(result => result.Identity.Token == "3").Intended);
    }

    [Fact]
    public async Task FailureRetainsReservationAndStopsAtFourAttemptsWithinActiveDeadline()
    {
        using var fixture = new Fixture([2, 1]);
        fixture.Windows.IgnoreMovesFor = new("1");
        var outcome = await fixture.Run(ArrangeMode.New);

        Assert.Equal(BatchStatus.Failed, outcome.Status);
        Assert.Equal(new BatchCounts(0, 1, 1, 0, 0), outcome.Counts);
        Assert.Equal(4, outcome.Windows[0].Attempts);
        Assert.Equal(new[] { "1:move", "1:move", "1:move", "1:move", "2:move", "2:activate" },
            fixture.Windows.Effects.Select(effect => effect.Label));
        Assert.True(fixture.Windows.Effects[4].Time >= TimeSpan.FromSeconds(6));

        fixture.Windows.IgnoreMovesFor = null;
        fixture.Windows.Add(3);
        var retry = await fixture.Run(ArrangeMode.New);
        Assert.Equal(new[] { "1", "3" }, retry.Windows.Select(window => window.Identity.Token));
        Assert.Equal(Targets[0].Bounds, retry.Windows[0].Intended);
        Assert.Equal(Targets[2].Bounds, retry.Windows[1].Intended);
    }

    [Theory]
    [InlineData(ArrangeMode.New, ArrangeMode.All)]
    [InlineData(ArrangeMode.All, ArrangeMode.New)]
    public async Task ActiveBatchRejectsAnotherStartAndCancellationReleasesPendingReservations(ArrangeMode first, ArrangeMode rejected)
    {
        using var fixture = new Fixture([1, 2]);
        var running = fixture.Start(first);
        var progress = Assert.IsType<BatchProgress>(fixture.Engine.ReadState().ActiveBatch);
        Assert.Equal(2, progress.Counts.Pending);
        var busy = await fixture.Start(rejected);
        Assert.Equal(BatchStatus.Busy, busy.Status);
        Assert.Equal(1, fixture.Displays.Reads);
        Assert.Equal(progress.BatchId, busy.BatchId);
        Assert.Equal(OperationStatus.Unavailable,
            (await fixture.Engine.CancelAsync(Guid.Empty, CancellationToken.None)).Status);
        Assert.Equal(OperationStatus.Succeeded,
            (await fixture.Engine.CancelAsync(progress.BatchId, CancellationToken.None)).Status);
        // CancelAsync can return before cancellation callbacks run; do not advance
        // placement timers or job 1 may finish placing before it is cancelled.
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!running.IsCompleted)
        {
            if (limit.IsCancellationRequested)
                Assert.Fail("The cancelled batch did not complete through queued cancellation within 5 seconds.");
            await Task.Delay(1, TestContext.Current.CancellationToken);
        }
        var cancelled = await running;

        Assert.Equal(BatchStatus.Cancelled, cancelled.Status);
        Assert.Equal(2, cancelled.Counts.Cancelled);
        Assert.All(fixture.Engine.ReadState().Assignments, entry => Assert.True(entry.Released));
        Assert.DoesNotContain(fixture.Windows.Effects, effect => effect.Label.EndsWith("activate", StringComparison.Ordinal));
        Assert.Empty((await fixture.Run(ArrangeMode.New)).Windows);
        Assert.Equal(2, (await fixture.Run(ArrangeMode.All)).Counts.Completed);
    }

    [Theory]
    [InlineData(WindowEventKind.ManuallyAdjusted, OperationStatus.Released)]
    [InlineData(WindowEventKind.Closed, OperationStatus.Unavailable)]
    public async Task WindowEventsStopPendingEffects(WindowEventKind change, OperationStatus status)
    {
        using var fixture = new Fixture([1, 2, 3]);
        var running = fixture.Start(ArrangeMode.New);
        fixture.Windows.Notify(1, change);
        fixture.Windows.Notify(2, change);
        var result = await fixture.Clock.Complete(running);

        Assert.Equal(status, result.Windows[0].Status);
        Assert.Equal(status, result.Windows[1].Status);
        Assert.Equal(new[] { "1:move", "3:move", "3:activate" }, fixture.Windows.Effects.Select(effect => effect.Label));
        Assert.Empty((await fixture.Run(ArrangeMode.New)).Windows);
    }

    [Fact]
    public async Task R2_05_TopologyChangeOnlyAffectsTheNextCommand()
    {
        using var fixture = new Fixture([1, 2], resolver: new AdaptiveLayoutResolver());
        fixture.Displays.ReadLimit = 1;
        var running = fixture.Start(ArrangeMode.New);
        fixture.Displays.Publish(S06);
        var completed = await fixture.Clock.Complete(running);
        Assert.Equal(2, completed.Counts.Completed);
        Assert.Equal(1, fixture.Displays.Reads);
        Assert.All(fixture.Windows.Captures, observed => Assert.Same(S01, observed));
        Assert.Equal(4, fixture.Windows.Effects.Count);
        fixture.Displays.ReadLimit = 2;
        var stale = await fixture.Run(ArrangeMode.All);
        Assert.Equal(BatchStatus.Failed, stale.Status);
        Assert.Empty(stale.Windows);
        Assert.Equal(2, fixture.Displays.Reads);
        Assert.Equal(4, fixture.Windows.Effects.Count);
        Assert.Equal(2, fixture.Engine.ReadState().Assignments.Length);

        fixture.Displays.ReadLimit = 3;
        var staleNew = await fixture.Run(ArrangeMode.New);
        Assert.Equal(BatchStatus.Failed, staleNew.Status);
        Assert.Empty(staleNew.Windows);
        Assert.Equal(3, fixture.Displays.Reads);
        Assert.Equal(4, fixture.Windows.Effects.Count);
        Assert.Equal(2, fixture.Engine.ReadState().Assignments.Length);

        fixture.Displays.ReadLimit = 4;
        var single = new LayoutDefinition("single", Compatibility.Parameters, [.. Compatibility.Positions.Take(2)],
            OverflowPolicy.RepeatAndStack, OverlapPolicy.Allow);
        var current = new ExplicitLayoutIntent(single, S06.Revision, [new("m1", MonitorMatchStatus.Resolved, [Left])],
            [new(ConstraintState.Known, new(1040, 739, Pixels), Left, Pixels, S06.Revision,
                ConstraintEvidenceSource.Simulated, "Updated fixture minimum.")]);
        fixture.Windows.Captures.Clear();
        var next = await fixture.Clock.Complete(fixture.Engine.StartAsync(new(ArrangeMode.All, current), CancellationToken.None));
        Assert.Equal(2, next.Counts.Completed);
        Assert.Equal(4, fixture.Displays.Reads);
        Assert.NotEmpty(fixture.Windows.Captures);
        Assert.All(fixture.Windows.Captures, observed => Assert.Same(S06, observed));
    }

    [Fact]
    public async Task NullRequestIsRejectedBeforeAcquisition()
    {
        using var fixture = new Fixture([1]);
        await Assert.ThrowsAsync<ArgumentNullException>(() => fixture.Engine.StartAsync(null!, CancellationToken.None));
        Assert.Equal(0, fixture.Displays.Reads);
        Assert.Null(fixture.Engine.ReadState().ActiveBatch);
    }

    [Theory]
    [InlineData(ArrangeMode.All)]
    [InlineData(ArrangeMode.New)]
    public async Task R2_05_FailedCaptureDoesNotDispatchOrReserve(ArrangeMode mode)
    {
        using var fixture = new Fixture([1]);
        Assert.Equal(1, (await fixture.Run(ArrangeMode.All)).Counts.Completed);
        var preserved = fixture.Engine.ReadState().Assignments;
        Assert.Single(preserved);
        var effects = fixture.Windows.Effects.Count;
        fixture.Displays.ReadLimit = 1;
        var failed = await fixture.Run(mode);
        Assert.True(failed.DisplayReadFailed);
        Assert.Equal(BatchStatus.Failed, failed.Status);
        Assert.Empty(failed.Windows);
        Assert.Equal(2, fixture.Displays.Reads);
        Assert.Equal(preserved.AsEnumerable(), fixture.Engine.ReadState().Assignments.AsEnumerable());
        Assert.Equal(effects, fixture.Windows.Effects.Count);
    }

    [Fact]
    public async Task ExplicitRestoreAndIndependentForegroundObservationAreRequired()
    {
        using var fixture = new Fixture([1]);
        fixture.Windows.SetState(1, WindowState.Maximized);
        fixture.Windows.IgnoreActivation = true;
        var result = await fixture.Run(ArrangeMode.New);
        Assert.Equal(BatchStatus.Failed, result.Status);
        Assert.Equal("1:restore", fixture.Windows.Effects[0].Label);
        Assert.Equal("1:move", fixture.Windows.Effects[1].Label);
        Assert.Contains("Foreground", Assert.Single(result.Windows).Reason);
    }

    [Fact]
    public async Task MinimizeAfterMovementReleasesWithoutFurtherEffects()
    {
        using var fixture = new Fixture([1]);
        var running = fixture.Start(ArrangeMode.New);
        fixture.Windows.SetState(1, WindowState.Minimized);
        var result = await fixture.Clock.Complete(running);
        Assert.Equal(BatchStatus.Released, result.Status);
        Assert.Equal("1:move", Assert.Single(fixture.Windows.Effects).Label);
    }

    [Theory]
    [InlineData(2, BatchStatus.Completed)]
    [InlineData(3, BatchStatus.Failed)]
    public async Task GeometryToleranceIsAppliedToAllVisibleEdges(int rightEdgeOffset, BatchStatus expected)
    {
        using var fixture = new Fixture([1]);
        fixture.Windows.RightEdgeOffset = rightEdgeOffset;
        var result = await fixture.Run(ArrangeMode.New);
        Assert.Equal(expected, result.Status);
        var window = Assert.Single(result.Windows);
        Assert.Equal(Targets[0].Bounds.Width + rightEdgeOffset, window.Observed?.Width);
        Assert.Equal(expected == BatchStatus.Completed ? 1 : 4, window.Attempts);
    }

    [Fact]
    public async Task OrderedCapacityWorksWithAnArbitraryNumberOfTargets()
    {
        var definition = new LayoutDefinition(Compatibility.PresetId, Compatibility.Parameters,
            Compatibility.Positions.Take(3).ToImmutableArray(), OverflowPolicy.ReportCapacity, OverlapPolicy.Allow);
        using var fixture = new Fixture([1, 2, 3, 4], definition, Targets.Take(3).ToImmutableArray());
        var result = await fixture.Run(ArrangeMode.New);
        Assert.Equal(3, result.Counts.Completed);
        Assert.Equal(1, result.Counts.Failed);
        Assert.Null(result.Windows[3].Intended);
        fixture.Windows.Notify(2, WindowEventKind.Closed);
        Assert.Equal(1, (await fixture.Run(ArrangeMode.New)).Counts.Failed);
    }

    private static WindowConstraints Minimum(DisplayId display) =>
        new(ConstraintState.Known, new(1040, 739, Pixels), display, Pixels, S01.Revision,
            ConstraintEvidenceSource.Simulated, "Explicit fixture minimum.");

    private sealed class Fixture : IDisposable
    {
        private readonly LayoutRequest _layout;
        public ManualPlacementTime Clock { get; } = new();
        public ScriptedDisplays Displays { get; } = new(S01, []);
        public TestWindows Windows { get; }
        public ArrangementEngine Engine { get; }

        public Fixture(int[] clients, LayoutDefinition? definition = null, ImmutableArray<ResolvedTarget>? targets = null,
            ILayoutResolver? resolver = null)
        {
            _layout = new(definition ?? Compatibility, S01,
                [new("m1", MonitorMatchStatus.Resolved, [Left]), new("m2", MonitorMatchStatus.Resolved, [Right])],
                [InstallationMinimum, Minimum(Right)]);
            Windows = new TestWindows(Clock);
            foreach (var client in clients)
                Windows.Add(client);
            Engine = new(Displays, Windows, resolver ?? new ScriptedLayout(_ =>
                new(LayoutStatus.Ready, S01.Revision, targets ?? [.. Targets], [])), Clock);
        }

        public Task<BatchOutcome> Start(ArrangeMode mode) => Engine.StartAsync(new(mode, _layout.ExplicitIntent()), CancellationToken.None);
        public Task<BatchOutcome> Run(ArrangeMode mode) => Clock.Complete(Start(mode));
        public void Dispose() => Engine.Dispose();
    }

    private sealed class TestWindows(ManualPlacementTime clock) : IMoveOnlyWindowBackend
    {
        private readonly Dictionary<WindowIdentity, WindowDescriptor> _windows = [];
        private event Action<WindowEvent>? Changed;
        public List<(string Label, TimeSpan Time)> Effects { get; } = [];
        public List<DisplaySnapshot> Captures { get; } = [];
        public WindowIdentity? Foreground { get; private set; }
        public WindowIdentity? IgnoreMovesFor { get; set; }
        public bool IgnoreActivation { get; set; }
        public int RightEdgeOffset { get; set; }
        public bool ChangeBeforeMove { get; set; }
        public bool RejectMove { get; set; }

        public Task<OperationResult<WindowObservation>> MoveUnchangedAsync(WindowIdentity identity, WindowOperationContext context, ResolvedTarget target,
            DesktopRect expectedSource, CancellationToken token)
        {
            Captures.Add(context.Snapshot);
            if (ChangeBeforeMove || _windows[identity].VisibleBounds != expectedSource)
                return Task.FromResult(new OperationResult<WindowObservation>(OperationStatus.Released, EvidenceKind.Simulated,
                    null, "The source frame changed."));
            if (RejectMove)
                return Task.FromResult(new OperationResult<WindowObservation>(OperationStatus.Failed, EvidenceKind.Simulated,
                    null, "The move was rejected."));
            return MoveAsync(identity, context, target, token);
        }

        public void Add(int serial)
        {
            var key = new WindowIdentity(serial.ToString());
            _windows.Add(key, S08Window with { Identity = key, ProcessStarted = DateTimeOffset.UnixEpoch.AddSeconds(serial) });
        }

        public void SetState(int serial, WindowState state)
        {
            var key = new WindowIdentity(serial.ToString());
            _windows[key] = _windows[key] with { State = state };
        }

        public void SetBounds(int serial, DesktopRect bounds)
        {
            var key = new WindowIdentity(serial.ToString());
            _windows[key] = _windows[key] with { VisibleBounds = bounds };
        }

        public void Notify(int serial, WindowEventKind kind)
        {
            var key = new WindowIdentity(serial.ToString());
            if (kind == WindowEventKind.Closed)
                _windows.Remove(key);
            Changed?.Invoke(new(key, kind));
        }

        public Task<OperationResult<ImmutableArray<WindowDescriptor>>> DiscoverAsync(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(new OperationResult<ImmutableArray<WindowDescriptor>>(
                OperationStatus.Succeeded, EvidenceKind.Simulated, [.. _windows.Values]));
        }

        public Task<OperationResult<WindowObservation>> ObserveAsync(WindowIdentity identity, WindowOperationContext context,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Captures.Add(context.Snapshot);
            var window = _windows[identity];
            if (identity == Foreground)
                window = window with { State = window.State | WindowState.Foreground };
            return Task.FromResult(new OperationResult<WindowObservation>(
                OperationStatus.Succeeded, EvidenceKind.Simulated, new(window, context.SnapshotRevision)));
        }

        public Task<OperationResult<WindowConstraints>> GetConstraintsAsync(WindowIdentity identity,
            WindowOperationContext context, CancellationToken token) => throw new NotSupportedException();

        public Task<OperationResult<WindowObservation>> RestoreAsync(WindowIdentity identity, WindowOperationContext context,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Log(identity, "restore");
            _windows[identity] = _windows[identity] with { State = WindowState.Normal };
            return ObserveAsync(identity, context, token);
        }

        public Task<OperationResult<WindowObservation>> MoveAsync(WindowIdentity identity, WindowOperationContext context, ResolvedTarget target,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Log(identity, "move");
            if (identity != IgnoreMovesFor)
            {
                var bounds = target.Bounds;
                _windows[identity] = _windows[identity] with
                {
                    VisibleBounds = new DesktopRect(bounds.X, bounds.Y, bounds.Width + RightEdgeOffset, bounds.Height, bounds.Space)
                };
            }
            return ObserveAsync(identity, context, token);
        }

        public Task<OperationResult<WindowObservation>> ActivateAsync(WindowIdentity identity, WindowOperationContext context,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Log(identity, "activate");
            if (!IgnoreActivation)
                Foreground = identity;
            return ObserveAsync(identity, context, token);
        }

        private void Log(WindowIdentity identity, string effect) =>
            Effects.Add(($"{identity.Token}:{effect}", TimeSpan.FromTicks(clock.GetTimestamp())));

        public IDisposable Subscribe(Action<WindowEvent> onEvent)
        {
            Changed += onEvent;
            return new Subscription(() => Changed -= onEvent);
        }

        private sealed class Subscription(Action remove) : IDisposable
        {
            public void Dispose() => remove();
        }
    }
}

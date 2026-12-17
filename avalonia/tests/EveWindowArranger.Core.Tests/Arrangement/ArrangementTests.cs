using System.Collections.Immutable;
using EveWindowArranger.Core.Arrangement;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.TestSupport;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Core.Tests.Arrangement;

public sealed class ArrangementTests
{
    private static readonly DesktopRect A0 = new(0, 0, 1040, 1040, Pixels);
    private static readonly DesktopRect A1 = new(880, 0, 1040, 1040, Pixels);
    private static readonly DesktopRect B0 = new(1920, 0, 1040, 1040, Pixels);
    private static readonly DesktopRect B1 = new(2800, 0, 1040, 1040, Pixels);

    private static IReadOnlyDictionary<string, WindowResult> ByToken(BatchOutcome outcome) =>
        outcome.Windows.ToDictionary(result => result.Identity.Token);

    private static (string Window, string Binding, int Slot, long Sequence)[] Summarize(ArrangementState state) =>
        [.. state.Assignments.Select(assignment =>
            (assignment.Window.Token, assignment.Slot.BindingId, assignment.Slot.Index, assignment.Sequence))];

    private static (string Window, string Binding, int Slot)[] SlotsBySequence(ArrangementState state) =>
        [.. Summarize(state).Select(item => (item.Window, item.Binding, item.Slot))];

    [Fact]
    public async Task NewClientsAreAssignedOldestFirstWithFinalOnlyActivation()
    {
        using var fixture = new Fixture([5, 2, 4, 1, 3]);
        Assert.Empty(fixture.Engine.ReadState().Assignments);
        Assert.Empty(fixture.Windows.Effects);
        Assert.Equal(0, fixture.Displays.Reads);

        var initial = await fixture.Run(ArrangeMode.New);
        Assert.Equal(BatchStatus.Completed, initial.Status);
        Assert.Equal(EvidenceKind.Simulated, initial.Evidence);
        Assert.Equal(5, initial.Counts.Completed);
        Assert.Equal(1, fixture.Displays.Reads);
        Assert.Equal(new[]
        {
            ("1", "A", 0, 0L), ("2", "A", 1, 1L), ("3", "B", 0, 2L), ("4", "B", 1, 3L), ("5", "A", 0, 4L)
        }, Summarize(fixture.Engine.ReadState()));

        var byToken = ByToken(initial);
        foreach (var (token, bounds) in new[] { ("1", A0), ("2", A1), ("3", B0), ("4", B1), ("5", A0) })
        {
            Assert.Equal(OperationStatus.Succeeded, byToken[token].Status);
            Assert.Equal(bounds, byToken[token].Intended);
            Assert.Equal(bounds, byToken[token].Observed);
            Assert.Null(byToken[token].Adjusted);
        }

        var labels = fixture.Windows.Effects.Select(effect => effect.Label).ToArray();
        Assert.Equal(5, labels.Count(label => label.EndsWith(":resize", StringComparison.Ordinal)));
        Assert.Equal(["5:activate"], labels.Where(label => label.EndsWith(":activate", StringComparison.Ordinal)).ToArray());
        Assert.Equal("5", fixture.Windows.Foreground?.Token);
        Assert.Contains("stack:restack", labels);
        var lastResize = labels.Select((label, index) => (label, index))
            .Where(item => item.label.EndsWith(":resize", StringComparison.Ordinal)).Max(item => item.index);
        Assert.True(Array.IndexOf(labels, "5:activate") > lastResize);
        Assert.DoesNotContain(labels, label => label.EndsWith(":restore", StringComparison.Ordinal));
        Assert.DoesNotContain(labels, label => label.EndsWith(":correct", StringComparison.Ordinal));

        fixture.Windows.Notify(2, WindowEventKind.Closed);
        fixture.Windows.Add(6);
        var added = Assert.Single((await fixture.Run(ArrangeMode.New)).Windows);
        Assert.Equal("6", added.Identity.Token);
        Assert.Equal(OperationStatus.Succeeded, added.Status);
        Assert.Equal(A1, added.Intended);
        Assert.Equal(A1, added.Observed);
        Assert.Equal(new[]
        {
            ("1", "A", 0, 0L), ("3", "B", 0, 2L), ("4", "B", 1, 3L), ("5", "A", 0, 4L), ("6", "A", 1, 5L)
        }, Summarize(fixture.Engine.ReadState()));

        var reset = await fixture.Run(ArrangeMode.All);
        Assert.Equal(5, reset.Counts.Completed);
        Assert.Equal(A1, ByToken(reset)["3"].Intended);
        Assert.Equal(new[]
        {
            ("1", "A", 0), ("3", "A", 1), ("4", "B", 0), ("5", "B", 1), ("6", "A", 0)
        }, SlotsBySequence(fixture.Engine.ReadState()));
    }

    [Fact]
    public async Task OutOfOrderCompletionDoesNotAlterReservationsOrFinalFocus()
    {
        using var fixture = new Fixture([1, 2, 3]);
        fixture.Windows.GateResize("1", "2");
        var result = await fixture.Run(ArrangeMode.New);

        Assert.Equal(BatchStatus.Completed, result.Status);
        var completions = fixture.Windows.ResizeCompletions.ToArray();
        Assert.True(Array.IndexOf(completions, "2") < Array.IndexOf(completions, "1"),
            "Client 2 must finish resizing before the gated client 1.");
        Assert.Equal(new[] { ("1", "A", 0), ("2", "A", 1), ("3", "B", 0) },
            SlotsBySequence(fixture.Engine.ReadState()));
        var labels = fixture.Windows.Effects.Select(effect => effect.Label).ToArray();
        Assert.Equal(["3:activate"], labels.Where(label => label.EndsWith(":activate", StringComparison.Ordinal)).ToArray());
        Assert.Equal("3", fixture.Windows.Foreground?.Token);
    }

    [Fact]
    public async Task FailureRetainsReservationAndNextNewRetriesTheSameSlot()
    {
        using var fixture = new Fixture([1, 2]);
        fixture.Windows.SetIgnoreResize("1");
        var outcome = await fixture.Run(ArrangeMode.New);

        Assert.Equal(BatchStatus.Failed, outcome.Status);
        var byToken = ByToken(outcome);
        Assert.Equal(OperationStatus.Failed, byToken["1"].Status);
        Assert.Equal(4, byToken["1"].Attempts);
        Assert.Equal(OperationStatus.Succeeded, byToken["2"].Status);
        Assert.Equal(4, fixture.Windows.Effects.Count(effect => effect.Label == "1:resize"));
        Assert.Equal(new[] { ("1", "A", 0), ("2", "A", 1) }, SlotsBySequence(fixture.Engine.ReadState()));
        Assert.False(fixture.Engine.ReadState().Assignments.Single(item => item.Window.Token == "1").Released);

        fixture.Windows.ClearIgnoreResize();
        fixture.Windows.Add(3);
        var retry = await fixture.Run(ArrangeMode.New);
        Assert.Equal(2, retry.Counts.Completed);
        var retried = ByToken(retry);
        Assert.Equal(OperationStatus.Succeeded, retried["1"].Status);
        Assert.Equal(A0, retried["1"].Intended);
        Assert.Equal(OperationStatus.Succeeded, retried["3"].Status);
        Assert.Equal(B0, retried["3"].Intended);
    }

    [Fact]
    public async Task ActiveBatchRejectsAnotherStartAndCancellationReleasesPendingReservations()
    {
        using var fixture = new Fixture([1, 2]);
        fixture.Windows.GateResize("1", null);
        var running = fixture.Start(ArrangeMode.All);
        var progress = Assert.IsType<BatchProgress>(fixture.Engine.ReadState().ActiveBatch);

        var busy = await fixture.Start(ArrangeMode.New);
        Assert.Equal(BatchStatus.Busy, busy.Status);
        Assert.Equal(1, fixture.Displays.Reads);
        Assert.Equal(progress.BatchId, busy.BatchId);
        Assert.Equal(OperationStatus.Unavailable,
            (await fixture.Engine.CancelAsync(Guid.Empty, CancellationToken.None)).Status);
        Assert.Equal(OperationStatus.Succeeded,
            (await fixture.Engine.CancelAsync(progress.BatchId, CancellationToken.None)).Status);
        // Cancellation callbacks may resume the engine asynchronously; do not
        // advance placement timers or a pending job may finish before it stops.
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
        Assert.DoesNotContain(fixture.Windows.Effects,
            effect => effect.Label.EndsWith(":activate", StringComparison.Ordinal));
        Assert.Empty((await fixture.Run(ArrangeMode.New)).Windows);
        Assert.Equal(2, (await fixture.Run(ArrangeMode.All)).Counts.Completed);
    }

    [Theory]
    [InlineData(WindowEventKind.ManuallyAdjusted, OperationStatus.Released)]
    [InlineData(WindowEventKind.Closed, OperationStatus.Unavailable)]
    public async Task WindowEventsDuringBatchReleaseAffectedClientsWithoutFurtherEffects(
        WindowEventKind change, OperationStatus status)
    {
        using var fixture = new Fixture([1, 2, 3]);
        var running = fixture.Start(ArrangeMode.New);
        fixture.Windows.Notify(1, change);
        fixture.Windows.Notify(2, change);
        var mark = fixture.Windows.Effects.Length;
        var result = await fixture.Clock.Complete(running);

        var byToken = ByToken(result);
        Assert.Equal(status, byToken["1"].Status);
        Assert.Equal(status, byToken["2"].Status);
        Assert.Equal(OperationStatus.Succeeded, byToken["3"].Status);
        var later = fixture.Windows.Effects.Skip(mark).Select(effect => effect.Label).ToArray();
        Assert.DoesNotContain(later, label =>
            label.StartsWith("1:", StringComparison.Ordinal) || label.StartsWith("2:", StringComparison.Ordinal));
        Assert.Equal(["3:activate"],
            fixture.Windows.Effects.Select(effect => effect.Label)
                .Where(label => label.EndsWith(":activate", StringComparison.Ordinal)).ToArray());
        Assert.Empty((await fixture.Run(ArrangeMode.New)).Windows);
    }

    [Fact]
    public async Task MinimizeAfterMovementReleasesWithoutActivation()
    {
        using var fixture = new Fixture([1]);
        var running = fixture.Start(ArrangeMode.New);
        fixture.Windows.SetState(1, WindowState.Minimized);
        var result = await fixture.Clock.Complete(running);

        Assert.Equal(BatchStatus.Released, result.Status);
        Assert.Equal(OperationStatus.Released, Assert.Single(result.Windows).Status);
        Assert.Contains("1:resize", fixture.Windows.Effects.Select(effect => effect.Label));
        Assert.DoesNotContain(fixture.Windows.Effects,
            effect => effect.Label.EndsWith(":activate", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TopologyChangeMidBatchUsesOneSnapshotAndNextCommandPicksUpNewSnapshot()
    {
        using var fixture = new Fixture([1, 2]);
        fixture.Displays.ReadLimit = 1;
        var running = fixture.Start(ArrangeMode.New);
        fixture.Displays.Publish(S06);
        var completed = await fixture.Clock.Complete(running);

        Assert.Equal(BatchStatus.Completed, completed.Status);
        Assert.Equal(2, completed.Counts.Completed);
        Assert.Equal(1, fixture.Displays.Reads);
        Assert.All(fixture.Windows.Captures, capture => Assert.Same(S01, capture));

        fixture.Displays.ReadLimit = 2;
        fixture.Windows.ClearCaptures();
        var next = await fixture.Run(ArrangeMode.All);
        Assert.Equal(BatchStatus.Completed, next.Status);
        Assert.Equal(2, fixture.Displays.Reads);
        Assert.NotEmpty(fixture.Windows.Captures);
        Assert.All(fixture.Windows.Captures, capture => Assert.Same(S06, capture));
        var byToken = ByToken(next);
        Assert.Equal(A0, byToken["1"].Intended);
        Assert.Equal(A1, byToken["2"].Intended);
        Assert.All(fixture.Engine.ReadState().Assignments,
            assignment => Assert.Equal(2, assignment.SnapshotRevision));
    }

    [Fact]
    public async Task WorkAreaOnlyChangePreservesTheSavedExactBoundsMatch()
    {
        using var fixture = new Fixture([1]);
        Assert.Equal(A0, Assert.Single((await fixture.Run(ArrangeMode.All)).Windows).Intended);

        var prior = S01.RequireDisplay(Left);
        var changed = new DisplayDescriptor(Left, prior.Identity, prior.Bounds,
            new(0, 40, 1920, 1000, Pixels), prior.ActivePixels, prior.UiScale, true);
        var revision = new DisplaySnapshot(2, [changed, S01.RequireDisplay(Right)]);
        fixture.Displays.Publish(revision);
        fixture.Windows.ClearCaptures();
        var rerun = await fixture.Run(ArrangeMode.All);

        var window = Assert.Single(rerun.Windows);
        Assert.Equal(OperationStatus.Succeeded, window.Status);
        Assert.Equal(new DesktopRect(0, 40, 1040, 1000, Pixels), window.Intended);
        Assert.All(fixture.Windows.Captures, capture => Assert.Same(revision, capture));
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
    public async Task FailedCaptureDoesNotDispatchOrReserve(ArrangeMode mode)
    {
        using var fixture = new Fixture([1]);
        Assert.Equal(1, (await fixture.Run(ArrangeMode.All)).Counts.Completed);
        var preserved = fixture.Engine.ReadState().Assignments;
        var effects = fixture.Windows.Effects.Length;
        fixture.Displays.ReadLimit = 1;
        var failed = await fixture.Run(mode);

        Assert.True(failed.DisplayReadFailed);
        Assert.Equal(BatchStatus.Failed, failed.Status);
        Assert.Empty(failed.Windows);
        Assert.Equal(2, fixture.Displays.Reads);
        Assert.Equal(preserved.AsEnumerable(), fixture.Engine.ReadState().Assignments.AsEnumerable());
        Assert.Equal(effects, fixture.Windows.Effects.Length);
    }

    [Fact]
    public async Task FinalActivationMustBeObservedInForeground()
    {
        using var fixture = new Fixture([1, 2]);
        fixture.Windows.SetState(1, WindowState.Maximized);
        fixture.Windows.IgnoreActivation = true;
        var result = await fixture.Run(ArrangeMode.New);

        Assert.Equal(BatchStatus.Failed, result.Status);
        var byToken = ByToken(result);
        Assert.Equal(OperationStatus.Succeeded, byToken["1"].Status);
        Assert.Equal(OperationStatus.Failed, byToken["2"].Status);
        Assert.NotNull(byToken["2"].Reason);
        var labels = fixture.Windows.Effects.Select(effect => effect.Label).ToArray();
        Assert.Contains("1:restore", labels);
        Assert.Contains("1:resize", labels);
        Assert.Contains("2:resize", labels);
        Assert.Equal(["2:activate"],
            labels.Where(label => label.EndsWith(":activate", StringComparison.Ordinal)).ToArray());
        Assert.Null(fixture.Windows.Foreground);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DeniedForegroundStillChecksForStackDrift(bool reverse)
    {
        using var fixture = new Fixture([1, 2, 3]);
        fixture.Windows.DenyActivation = true;
        fixture.Windows.ReverseOnDenial = reverse;
        var result = await fixture.Run(ArrangeMode.All);
        Assert.Equal(BatchStatus.Failed, result.Status);
        Assert.Equal(reverse ? 3 : 1, result.Counts.Failed);
        Assert.Contains("denied", result.Windows[^1].Reason);
        Assert.Equal(reverse, result.Windows[^1].Reason!.Contains("stacking"));
        Assert.Equal("3:activate", Assert.Single(fixture.Windows.Effects.Where(e => e.Label.EndsWith(":activate"))).Label);
    }

    [Fact]
    public async Task ObservedStackDriftFailsFinalVerification()
    {
        using var fixture = new Fixture([1, 2]);
        fixture.Windows.DriftObservedStack = true;
        var result = await fixture.Run(ArrangeMode.New);

        Assert.Equal(BatchStatus.Failed, result.Status);
        var final = ByToken(result)["2"];
        Assert.Equal(OperationStatus.Failed, final.Status);
        Assert.NotNull(final.Reason);
        Assert.DoesNotContain(fixture.Windows.Effects.Select(effect => effect.Label),
            label => label.EndsWith(":activate", StringComparison.Ordinal) && label != "2:activate");
    }

    [Fact]
    public async Task OnePixelOutsideTheRightBoundaryStillRequiresCorrection()
    {
        using var fixture = new Fixture([1, 2]);
        fixture.Windows.SetSettledSize("2", 1041, 1040);
        var result = await fixture.Run(ArrangeMode.All);
        Assert.Equal(BatchStatus.Completed, result.Status);
        Assert.Equal(new DesktopRect(879, 0, 1041, 1040, Pixels), ByToken(result)["2"].Observed);
        Assert.Contains("2:correct", fixture.Windows.Effects.Select(e => e.Label));
    }

    [Fact]
    public async Task StableLargerFrameIsPreservedByPositionOnlyCorrection()
    {
        using var fixture = new Fixture([1, 2]);
        fixture.Windows.SetSettledSize("2", 1146, 1040);
        var result = await fixture.Run(ArrangeMode.New);

        Assert.Equal(BatchStatus.Completed, result.Status);
        var byToken = ByToken(result);
        Assert.Null(byToken["1"].Adjusted);
        Assert.Equal(A0, byToken["1"].Observed);
        var corrected = byToken["2"];
        var expected = new DesktopRect(774, 0, 1146, 1040, Pixels);
        Assert.Equal(OperationStatus.Succeeded, corrected.Status);
        Assert.Equal(A1, corrected.Intended);
        Assert.Equal(expected, corrected.Adjusted);
        Assert.Equal(expected, corrected.Observed);
        Assert.Equal(2, corrected.Attempts);
        Assert.Null(corrected.Reason);
        Assert.Equal(1920, corrected.Observed!.Value.X + corrected.Observed.Value.Width);
        Assert.Equal(expected, fixture.Windows.BoundsOf(2));
        var labels = fixture.Windows.Effects.Select(effect => effect.Label).ToArray();
        Assert.Equal(1, labels.Count(label => label == "2:resize"));
        Assert.Equal(1, labels.Count(label => label == "2:correct"));
    }

    [Theory]
    [InlineData(2, BatchStatus.Completed)]
    [InlineData(-3, BatchStatus.Failed)]
    public async Task SettledWidthWithinTolerancePassesAndUndershootBeyondToleranceFails(
        int delta, BatchStatus expected)
    {
        using var fixture = new Fixture([1]);
        fixture.Windows.SettledWidthDelta = delta;
        var result = await fixture.Run(ArrangeMode.New);

        Assert.Equal(expected, result.Status);
        var window = Assert.Single(result.Windows);
        Assert.Equal(new DesktopRect(0, 0, 1040 + delta, 1040, Pixels), window.Observed);
        if (expected == BatchStatus.Failed)
            Assert.Equal(4, window.Attempts);
    }

    [Fact]
    public async Task RepeatAndStackOverflowUsesTheSameSlotWithoutReflowOnClosure()
    {
        var saved = ImmutableArray.Create(M1Fixtures.LeftHalves with { Preset = MonitorPreset.Full });
        using var fixture = new Fixture([1, 2, 3, 4], saved);
        var result = await fixture.Run(ArrangeMode.New);

        Assert.Equal(BatchStatus.Completed, result.Status);
        Assert.Equal(4, result.Counts.Completed);
        Assert.All(result.Windows, window =>
        {
            Assert.Equal(new DesktopRect(0, 0, 1920, 1040, Pixels), window.Intended);
            Assert.Equal(new DesktopRect(0, 0, 1920, 1040, Pixels), window.Observed);
        });
        Assert.Equal(new[] { ("1", "A", 0), ("2", "A", 0), ("3", "A", 0), ("4", "A", 0) },
            SlotsBySequence(fixture.Engine.ReadState()));

        fixture.Windows.Notify(2, WindowEventKind.Closed);
        Assert.Empty((await fixture.Run(ArrangeMode.New)).Windows);
    }

    [Fact]
    public async Task ReconnectPreservesExistingReservationsUntilAll()
    {
        using var fixture = new Fixture([1, 2, 3, 4]);
        Assert.Equal(4, (await fixture.Run(ArrangeMode.All)).Counts.Completed);
        var initial = Summarize(fixture.Engine.ReadState());

        fixture.Displays.Publish(S06);
        fixture.Windows.Add(5);
        var mark = fixture.Windows.Effects.Length;
        var added = Assert.Single((await fixture.Run(ArrangeMode.New)).Windows);
        Assert.Equal("5", added.Identity.Token);
        Assert.Equal(OperationStatus.Succeeded, added.Status);
        Assert.Equal(A0, added.Intended);
        Assert.Equal(initial, Summarize(fixture.Engine.ReadState()).Take(4).ToArray());
        var labels = fixture.Windows.Effects.Skip(mark).Select(effect => effect.Label).ToArray();
        Assert.DoesNotContain(labels, label =>
            label.StartsWith("1:", StringComparison.Ordinal) || label.StartsWith("2:", StringComparison.Ordinal) ||
            label.StartsWith("3:", StringComparison.Ordinal) || label.StartsWith("4:", StringComparison.Ordinal));

        fixture.Displays.Publish(new DisplaySnapshot(3, S01.Displays));
        Assert.Empty((await fixture.Run(ArrangeMode.New)).Windows);
        Assert.Equal(5, (await fixture.Run(ArrangeMode.All)).Counts.Completed);
        Assert.Equal(new[]
        {
            ("1", "A", 0), ("2", "A", 1), ("3", "B", 0), ("4", "B", 1), ("5", "A", 0)
        }, SlotsBySequence(fixture.Engine.ReadState()));
        Assert.All(fixture.Engine.ReadState().Assignments,
            assignment => Assert.Equal(3, assignment.SnapshotRevision));
    }

    [Fact]
    public async Task LocalResetRestartsOnlyTheEditedMonitorInPreservedOrder()
    {
        using var fixture = new Fixture([1, 2, 3, 4]);
        Assert.Equal(4, (await fixture.Run(ArrangeMode.All)).Counts.Completed);
        var initial = Summarize(fixture.Engine.ReadState());

        var committed = M1Fixtures.LeftHalves with { WidthPx = 1300 };
        var reset = SessionReset.AfterCommit(
            new([M1Fixtures.LeftHalves, M1Fixtures.RightHalves], AppPreferences.Default),
            new([committed, M1Fixtures.RightHalves], AppPreferences.Default));
        Assert.Equal(ResetScope.Local, reset.Scope);
        Assert.Equal("A", Assert.Single(reset.Bindings));
        fixture.Engine.ApplyReset(reset);

        var mark = fixture.Windows.Effects.Length;
        var rerun = await fixture.Run(ArrangeMode.New,
            new MonitorIntent([committed, M1Fixtures.RightHalves]));
        Assert.Equal(2, rerun.Counts.Completed);
        var byToken = ByToken(rerun);
        Assert.Equal(new DesktopRect(0, 0, 1300, 1040, Pixels), byToken["1"].Intended);
        Assert.Equal(new DesktopRect(620, 0, 1300, 1040, Pixels), byToken["2"].Intended);
        var labels = fixture.Windows.Effects.Skip(mark).Select(effect => effect.Label).ToArray();
        Assert.DoesNotContain(labels, label =>
            label.StartsWith("3:", StringComparison.Ordinal) || label.StartsWith("4:", StringComparison.Ordinal));

        var current = Summarize(fixture.Engine.ReadState());
        Assert.Equal(initial.Single(item => item.Window == "3"), current.Single(item => item.Window == "3"));
        Assert.Equal(initial.Single(item => item.Window == "4"), current.Single(item => item.Window == "4"));
        Assert.Equal(new[] { ("1", "A", 0), ("2", "A", 1), ("3", "B", 0), ("4", "B", 1) },
            SlotsBySequence(fixture.Engine.ReadState()));
    }

    [Fact]
    public async Task GlobalResetReassignsEveryoneOnNextNewAndNoneResetsNothing()
    {
        using var fixture = new Fixture([1, 2]);
        Assert.Equal(2, (await fixture.Run(ArrangeMode.All)).Counts.Completed);

        fixture.Engine.ApplyReset(SessionReset.None);
        Assert.Empty((await fixture.Run(ArrangeMode.New)).Windows);

        fixture.Engine.ApplyReset(SessionReset.Global);
        var mark = fixture.Windows.Effects.Length;
        var rerun = await fixture.Run(ArrangeMode.New);
        Assert.Equal(2, rerun.Counts.Completed);
        var labels = fixture.Windows.Effects.Skip(mark).Select(effect => effect.Label).ToArray();
        Assert.Contains("1:resize", labels);
        Assert.Contains("2:resize", labels);
        Assert.Equal(new[] { ("1", "A", 0), ("2", "A", 1) }, SlotsBySequence(fixture.Engine.ReadState()));
    }

    private sealed class Fixture : IDisposable
    {
        public ManualPlacementTime Clock { get; } = new();
        public ScriptedDisplays Displays { get; } = new(S01, []);
        public FakeWindows Windows { get; }
        public ArrangementEngine Engine { get; }
        public ImmutableArray<MonitorSettings> Saved { get; }

        public Fixture(int[] clients, ImmutableArray<MonitorSettings>? saved = null)
        {
            Saved = saved ?? [M1Fixtures.LeftHalves, M1Fixtures.RightHalves];
            Windows = new FakeWindows(Clock);
            Engine = M1Fixtures.CreateEngine(Displays, Windows, Clock);
            foreach (var client in clients)
                Windows.Add(client);
        }

        public MonitorIntent Intent() => new(Saved);

        public Task<BatchOutcome> Start(ArrangeMode mode, ArrangementIntent? intent = null) =>
            Engine.StartAsync(new(mode, intent ?? Intent()), TestContext.Current.CancellationToken);

        public Task<BatchOutcome> Run(ArrangeMode mode, ArrangementIntent? intent = null) =>
            Clock.Complete(Start(mode, intent));

        public void Dispose() => Engine.Dispose();
    }
}

internal static class M1Fixtures
{
    public static readonly MonitorSettings LeftHalves = new(new("A", S01.Displays[0].Bounds),
        true, MonitorPreset.HalvesLeftRight, 1040, 739);
    public static readonly MonitorSettings RightHalves = new(new("B", S01.Displays[1].Bounds),
        true, MonitorPreset.HalvesLeftRight, 1040, 739);

    public static ArrangementEngine CreateEngine(IDisplaySource displays, IWindowBackend windows,
        TimeProvider? clock = null) => new(displays, windows, ResolveExactBounds, clock);

    /// <summary>Matches saved bindings by exact full desktop bounds, mirroring
    /// <c>WindowsMonitorBindingResolver.ResolveSaved</c>.</summary>
    public static ImmutableArray<MonitorMatchResult> ResolveExactBounds(
        ImmutableArray<MonitorBinding> bindings, DisplaySnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (bindings.IsDefault)
            throw new ArgumentException("Monitor bindings are required.", nameof(bindings));
        MonitorBinding.ValidateCollection(bindings);
        return [.. bindings.Select(binding =>
        {
            var candidates = snapshot.Displays.Where(display => display.Bounds == binding.Bounds).ToArray();
            var result = candidates.Length switch
            {
                0 => new MonitorMatchResult(binding.Id, MonitorMatchStatus.Missing, []),
                1 when candidates[0].UnavailableReason is { } reason =>
                    new MonitorMatchResult(binding.Id, MonitorMatchStatus.Unavailable, [candidates[0].Id], reason),
                1 => new MonitorMatchResult(binding.Id, MonitorMatchStatus.Resolved, [candidates[0].Id]),
                _ => new MonitorMatchResult(binding.Id, MonitorMatchStatus.Ambiguous,
                    [.. candidates.Select(candidate => candidate.Id)])
            };
            result.ValidateFor(binding, snapshot);
            return result;
        })];
    }
}

/// <summary>Thread-safe fake implementing both window seams. The engine dispatches
/// concurrently, so every piece of mutable state is guarded by one lock and event
/// handlers are invoked outside it.</summary>
internal sealed class FakeWindows(TimeProvider? clock = null) : IWindowBackend, IBatchWindowBackend
{
    private readonly object _gate = new();
    private readonly Dictionary<WindowIdentity, WindowDescriptor> _windows = [];
    private readonly Dictionary<WindowIdentity, WindowBand> _bands = [];
    private readonly List<StackEntry> _stack = [];
    private readonly List<(string Label, TimeSpan Time)> _effects = [];
    private readonly List<DisplaySnapshot> _captures = [];
    private readonly List<string> _resizeCompletions = [];
    private readonly HashSet<string> _ignoreResize = [];
    private readonly Dictionary<string, (int Width, int Height)> _settledSizes = [];
    private Action<WindowEvent>? _changed;
    private WindowIdentity? _foreground;
    private bool _ignoreActivation;
    private bool _driftObservedStack;
    private int _settledWidthDelta;
    private string? _blockedResizeToken;
    private string? _unblockingResizeToken;
    private TaskCompletionSource _resizeGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _resizeGateConsumed;

    public ImmutableArray<(string Label, TimeSpan Time)> Effects
    {
        get { lock (_gate) return [.. _effects]; }
    }

    public ImmutableArray<DisplaySnapshot> Captures
    {
        get { lock (_gate) return [.. _captures]; }
    }

    public ImmutableArray<string> ResizeCompletions
    {
        get { lock (_gate) return [.. _resizeCompletions]; }
    }

    public WindowIdentity? Foreground
    {
        get { lock (_gate) return _foreground; }
    }

    public bool DenyActivation { get; set; }
    public bool ReverseOnDenial { get; set; }
    public bool IgnoreActivation
    {
        get { lock (_gate) return _ignoreActivation; }
        set { lock (_gate) _ignoreActivation = value; }
    }

    public bool DriftObservedStack
    {
        get { lock (_gate) return _driftObservedStack; }
        set { lock (_gate) _driftObservedStack = value; }
    }

    public int SettledWidthDelta
    {
        get { lock (_gate) return _settledWidthDelta; }
        set { lock (_gate) _settledWidthDelta = value; }
    }

    public void SetIgnoreResize(params string[] tokens)
    {
        lock (_gate)
        {
            _ignoreResize.Clear();
            _ignoreResize.UnionWith(tokens);
        }
    }

    public void ClearIgnoreResize()
    {
        lock (_gate) _ignoreResize.Clear();
    }

    public void SetSettledSize(string token, int width, int height)
    {
        lock (_gate) _settledSizes[token] = (width, height);
    }

    public void ClearCaptures()
    {
        lock (_gate) _captures.Clear();
    }

    public void GateResize(string blockedToken, string? unblockingToken)
    {
        lock (_gate)
        {
            _blockedResizeToken = blockedToken;
            _unblockingResizeToken = unblockingToken;
            _resizeGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _resizeGateConsumed = false;
        }
    }

    public DesktopRect? BoundsOf(int serial)
    {
        lock (_gate)
            return _windows.TryGetValue(new WindowIdentity(serial.ToString()), out var window)
                ? window.VisibleBounds : null;
    }

    public void Add(int serial)
    {
        var identity = new WindowIdentity(serial.ToString());
        lock (_gate)
        {
            _windows[identity] = S08Window with
            {
                Identity = identity,
                ProcessStarted = DateTimeOffset.UnixEpoch.AddSeconds(serial),
                Capabilities = WindowCapabilities.Observe | WindowCapabilities.Restore |
                    WindowCapabilities.Move | WindowCapabilities.Activate
            };
            _bands[identity] = WindowBand.Normal;
            _stack.Add(new StackEntry(identity, WindowBand.Normal));
        }
    }

    public void SetState(int serial, WindowState state)
    {
        var identity = new WindowIdentity(serial.ToString());
        lock (_gate)
        {
            if (_windows.TryGetValue(identity, out var window))
                _windows[identity] = window with { State = state };
        }
    }

    public void Notify(int serial, WindowEventKind kind)
    {
        var identity = new WindowIdentity(serial.ToString());
        Action<WindowEvent>? handler;
        lock (_gate)
        {
            if (kind == WindowEventKind.Closed)
            {
                _windows.Remove(identity);
                _bands.Remove(identity);
                _stack.RemoveAll(entry => entry.Identity == identity);
                if (_foreground == identity)
                    _foreground = null;
            }
            handler = _changed;
        }
        handler?.Invoke(new WindowEvent(identity, kind));
    }

    public Task<OperationResult<ImmutableArray<WindowDescriptor>>> DiscoverAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        lock (_gate)
            return Task.FromResult(new OperationResult<ImmutableArray<WindowDescriptor>>(
                OperationStatus.Succeeded, EvidenceKind.Simulated, [.. _windows.Values]));
    }

    public Task<OperationResult<WindowObservation>> ObserveAsync(WindowIdentity identity,
        WindowOperationContext context, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _captures.Add(context.Snapshot);
            return Task.FromResult(_windows.ContainsKey(identity)
                ? new OperationResult<WindowObservation>(OperationStatus.Succeeded, EvidenceKind.Simulated,
                    ObservationLocked(identity, context.SnapshotRevision))
                : Unavailable<WindowObservation>("Window is unavailable."));
        }
    }

    public Task<OperationResult<WindowConstraints>> GetConstraintsAsync(WindowIdentity identity,
        WindowOperationContext context, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _captures.Add(context.Snapshot);
            return Task.FromResult(_windows.ContainsKey(identity)
                ? new OperationResult<WindowConstraints>(OperationStatus.Succeeded, EvidenceKind.Simulated,
                    new WindowConstraints(ConstraintState.Unknown, null, context.Display, context.Space,
                        context.SnapshotRevision, ConstraintEvidenceSource.Unavailable,
                        "The fake does not probe client minima."))
                : Unavailable<WindowConstraints>("Window is unavailable."));
        }
    }

    public Task<OperationResult<WindowObservation>> RestoreAsync(WindowIdentity identity,
        WindowOperationContext context, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _captures.Add(context.Snapshot);
            if (!_windows.TryGetValue(identity, out var window))
                return Task.FromResult(Unavailable<WindowObservation>("Window is unavailable."));
            LogLocked(identity, "restore");
            _windows[identity] = window with { State = WindowState.Normal };
            return Task.FromResult(new OperationResult<WindowObservation>(OperationStatus.Succeeded,
                EvidenceKind.Simulated, ObservationLocked(identity, context.SnapshotRevision)));
        }
    }

    public Task<OperationResult<WindowObservation>> MoveAsync(WindowIdentity identity,
        WindowOperationContext context, ResolvedTarget target, CancellationToken token) =>
        ResizeCore(context.Snapshot, identity, target, "move", token);

    public Task<OperationResult<WindowObservation>> ActivateAsync(WindowIdentity identity,
        WindowOperationContext context, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _captures.Add(context.Snapshot);
            if (!_windows.ContainsKey(identity))
                return Task.FromResult(Unavailable<WindowObservation>("Window is unavailable."));
            LogLocked(identity, "activate");
            if (DenyActivation)
            {
                if (ReverseOnDenial)
                    _stack.Reverse();
                return Task.FromResult(new OperationResult<WindowObservation>(OperationStatus.Failed,
                    EvidenceKind.Simulated, null, "Activation request was denied."));
            }
            if (!_ignoreActivation)
                _foreground = identity;
            return Task.FromResult(new OperationResult<WindowObservation>(OperationStatus.Succeeded,
                EvidenceKind.Simulated, ObservationLocked(identity, context.SnapshotRevision)));
        }
    }

    public Task<OperationResult<WindowObservation>> ResizeWithoutActivationOrReorderAsync(
        DisplaySnapshot capture, WindowIdentity identity, ResolvedTarget target, CancellationToken token) =>
        ResizeCore(capture, identity, target, "resize", token);

    public Task<OperationResult<WindowObservation>> CorrectPositionAsync(DisplaySnapshot capture,
        WindowIdentity identity, ResolvedTarget destination, DesktopRect expectedSource, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _captures.Add(capture);
            if (!_windows.TryGetValue(identity, out var window))
                return Task.FromResult(Unavailable<WindowObservation>("Window is unavailable."));
            if (window.VisibleBounds != expectedSource ||
                destination.Bounds.Width != expectedSource.Width ||
                destination.Bounds.Height != expectedSource.Height ||
                destination.Bounds.Space != expectedSource.Space)
                return Task.FromResult(new OperationResult<WindowObservation>(OperationStatus.Stale,
                    EvidenceKind.Simulated, null, "The source frame changed or the size would change."));
            LogLocked(identity, "correct");
            _windows[identity] = window with { VisibleBounds = destination.Bounds };
            return Task.FromResult(new OperationResult<WindowObservation>(OperationStatus.Succeeded,
                EvidenceKind.Simulated, ObservationLocked(identity, capture.Revision)));
        }
    }

    public Task<OperationResult<StackObservation>> RestackWithinBandsAsync(DisplaySnapshot capture,
        ImmutableArray<StackEntry> bottomToTop, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _captures.Add(capture);
            foreach (var entry in bottomToTop)
            {
                if (!_windows.ContainsKey(entry.Identity) ||
                    !_bands.TryGetValue(entry.Identity, out var band) || band != entry.Band)
                    return Task.FromResult(new OperationResult<StackObservation>(OperationStatus.Stale,
                        EvidenceKind.Simulated, null, "Stack context changed."));
            }
            _stack.Clear();
            _stack.AddRange(bottomToTop);
            LogLocked(null, "restack");
            return Task.FromResult(new OperationResult<StackObservation>(OperationStatus.Succeeded,
                EvidenceKind.Simulated, new StackObservation(bottomToTop, _foreground)));
        }
    }

    public Task<OperationResult<StackObservation>> ObserveStackAsync(DisplaySnapshot capture,
        ImmutableArray<WindowIdentity> identities, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _captures.Add(capture);
            var wanted = new HashSet<WindowIdentity>(identities);
            var entries = _stack.Where(entry => wanted.Contains(entry.Identity)).ToImmutableArray();
            if (_driftObservedStack && !entries.IsEmpty)
            {
                var first = entries[0];
                var drifted = entries.SetItem(0, first with
                {
                    Band = first.Band == WindowBand.Normal ? WindowBand.Topmost : WindowBand.Normal
                });
                return Task.FromResult(new OperationResult<StackObservation>(OperationStatus.Succeeded,
                    EvidenceKind.Simulated, new StackObservation(drifted, null)));
            }
            return Task.FromResult(new OperationResult<StackObservation>(OperationStatus.Succeeded,
                EvidenceKind.Simulated, new StackObservation(entries, _foreground)));
        }
    }

    public IDisposable Subscribe(Action<WindowEvent> onEvent)
    {
        lock (_gate) _changed += onEvent;
        return new EventSubscription(() =>
        {
            lock (_gate) _changed -= onEvent;
        });
    }

    private async Task<OperationResult<WindowObservation>> ResizeCore(DisplaySnapshot capture,
        WindowIdentity identity, ResolvedTarget target, string effect, CancellationToken token)
    {
        Task? gate = null;
        lock (_gate)
        {
            _captures.Add(capture);
            if (!_windows.ContainsKey(identity))
                return Unavailable<WindowObservation>("Window is unavailable.");
            if (_blockedResizeToken == identity.Token && !_resizeGateConsumed)
            {
                _resizeGateConsumed = true;
                gate = _resizeGate.Task;
            }
        }
        if (gate is not null)
            await gate.WaitAsync(token).ConfigureAwait(false);

        lock (_gate)
        {
            if (!_windows.TryGetValue(identity, out var window))
                return Unavailable<WindowObservation>("Window is unavailable.");
            LogLocked(identity, effect);
            if (!_ignoreResize.Contains(identity.Token))
            {
                var bounds = _settledSizes.TryGetValue(identity.Token, out var size)
                    ? new DesktopRect(target.Bounds.X, target.Bounds.Y, size.Width, size.Height, target.Bounds.Space)
                    : new DesktopRect(target.Bounds.X, target.Bounds.Y,
                        target.Bounds.Width + _settledWidthDelta, target.Bounds.Height, target.Bounds.Space);
                _windows[identity] = window with { VisibleBounds = bounds };
            }
            _resizeCompletions.Add(identity.Token);
            var observation = ObservationLocked(identity, capture.Revision);
            if (_unblockingResizeToken == identity.Token)
                _resizeGate.TrySetResult();
            return new OperationResult<WindowObservation>(OperationStatus.Succeeded,
                EvidenceKind.Simulated, observation);
        }
    }

    private WindowObservation ObservationLocked(WindowIdentity identity, long revision)
    {
        var window = _windows[identity];
        if (identity == _foreground)
            window = window with { State = window.State | WindowState.Foreground };
        return new WindowObservation(window, revision);
    }

    private void LogLocked(WindowIdentity? identity, string effect) =>
        _effects.Add(($"{identity?.Token ?? "stack"}:{effect}",
            clock is { } provider ? TimeSpan.FromTicks(provider.GetTimestamp()) : TimeSpan.Zero));

    private static OperationResult<T> Unavailable<T>(string reason) =>
        new(OperationStatus.Unavailable, EvidenceKind.Simulated, default, reason);

    private sealed class EventSubscription(Action remove) : IDisposable
    {
        private Action? _remove = remove;

        public void Dispose() => Interlocked.Exchange(ref _remove, null)?.Invoke();
    }
}

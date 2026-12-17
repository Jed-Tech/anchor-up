using System.Collections.Immutable;
using EveWindowArranger.Core.Arrangement;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Tests.Arrangement;
using EveWindowArranger.TestSupport;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Core.Tests.Contracts;

public sealed class BatchContractTests
{
    [Fact]
    public async Task MonitorIntentReachesTheEngineWithDefaultsAndSavedExactBounds()
    {
        await RunCase(null);
        await RunCase([M1Fixtures.LeftHalves, M1Fixtures.RightHalves]);

        async Task RunCase(ImmutableArray<MonitorSettings>? saved)
        {
            var clock = new ManualPlacementTime();
            var displays = new ScriptedDisplays(S01, []);
            var windows = new FakeWindows(clock);
            windows.Add(1);
            var resolutions = 0;
            using var engine = new ArrangementEngine(displays, windows, (bindings, snapshot) =>
            {
                resolutions++;
                return M1Fixtures.ResolveExactBounds(bindings, snapshot);
            }, clock);
            var outcome = await clock.Complete(engine.StartAsync(
                new(ArrangeMode.New, new MonitorIntent(saved)), TestContext.Current.CancellationToken));

            Assert.Equal(BatchStatus.Completed, outcome.Status);
            Assert.Equal(1, displays.Reads);
            Assert.Equal(new DesktopRect(0, 0, 1040, 1040, Pixels), Assert.Single(outcome.Windows).Observed);
            // No saved configuration derives defaults without saved-match evidence;
            // a saved intent resolves its bindings exactly once for the snapshot.
            Assert.Equal(saved is null ? 0 : 1, resolutions);
        }
    }

    [Fact]
    public async Task SavedMonitorMissingFromTheSnapshotIsExcludedWithoutBlockingConnectedMonitor()
    {
        var clock = new ManualPlacementTime();
        var displays = new ScriptedDisplays(S06, []);
        var windows = new FakeWindows(clock);
        windows.Add(1);
        using var engine = M1Fixtures.CreateEngine(displays, windows, clock);
        var outcome = await clock.Complete(engine.StartAsync(
            new(ArrangeMode.New, new MonitorIntent([M1Fixtures.LeftHalves, M1Fixtures.RightHalves])),
            TestContext.Current.CancellationToken));

        Assert.Equal(BatchStatus.Completed, outcome.Status);
        var window = Assert.Single(outcome.Windows);
        Assert.Equal(new DesktopRect(0, 0, 1040, 1040, Pixels), window.Intended);
        Assert.Equal(new DesktopRect(0, 0, 1040, 1040, Pixels), window.Observed);
    }

    [Theory]
    [InlineData(ArrangeMode.All)]
    [InlineData(ArrangeMode.New)]
    public async Task BlockedSelectionsDoNotDiscoverWindowsOrReserveSlots(ArrangeMode mode)
    {
        var displays = new ScriptedDisplays(S01, []);
        var windows = new ScriptedWindows(S01, S08Window, S07Unknown);
        using var engine = M1Fixtures.CreateEngine(displays, windows);
        foreach (var invalid in new[] { M1Fixtures.LeftHalves with { WidthPx = 0 },
            M1Fixtures.LeftHalves with { Enabled = false } })
        {
            var result = await engine.StartAsync(new(mode, new MonitorIntent([invalid])), TestContext.Current.CancellationToken);
            Assert.Equal(BatchStatus.Failed, result.Status);
            Assert.NotNull(result.Reason);
            Assert.Empty(engine.ReadState().Assignments);
        }
        Assert.Equal(2, displays.Reads);
        Assert.Equal(0, windows.Reads);
        Assert.Empty(windows.Effects);
    }

    [Fact]
    public void EngineRequiresTheBatchWindowBackend()
    {
        var displays = new ScriptedDisplays(S01, []);
        Assert.Throws<ArgumentException>(() =>
            new ArrangementEngine(displays, new PlainWindows(), M1Fixtures.ResolveExactBounds));
    }

    private sealed class PlainWindows : IWindowBackend
    {
        public Task<OperationResult<ImmutableArray<WindowDescriptor>>> DiscoverAsync(CancellationToken token) =>
            Unavailable<ImmutableArray<WindowDescriptor>>();

        public Task<OperationResult<WindowObservation>> ObserveAsync(WindowIdentity identity,
            WindowOperationContext context, CancellationToken token) => Unavailable<WindowObservation>();

        public Task<OperationResult<WindowConstraints>> GetConstraintsAsync(WindowIdentity identity,
            WindowOperationContext context, CancellationToken token) => Unavailable<WindowConstraints>();

        public Task<OperationResult<WindowObservation>> RestoreAsync(WindowIdentity identity,
            WindowOperationContext context, CancellationToken token) => Unavailable<WindowObservation>();

        public Task<OperationResult<WindowObservation>> MoveAsync(WindowIdentity identity,
            WindowOperationContext context, ResolvedTarget target, CancellationToken token) =>
            Unavailable<WindowObservation>();

        public Task<OperationResult<WindowObservation>> ActivateAsync(WindowIdentity identity,
            WindowOperationContext context, CancellationToken token) => Unavailable<WindowObservation>();

        public IDisposable Subscribe(Action<WindowEvent> onEvent) => new StubSubscription();

        private static Task<OperationResult<T>> Unavailable<T>() => Task.FromResult(
            new OperationResult<T>(OperationStatus.Unavailable, EvidenceKind.Simulated, default(T), "Unavailable."));

        private sealed class StubSubscription : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }

    [Fact]
    public void R2_09_OnlyCommittedLayoutChangesResetReservationsAndGlobalWins()
    {
        var first = new MonitorSettings(new("A", S01.Displays[0].Bounds), true, MonitorPreset.DiagonalTiles, 1200, 800);
        var second = new MonitorSettings(new("B", S01.Displays[1].Bounds), true, MonitorPreset.Full, 1040, 739);
        var settings = new AppSettingsV2([first, second], AppPreferences.Default);
        SessionReset Change(MonitorSettings left, MonitorSettings right) =>
            SessionReset.AfterCommit(settings, settings with { Monitors = [left, right] });

        Assert.Equal(SessionReset.None, SessionReset.AfterCommit(settings,
            settings with { Preferences = settings.Preferences with { DetailedLogging = true } }));
        Assert.Equal(SessionReset.None, Change(first with { MissingSinceUtc = new(2026, 12, 13) }, second));
        var resized = first with { WidthPx = 1300 };
        var local = Change(resized, second);
        Assert.Equal(ResetScope.Local, local.Scope);
        Assert.Equal("A", Assert.Single(local.Bindings));
        var equivalent = Change(resized, second);
        Assert.Equal(local, equivalent);
        Assert.Equal(local.GetHashCode(), equivalent.GetHashCode());
        Assert.NotEqual(local, Change(first, second with { HeightPx = 800 }));
        Assert.Equal(SessionReset.Global, Change(first with { Binding = new("A", S03.Displays[0].Bounds) }, second));
        Assert.Equal(SessionReset.Global, SessionReset.AfterCommit(AppSettingsV2.Default, settings));
        Assert.Equal(SessionReset.Global, SessionReset.AfterCommit(settings, AppSettingsV2.Default));
        var disabled = second with { Enabled = false };
        Assert.Equal(SessionReset.None, SessionReset.AfterCommit(settings with { Monitors = [first, disabled] },
            settings with { Monitors = [disabled with { WidthPx = 1280 }, first] }));
        Assert.Throws<ArgumentNullException>(() => SessionReset.AfterCommit(null!, settings));
        Assert.Throws<ArgumentNullException>(() => SessionReset.AfterCommit(settings, null!));
        Assert.Equal(ResetScope.Local, Change(first with { Preset = MonitorPreset.Corners }, second).Scope);
        Assert.Equal(SessionReset.Global, Change(first with { Preset = MonitorPreset.HalvesTiledLeftRight }, second));
        Assert.Equal(SessionReset.Global, Change(resized, second with { Preset = MonitorPreset.Corners }));
        Assert.Equal(SessionReset.Global, Change(first, second with { Enabled = false }));
        Assert.Equal(SessionReset.Global, Change(second, first));
    }

    [Theory]
    [InlineData(1500)]
    [InlineData(1026)]
    public async Task R2_10_CorrectionRetainsTheRequestedAnchorAndSeparateEvidence(int originalWidth)
    {
        var token = TestContext.Current.CancellationToken;
        var client = S08Window with { VisibleBounds = new(0, 0, originalWidth, 739, Pixels) };
        var settled = new DesktopRect(800, 0, 1026, 739, Pixels);
        var stack = new StackObservation([new(Client, WindowBand.Normal)], Client);
        var displays = new ScriptedDisplays(S01, []) { ReadLimit = 1 };
        var capture = await displays.GetSnapshotAsync(token);
        var script = new ScriptedBatchBackend(capture, client, settled, stack, stack);
        IBatchWindowBackend backend = script;
        ResolvedTarget Frame(int left, int width) => new("right", Left, new(left, 0, width, 739, Pixels), S07Unknown,
            true, new("A", 1), SizingPolicy.Resizable, HorizontalAnchor.Right);
        var intended = Frame(800, 800);
        var adjusted = Frame(574, 1026);
        var resized = await backend.ResizeWithoutActivationOrReorderAsync(capture, Client, intended, token);
        displays.Publish(S06);
        Assert.Equal(settled, resized.Value!.Window.VisibleBounds);
        Assert.Equal(OperationStatus.Stale, (await backend.CorrectPositionAsync(capture, Client, adjusted, intended.Bounds, token)).Status);
        var correction = await backend.CorrectPositionAsync(capture, Client, adjusted, settled, token);
        Assert.Equal(1, displays.Reads);
        Assert.Equal(2, script.Effects);
        Assert.Equal(intended.AnchorX, adjusted.AnchorX);
        var result = new WindowResult(Client, correction.Status, intended.Bounds, correction.Value!.Window.VisibleBounds,
            2, Adjusted: adjusted.Bounds, Evidence: correction.Evidence);
        Assert.Equal(OperationStatus.Succeeded, result.Status);
        Assert.Equal(result.Adjusted, result.Observed);
        Assert.NotEqual(result.Intended, result.Observed);
        Assert.Equal(1600, result.Observed!.Value.X + result.Observed.Value.Width);
        Assert.Null(result.Reason);
    }

    [Fact]
    public async Task R2_10_FreshObservationCanContradictRestackAndFocus()
    {
        var token = TestContext.Current.CancellationToken;
        var original = new StackObservation([new(Client, WindowBand.Normal)], Client);
        var drift = new StackObservation([new(Client, WindowBand.Topmost)], null);
        var script = new ScriptedBatchBackend(S01, S08Window, S08Window.VisibleBounds!.Value, original, drift);
        IBatchWindowBackend backend = script;
        Assert.Equal(OperationStatus.Stale, (await backend.RestackWithinBandsAsync(S01, drift.BottomToTop, token)).Status);
        Assert.Equal(OperationStatus.Succeeded, (await backend.RestackWithinBandsAsync(S01, original.BottomToTop, token)).Status);
        var observed = await backend.ObserveStackAsync(S01, [Client], token);
        Assert.Equal(WindowBand.Topmost, Assert.Single(observed.Value!.BottomToTop).Band);
        Assert.Null(observed.Value.Foreground);
        Assert.Equal(1, script.Effects);
    }
}

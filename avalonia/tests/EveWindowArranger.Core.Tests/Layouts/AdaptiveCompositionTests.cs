using System.Collections.Immutable;
using EveWindowArranger.Core.Arrangement;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;
using EveWindowArranger.Core.Tests.Arrangement;
using EveWindowArranger.TestSupport;
using Xunit;

namespace EveWindowArranger.Core.Tests.Layouts;

public sealed class AdaptiveCompositionTests
{
    private const CoordinateSpace Pixels = CoordinateSpace.WindowsPhysicalPixels;
    private const string Selected = "fixture-primary";
    private const string Other = "fixture-secondary";
    private static readonly DisplayId Primary = new("observed-primary");
    private static readonly DisplayId Secondary = new("observed-secondary");

    // Replay geometry only. The IDs are local aliases, not resolved hardware identities.
    private static readonly DisplaySnapshot Observed = new(1,
        [ObservedDisplay(Primary, 0, true), ObservedDisplay(Secondary, 1920, false)]);
    private static readonly WindowConstraints FittingSize = new(ConstraintState.Known, new(1200, 850, Pixels),
        Primary, Pixels, Observed.Revision, ConstraintEvidenceSource.Measured,
        "Conservative fixture requirement using a successfully measured 1200 × 850 move.");
    private static readonly WindowConstraints UnknownSize = new(ConstraintState.Unknown, null,
        Secondary, Pixels, Observed.Revision, ConstraintEvidenceSource.Unavailable,
        "No synthetic sizing evidence was recorded on this display.");
    private static readonly MonitorMatchResult SelectedMatch = new(Selected, MonitorMatchStatus.Resolved, [Primary]);
    private static readonly MonitorMatchResult OtherMatch = new(Other, MonitorMatchStatus.Resolved, [Secondary]);
    private static readonly LayoutPosition TopLeft = new("top-left", Selected, new(0, 0, .5, .5));
    private static readonly LayoutPosition BottomRight = new("bottom-right", Selected, new(.5, .5, .5, .5));
    private static readonly LayoutPosition OtherFull = new("other-full", Other, new(0, 0, 1, 1));

    [Fact]
    public async Task FittingTargetReplaysTheRecordedPrimaryFixtureRectangle()
    {
        var recorded = new DesktopRect(10, 10, 1200, 850, Pixels);
        var slot = new LayoutPosition("recorded", Selected, new(10d / 1920, 10d / 1080, .625, 850d / 1080));
        var request = Request(Observed, [slot], [SelectedMatch, OtherMatch], [FittingSize]);
        var resolution = new AdaptiveLayoutResolver().Resolve(request);
        Assert.Equal(LayoutStatus.Ready, resolution.Status);
        Assert.Empty(resolution.Findings);
        Assert.Equal(recorded, Assert.Single(resolution.Targets).Bounds);

        var first = FixtureWindow("first", 1);
        var windows = new ReplayWindows([(first, recorded)]);
        var result = await ArrangeAsync(request, windows);

        Assert.Equal(BatchStatus.Completed, result.Status);
        Assert.Equal(EvidenceKind.Simulated, result.Evidence);
        var move = Assert.Single(windows.Moves);
        Assert.Equal(first.Identity, move.Identity);
        Assert.Equal(Primary, move.Target.Display);
        Assert.Same(FittingSize, move.Target.Constraints);
        Assert.False(move.Target.PermitsOverlap);
        Assert.Equal(recorded, Assert.Single(result.Windows).Observed);
    }

    [Fact]
    public async Task PermittedOverlapDispatchesBothAdaptiveTargetsInPositionOrder()
    {
        DesktopRect[] expected = [new(0, 0, 1200, 850, Pixels), new(720, 230, 1200, 850, Pixels)];
        var request = Request(Observed, [TopLeft, BottomRight], [SelectedMatch], [FittingSize], OverlapPolicy.Allow);
        var resolution = new AdaptiveLayoutResolver().Resolve(request);
        Assert.Equal(LayoutStatus.Ready, resolution.Status);
        Assert.Equal(new[] { TopLeft.Id, BottomRight.Id }, resolution.Findings.Select(finding => finding.PositionId));
        Assert.All(resolution.Findings, finding => Assert.Equal(FitFindingKind.Overlap, finding.Kind));

        var first = FixtureWindow("first", 1);
        var second = FixtureWindow("second", 2);
        var windows = new ReplayWindows([(second, expected[1]), (first, expected[0])]);
        var result = await ArrangeAsync(request, windows);

        Assert.Equal(BatchStatus.Completed, result.Status);
        Assert.Equal(EvidenceKind.Simulated, result.Evidence);
        Assert.Equal(new[] { first.Identity, second.Identity }, windows.Moves.Select(move => move.Identity));
        Assert.Equal(new[] { TopLeft.Id, BottomRight.Id }, windows.Moves.Select(move => move.Target.PositionId));
        Assert.All(windows.Moves, move =>
        {
            Assert.True(move.Target.PermitsOverlap);
            Assert.Equal(Observed.Revision, move.Target.SnapshotRevision);
            Assert.True(Observed.RequireDisplay(Primary).WorkArea.Contains(move.Target.Bounds));
        });
        Assert.Equal(expected, windows.Moves.Select(move => move.Target.Bounds));
        Assert.Equal(expected, result.Windows.Select(window => window.Observed!.Value));
    }

    [Fact]
    public async Task DisallowedOverlapBlocksDispatchEvenWithPreviewCandidates()
    {
        var request = Request(Observed, [TopLeft, BottomRight], [SelectedMatch], [FittingSize]);
        var resolution = new AdaptiveLayoutResolver().Resolve(request);

        Assert.Equal(LayoutStatus.Invalid, resolution.Status);
        Assert.Equal(2, resolution.Targets.Length);
        Assert.All(resolution.Findings, finding => Assert.Equal(FitFindingKind.Overlap, finding.Kind));
        await AssertBlockedAsync(request, Observed, resolution.Findings[0].Reason);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UnavailableSizingBlocksDispatchOfAnOtherwiseReadyPosition(bool explicitlyUnknown)
    {
        var request = Request(Observed, [TopLeft, OtherFull], [SelectedMatch, OtherMatch],
            explicitlyUnknown ? [FittingSize, UnknownSize] : [FittingSize],
            OverlapPolicy.Allow);
        var resolution = new AdaptiveLayoutResolver().Resolve(request);

        Assert.Equal(LayoutStatus.NeedsInformation, resolution.Status);
        Assert.Equal(TopLeft.Id, Assert.Single(resolution.Targets).PositionId);
        var finding = Assert.Single(resolution.Findings, finding => finding.Kind == FitFindingKind.UnknownConstraint);
        Assert.Equal(OtherFull.Id, finding.PositionId);
        await AssertBlockedAsync(request, Observed, finding.Reason);
    }

    [Theory]
    [InlineData(MonitorMatchStatus.Missing, FitFindingKind.MissingMonitor)]
    [InlineData(MonitorMatchStatus.Ambiguous, FitFindingKind.AmbiguousMonitor)]
    public async Task UnresolvedMonitorBlocksDispatch(MonitorMatchStatus matchStatus, FitFindingKind findingKind)
    {
        var missing = matchStatus == MonitorMatchStatus.Missing;
        var snapshot = missing ? new DisplaySnapshot(2, [Observed.RequireDisplay(Secondary)]) : Observed;
        var request = Request(snapshot, [TopLeft],
            [new(Selected, matchStatus, missing ? [] : [Primary, Secondary])], []);
        var resolution = new AdaptiveLayoutResolver().Resolve(request);

        Assert.Equal(LayoutStatus.NeedsInformation, resolution.Status);
        Assert.Empty(resolution.Targets);
        var finding = Assert.Single(resolution.Findings);
        Assert.Equal(findingKind, finding.Kind);
        await AssertBlockedAsync(request, snapshot, finding.Reason);
    }

    [Fact]
    public async Task NewDisplayRevisionBlocksAnOtherwiseReadyRequest()
    {
        var request = Request(Observed, [TopLeft], [SelectedMatch], [FittingSize], OverlapPolicy.Allow);
        Assert.Equal(LayoutStatus.Ready, new AdaptiveLayoutResolver().Resolve(request).Status);

        var changed = new DisplaySnapshot(Observed.Revision + 1, Observed.Displays);
        await AssertBlockedAsync(request, changed, "The requested topology revision is stale.");
    }

    private static async Task<BatchOutcome> ArrangeAsync(LayoutRequest request, IWindowBackend windows)
    {
        var clock = new ManualPlacementTime();
        using var engine = new ArrangementEngine(new ScriptedDisplays(Observed, []), windows,
            new AdaptiveLayoutResolver(), clock);
        return await clock.Complete(engine.StartAsync(new(ArrangeMode.All, request.ExplicitIntent()), TestContext.Current.CancellationToken));
    }

    private static async Task AssertBlockedAsync(LayoutRequest request, DisplaySnapshot current, string reason)
    {
        var windows = new ScriptedWindows(current, FixtureWindow("first", 1), FittingSize);
        var displays = new ScriptedDisplays(current, []);
        using var engine = new ArrangementEngine(displays, windows, new AdaptiveLayoutResolver());
        foreach (var mode in new[] { ArrangeMode.All, ArrangeMode.New })
        {
            var result = await engine.StartAsync(new(mode, request.ExplicitIntent()), TestContext.Current.CancellationToken);

            Assert.Equal(BatchStatus.Failed, result.Status);
            Assert.Equal(reason, result.Reason);
            Assert.Empty(result.Windows);
            Assert.Empty(engine.ReadState().Assignments);
            Assert.Equal(0, windows.Reads);
            Assert.Equal(0, windows.Operations);
        }
        Assert.Equal(2, displays.Reads);
    }

    private static LayoutRequest Request(DisplaySnapshot snapshot, ImmutableArray<LayoutPosition> positions,
        ImmutableArray<MonitorMatchResult> matches, ImmutableArray<WindowConstraints> constraints,
        OverlapPolicy overlap = OverlapPolicy.Disallow) =>
        new(new("adaptive-fixture", ImmutableDictionary<string, double>.Empty, positions, OverflowPolicy.ReportCapacity, overlap),
            snapshot, matches, constraints);

    private static DisplayDescriptor ObservedDisplay(DisplayId id, int x, bool primary)
    {
        var area = new DesktopRect(x, 0, 1920, 1080, Pixels);
        return new(id, new(), area, area, new(1920, 1080), 1, primary);
    }

    private static WindowDescriptor FixtureWindow(string id, int startOrder) => new(new(id),
        DateTimeOffset.UnixEpoch.AddSeconds(startOrder), new(147, 160, 1102, 832, Pixels), WindowState.Normal,
        WindowCapabilities.Observe | WindowCapabilities.Move | WindowCapabilities.Activate, WindowReadiness.Ready);

    private sealed class ReplayWindows(ImmutableArray<(WindowDescriptor Window, DesktopRect SettledBounds)> frames)
        : IWindowBackend
    {
        private WindowIdentity? _foreground;
        public List<(WindowIdentity Identity, ResolvedTarget Target)> Moves { get; } = [];

        public Task<OperationResult<ImmutableArray<WindowDescriptor>>> DiscoverAsync(CancellationToken token) =>
            Succeeded(frames.Select(frame => frame.Window).ToImmutableArray(), token);

        public Task<OperationResult<WindowObservation>> MoveAsync(WindowIdentity window, WindowOperationContext context, ResolvedTarget target,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Moves.Add((window, target));
            return ObserveAsync(window, context, token);
        }

        public Task<OperationResult<WindowObservation>> ActivateAsync(WindowIdentity window, WindowOperationContext context,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            _foreground = window;
            return ObserveAsync(window, context, token);
        }

        public Task<OperationResult<WindowObservation>> ObserveAsync(WindowIdentity window, WindowOperationContext context,
            CancellationToken token)
        {
            var frame = frames.Single(frame => frame.Window.Identity == window);
            var observed = frame.Window with
            {
                VisibleBounds = Moves.Any(move => move.Identity == window) ? frame.SettledBounds : frame.Window.VisibleBounds,
                State = _foreground == window ? WindowState.Foreground : WindowState.Normal
            };
            return Succeeded(new WindowObservation(observed, Observed.Revision), token);
        }

        public Task<OperationResult<WindowConstraints>> GetConstraintsAsync(WindowIdentity window,
            WindowOperationContext context, CancellationToken token) =>
            throw new InvalidOperationException("The layout request supplies fixture sizing evidence.");

        public Task<OperationResult<WindowObservation>> RestoreAsync(WindowIdentity window, WindowOperationContext context,
            CancellationToken token) => throw new InvalidOperationException("The fixture windows are in their normal state.");

        public IDisposable Subscribe(Action<WindowEvent> onEvent) =>
            new CancellationTokenRegistration();

        private static Task<OperationResult<T>> Succeeded<T>(T value, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(new OperationResult<T>(OperationStatus.Succeeded, EvidenceKind.Simulated, value));
        }
    }
}

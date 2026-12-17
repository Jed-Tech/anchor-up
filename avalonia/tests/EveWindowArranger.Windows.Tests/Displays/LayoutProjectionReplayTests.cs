using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;
using EveWindowArranger.Windows.Displays;
using Xunit;

namespace EveWindowArranger.Windows.Tests.Displays;

public sealed class LayoutProjectionReplayTests
{
    private static readonly WindowsMonitorBindingResolver Resolver = new();

    private static DesktopRect Rect(int x, int y, int width, int height) =>
        new(x, y, width, height, CoordinateSpace.WindowsPhysicalPixels);

    // Portrait A is Full on its 1080x1872 work area (work height, not the 1920 bounds height).
    private static readonly DesktopRect PortraitFullFrame = Rect(-1080, 0, 1080, 1872);

    // B is VerticalTiles with saved height 800: travel over the 1080 work height is 280.
    private static DesktopRect[] VerticalFrames1080() =>
        [Rect(0, 0, 1920, 800), Rect(0, 93, 1920, 800), Rect(0, 187, 1920, 800), Rect(0, 280, 1920, 800)];

    // The same B after a taskbar reserves 40 px: work height 1040, travel 240.
    private static DesktopRect[] VerticalFrames1040() =>
        [Rect(0, 0, 1920, 800), Rect(0, 80, 1920, 800), Rect(0, 160, 1920, 800), Rect(0, 240, 1920, 800)];

    private static DesktopRect[] CornersC() =>
    [
        Rect(1920, 0, 1040, 739), Rect(2800, 0, 1040, 739),
        Rect(1920, 341, 1040, 739), Rect(2800, 341, 1040, 739)
    ];

    private static ImmutableArray<MonitorSettings> MixedSettings(bool aEnabled = true, bool bEnabled = true,
        bool cEnabled = true) =>
    [
        new(DownstreamDisplayFixtures.BindingA, aEnabled, MonitorPreset.Full, 1040, 739),
        new(DownstreamDisplayFixtures.BindingB, bEnabled, MonitorPreset.VerticalTiles, 1040, 800),
        new(DownstreamDisplayFixtures.BindingC, cEnabled, MonitorPreset.Corners, 1040, 739)
    ];

    private static MonitorSelection Select(DisplaySnapshot snapshot, ImmutableArray<MonitorSettings> settings)
    {
        var bindings = settings.Select(setting => setting.Binding).ToImmutableArray();
        var matches = Resolver.ResolveSaved(bindings, snapshot);
        for (var index = 0; index < matches.Length; index++)
            matches[index].ValidateFor(bindings[index], snapshot);
        var selection = MonitorSelection.Select(snapshot, settings, matches);
        Assert.Same(snapshot, selection.Snapshot);
        return selection;
    }

    private static LayoutResolution AssertReady(DisplaySnapshot snapshot, MonitorSelection selection,
        DesktopRect[] expectedFrames)
    {
        Assert.Equal(SelectionStatus.Ready, selection.Status);
        var (resolution, outlines) = LayoutProjection.Preview(selection);
        Assert.Equal(LayoutStatus.Ready, resolution.Status);
        Assert.Empty(resolution.Findings);
        Assert.Equal(snapshot.Revision, resolution.SnapshotRevision);
        Assert.Equal(expectedFrames, resolution.Targets.Select(target => target.Bounds).ToArray());
        Assert.Equal(expectedFrames, outlines.ToArray());
        Assert.Equal(LayoutStatus.Ready, LayoutProjection.Resolve(selection).Status);
        Assert.All(resolution.Targets, target =>
        {
            Assert.True(target.Fits(snapshot));
            Assert.Equal(snapshot.Revision, target.SnapshotRevision);
            Assert.Equal(SizingPolicy.Resizable, target.Policy);
            Assert.Equal(ConstraintState.Unknown, target.Constraints.State);
        });
        return resolution;
    }

    private static DisplayId DisplayIdFor(DisplaySnapshot snapshot, DesktopRect bounds) =>
        Assert.Single(snapshot.Displays, display => display.Bounds == bounds).Id;

    [Fact]
    public async Task MixedPresetsReplayTaskbarMissingAndReturnThroughProjection()
    {
        var observations = DownstreamDisplayFixtures.InitialReplay();
        var source = new WindowsDisplaySource(_ => observations);
        var token = TestContext.Current.CancellationToken;
        var settings = MixedSettings();

        var initial = await source.GetSnapshotAsync(token);
        Assert.Equal(1, initial.Revision);
        var initialBId = DisplayIdFor(initial, DownstreamDisplayFixtures.ExpectedB.Bounds);
        var initialResolution = AssertReady(initial, Select(initial, settings),
            [PortraitFullFrame, .. VerticalFrames1080(), .. CornersC()]);
        Assert.Equal(initialBId, initialResolution.Targets[1].Display);
        Assert.Equal("B:0", initialResolution.Targets[1].PositionId);

        observations = DownstreamDisplayFixtures.TaskbarOnlyReplay();
        var withTaskbar = await source.GetSnapshotAsync(token);
        Assert.Equal(2, withTaskbar.Revision);
        Assert.Equal(initialBId, DisplayIdFor(withTaskbar, DownstreamDisplayFixtures.ExpectedB.Bounds));
        // Exact-bounds matching survives the work-area-only change; frames now use the 1040 work height.
        AssertReady(withTaskbar, Select(withTaskbar, settings),
            [PortraitFullFrame, .. VerticalFrames1040(), .. CornersC()]);

        observations = DownstreamDisplayFixtures.MissingBReplay();
        var missingB = await source.GetSnapshotAsync(token);
        Assert.Equal(3, missingB.Revision);
        var missingResolution = AssertReady(missingB, Select(missingB, settings),
            [PortraitFullFrame, .. CornersC()]);
        Assert.DoesNotContain(missingResolution.Targets, target => target.Slot.BindingId == "B");

        observations = DownstreamDisplayFixtures.ReturnedBReplay();
        var returned = await source.GetSnapshotAsync(token);
        Assert.Equal(4, returned.Revision);
        var returnedBId = DisplayIdFor(returned, DownstreamDisplayFixtures.ExpectedB.Bounds);
        Assert.NotEqual(initialBId, returnedBId);
        var returnedResolution = AssertReady(returned, Select(returned, settings),
            [PortraitFullFrame, .. VerticalFrames1040(), .. CornersC()]);
        Assert.Equal(returnedBId, returnedResolution.Targets[1].Display);
        Assert.All(returnedResolution.Targets, target => Assert.Equal(4, target.SnapshotRevision));
    }

    [Fact]
    public async Task PriorityOrderAndMixedPresetsPlaceSlotsPerMonitorInSettingsOrder()
    {
        var source = new WindowsDisplaySource(_ => DownstreamDisplayFixtures.InitialReplay());
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
        ImmutableArray<MonitorSettings> settings =
        [
            new(DownstreamDisplayFixtures.BindingC, true, MonitorPreset.DiagonalTiles, 1200, 800, 2),
            new(DownstreamDisplayFixtures.BindingB, true, MonitorPreset.HalvesLeftRight, 800, 739),
            new(DownstreamDisplayFixtures.BindingA, true, MonitorPreset.HorizontalTiles, 1000, 739, 5)
        ];

        var selection = Select(snapshot, settings);
        Assert.Equal(new[] { "C", "B", "A" }, selection.Monitors.Select(monitor => monitor.Binding.Id).ToArray());
        var resolution = AssertReady(snapshot, selection,
        [
            Rect(1920, 0, 1200, 800), Rect(2640, 280, 1200, 800),
            Rect(0, 0, 800, 1080), Rect(1120, 0, 800, 1080),
            Rect(-1080, 0, 1000, 1872), Rect(-1060, 0, 1000, 1872), Rect(-1040, 0, 1000, 1872),
            Rect(-1020, 0, 1000, 1872), Rect(-1000, 0, 1000, 1872)
        ]);
        Assert.Equal(new[] { "C", "C", "B", "B", "A", "A", "A", "A", "A" },
            resolution.Targets.Select(target => target.Slot.BindingId).ToArray());
        Assert.Equal(new[] { "C:0", "C:1", "B:0", "B:1", "A:0", "A:1", "A:2", "A:3", "A:4" },
            resolution.Targets.Select(target => target.PositionId).ToArray());
    }

    [Fact]
    public async Task AmbiguousPortraitBlocksProjectionUntilItsBindingIsDisabled()
    {
        var source = new WindowsDisplaySource(_ => DownstreamDisplayFixtures.AmbiguousReplay());
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.Equal(1, snapshot.Revision);

        var selection = Select(snapshot, MixedSettings());
        Assert.Equal(SelectionStatus.NeedsInformation, selection.Status);
        var resolution = LayoutProjection.Resolve(selection);
        Assert.Equal(LayoutStatus.NeedsInformation, resolution.Status);
        Assert.Empty(resolution.Targets);
        var finding = Assert.Single(resolution.Findings);
        Assert.Equal(FitFindingKind.AmbiguousMonitor, finding.Kind);
        Assert.Equal("A", finding.BindingId);
        var (_, outlines) = LayoutProjection.Preview(selection);
        Assert.Empty(outlines);

        var usable = Select(snapshot, MixedSettings(aEnabled: false));
        AssertReady(snapshot, usable, [.. VerticalFrames1080(), .. CornersC()]);
    }

    [Fact]
    public async Task UnavailableRightBlocksProjectionUntilItsBindingIsDisabled()
    {
        var source = new WindowsDisplaySource(_ => DownstreamDisplayFixtures.UnavailableReplay());
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.Equal(1, snapshot.Revision);

        var selection = Select(snapshot, MixedSettings());
        Assert.Equal(SelectionStatus.NeedsInformation, selection.Status);
        var resolution = LayoutProjection.Resolve(selection);
        Assert.Equal(LayoutStatus.NeedsInformation, resolution.Status);
        Assert.Empty(resolution.Targets);
        var finding = Assert.Single(resolution.Findings);
        Assert.Equal(FitFindingKind.UnavailableMonitor, finding.Kind);
        Assert.Equal("C", finding.BindingId);
        var (_, outlines) = LayoutProjection.Preview(selection);
        Assert.Empty(outlines);

        var usable = Select(snapshot, MixedSettings(cEnabled: false));
        AssertReady(snapshot, usable, [PortraitFullFrame, .. VerticalFrames1080()]);
    }

    [Fact]
    public void NonWindowsSnapshotResolvesSelectionButProjectionBlocksWithoutTargets()
    {
        var bounds = new DesktopRect(0, 0, 1440, 900, CoordinateSpace.MacDesktopPoints);
        var snapshot = new DisplaySnapshot(9,
            [new(new("mac-only"), new MonitorIdentityEvidence(), bounds, bounds, new(1440, 900), 2, true)]);
        var binding = new MonitorBinding("MacA", bounds);
        ImmutableArray<MonitorSettings> settings =
            [new(binding, true, MonitorPreset.Corners, 1040, 739)];

        var selection = Select(snapshot, settings);
        Assert.Equal(SelectionStatus.Ready, selection.Status);

        var resolution = LayoutProjection.Resolve(selection);
        Assert.Equal(LayoutStatus.Invalid, resolution.Status);
        Assert.Equal(9, resolution.SnapshotRevision);
        Assert.Empty(resolution.Targets);
        var finding = Assert.Single(resolution.Findings);
        Assert.Equal(FitFindingKind.CannotFit, finding.Kind);
        Assert.Equal("MacA", finding.BindingId);

        var (previewResolution, outlines) = LayoutProjection.Preview(selection);
        Assert.Equal(LayoutStatus.Invalid, previewResolution.Status);
        Assert.Empty(previewResolution.Targets);
        Assert.Empty(outlines);
    }
}

using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;
using EveWindowArranger.TestSupport;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Core.Tests;

public sealed class LayoutProjectionTests
{
    private static DesktopRect Rect(int x, int y, int width, int height) => new(x, y, width, height, Pixels);

    private static DesktopRect MacRect(int x, int y, int width, int height) =>
        new(x, y, width, height, CoordinateSpace.MacDesktopPoints);

    private static DisplaySnapshot Snapshot(DesktopRect bounds, DesktopRect? work = null, long revision = 1) =>
        new(revision, [new(Left, new(), bounds, work ?? bounds, new((int)bounds.Width, (int)bounds.Height), 1, true)]);

    private static MonitorSelection SelectSingle(DesktopRect bounds, MonitorPreset preset, int width, int height,
        int count, DesktopRect? work = null, long revision = 1)
    {
        var snapshot = Snapshot(bounds, work, revision);
        return MonitorSelection.Select(snapshot, [new(new("A", bounds), true, preset, width, height, count)],
            [new("A", MonitorMatchStatus.Resolved, [Left])]);
    }

    public static IEnumerable<object[]> SizingData() =>
        GeometryVectors.SizingVectors.Select(vector => new object[] { vector });

    public static IEnumerable<object[]> SlotData() =>
        GeometryVectors.SlotVectors.Select(vector => new object[] { vector });

    public static IEnumerable<object[]> InvalidSizeData() => GeometryVectors.InvalidInputVectors
        .Where(vector => vector.Reason is not (GeometryInvalidReason.ZeroCount or GeometryInvalidReason.CountAboveSixteen))
        .Select(vector => new object[] { vector });

    [Theory]
    [InlineData(MonitorPreset.Full, 1920, 1080)]
    [InlineData(MonitorPreset.HalvesUpDown, 1920, 739)]
    [InlineData(MonitorPreset.HalvesLeftRight, 1040, 1080)]
    [InlineData(MonitorPreset.Corners, 1040, 739)]
    [InlineData(MonitorPreset.HorizontalTiles, 1536, 1080)]
    [InlineData(MonitorPreset.VerticalTiles, 1920, 864)]
    [InlineData(MonitorPreset.DiagonalTiles, 1536, 864)]
    [InlineData(MonitorPreset.HalvesTiledLeftRight, 1040, 864)]
    public void NaturalSizeAt1920x1080MatchesSpecExamples(MonitorPreset preset, int expectedWidth, int expectedHeight)
    {
        var size = LayoutProjection.Size(preset, 1920, 1080);
        Assert.Equal(expectedWidth, size.Width);
        Assert.Equal(expectedHeight, size.Height);
        var explicitNulls = LayoutProjection.Size(preset, 1920, 1080, null, null);
        Assert.Equal(size.Width, explicitNulls.Width);
        Assert.Equal(size.Height, explicitNulls.Height);
    }

    [Theory]
    [MemberData(nameof(SizingData))]
    public void SizeMatchesIndependentSizingVectors(GeometrySizingVector vector)
    {
        var widthAxis = vector.Axis == GeometryAxis.Width;
        var usableWidth = widthAxis ? vector.UsableExtentPx : 1920;
        var usableHeight = widthAxis ? 1080 : vector.UsableExtentPx;
        int? requestedWidth = null;
        int? requestedHeight = null;
        if (vector.Mode != GeometrySizingMode.NaturalRequest)
        {
            if (widthAxis)
                requestedWidth = vector.RequestPx;
            else
                requestedHeight = vector.RequestPx;
        }

        var size = LayoutProjection.Size(vector.Preset, usableWidth, usableHeight, requestedWidth, requestedHeight);
        var actual = widthAxis ? size.Width : size.Height;
        Assert.True(actual == vector.ExpectedEffectivePx,
            $"{vector.Id}: expected {vector.ExpectedEffectivePx}, got {actual}. {vector.Calculation}");
        if (vector.ExpectedUpperLimitPx is { } limit)
        {
            Assert.InRange(actual, vector.AxisFloorPx, limit);
            Assert.Equal(Math.Max(vector.AxisFloorPx, vector.UsableExtentPx - 10), limit);
        }
        else
        {
            Assert.Equal(Math.Max(vector.UsableExtentPx, vector.AxisFloorPx), actual);
        }

        if (vector.Mode == GeometrySizingMode.NaturalRequest && vector.ExpectedNaturalRequestPx is { } natural)
        {
            var upper = Math.Max(vector.AxisFloorPx, vector.UsableExtentPx - 10);
            Assert.Equal(Math.Clamp(natural, vector.AxisFloorPx, upper), actual);
        }

        if (vector.Mode == GeometrySizingMode.FixedUsesUsableExtent)
        {
            var withoutRequest = LayoutProjection.Size(vector.Preset, usableWidth, usableHeight);
            Assert.Equal(actual, widthAxis ? withoutRequest.Width : withoutRequest.Height);
        }
    }

    [Fact]
    public void ExplicitSizeClampsToFloorAndEffectiveMaximumAndIgnoresFixedAxes()
    {
        var belowPreferred = LayoutProjection.Size(MonitorPreset.Corners, 1920, 1080, 800, 600);
        Assert.Equal(800, belowPreferred.Width);
        Assert.Equal(600, belowPreferred.Height);

        var raisedToFloor = LayoutProjection.Size(MonitorPreset.Corners, 1920, 1080, 100, 100);
        Assert.Equal(640, raisedToFloor.Width);
        Assert.Equal(480, raisedToFloor.Height);

        var reducedToMaximum = LayoutProjection.Size(MonitorPreset.Corners, 1920, 1080, 3000, 2000);
        Assert.Equal(1910, reducedToMaximum.Width);
        Assert.Equal(1070, reducedToMaximum.Height);

        var fixedHeightIgnoresRequest = LayoutProjection.Size(MonitorPreset.HalvesLeftRight, 1920, 1080, 800, 600);
        Assert.Equal(800, fixedHeightIgnoresRequest.Width);
        Assert.Equal(1080, fixedHeightIgnoresRequest.Height);

        var fullIgnoresBothRequests = LayoutProjection.Size(MonitorPreset.Full, 1920, 1080, 800, 600);
        Assert.Equal(1920, fullIgnoresBothRequests.Width);
        Assert.Equal(1080, fullIgnoresBothRequests.Height);

        var widthOnly = LayoutProjection.Size(MonitorPreset.HalvesLeftRight, 2030, 1080, 800, null);
        Assert.Equal(800, widthOnly.Width);
        Assert.Equal(1080, widthOnly.Height);

        var naturalWidthOnly = LayoutProjection.Size(MonitorPreset.HalvesLeftRight, 2020, 1080, null, 600);
        Assert.Equal(1061, naturalWidthOnly.Width);
        Assert.Equal(1080, naturalWidthOnly.Height);

        var tiny = LayoutProjection.Size(MonitorPreset.Full, 1, 1);
        Assert.Equal(640, tiny.Width);
        Assert.Equal(480, tiny.Height);

        var tinyFixed = LayoutProjection.Size(MonitorPreset.Full, 630, 470, 1040, 739);
        Assert.Equal(640, tinyFixed.Width);
        Assert.Equal(480, tinyFixed.Height);
    }

    [Theory]
    [MemberData(nameof(InvalidSizeData))]
    public void SizeRejectsInvalidVectorsBeforeFloors(GeometryInvalidInputVector vector)
    {
        Assert.ThrowsAny<ArgumentException>(() => LayoutProjection.Size(vector.Preset, vector.UsableWidthPx,
            vector.UsableHeightPx, vector.RequestedWidthPx, vector.RequestedHeightPx));
    }

    [Fact]
    public void SizeRejectsUndefinedPresetNonPositiveExtentsAndRequests()
    {
        Assert.ThrowsAny<ArgumentException>(() => LayoutProjection.Size((MonitorPreset)0, 1920, 1080));
        Assert.ThrowsAny<ArgumentException>(() => LayoutProjection.Size((MonitorPreset)9, 1920, 1080));
        Assert.ThrowsAny<ArgumentException>(() => LayoutProjection.Size(MonitorPreset.Full, 0, 1080));
        Assert.ThrowsAny<ArgumentException>(() => LayoutProjection.Size(MonitorPreset.Full, 1920, 0));
        Assert.ThrowsAny<ArgumentException>(() => LayoutProjection.Size(MonitorPreset.Full, -1920, 1080));
        Assert.ThrowsAny<ArgumentException>(() => LayoutProjection.Size(MonitorPreset.Full, 1920, -1));
        Assert.ThrowsAny<ArgumentException>(() => LayoutProjection.Size(MonitorPreset.Corners, 1920, 1080, 0, 739));
        Assert.ThrowsAny<ArgumentException>(() => LayoutProjection.Size(MonitorPreset.Corners, 1920, 1080, 1040, 0));
        Assert.ThrowsAny<ArgumentException>(() => LayoutProjection.Size(MonitorPreset.Corners, 1920, 1080, -800, 739));
        Assert.ThrowsAny<ArgumentException>(() => LayoutProjection.Size(MonitorPreset.Corners, 1920, 1080, 1040, -1));
        // Hidden axes retain their saved value but are still validated as positive dimensions.
        Assert.ThrowsAny<ArgumentException>(() => LayoutProjection.Size(MonitorPreset.Full, 1920, 1080, 0, 739));
        Assert.ThrowsAny<ArgumentException>(() => LayoutProjection.Size(MonitorPreset.HalvesLeftRight, 1920, 1080, 1040, 0));
    }

    [Theory]
    [MemberData(nameof(SlotData))]
    public void ResolveMatchesIndependentSlotVectors(GeometrySlotVector vector)
    {
        var selection = SelectSingle(vector.WorkArea, vector.Preset, vector.RequestedWidthPx, vector.RequestedHeightPx,
            vector.Count);
        Assert.Equal(SelectionStatus.Ready, selection.Status);
        Assert.Equal(vector.ExpectedSlots.Length, Assert.Single(selection.Monitors).Capacity);

        var resolution = LayoutProjection.Resolve(selection);
        var expectedStatus = vector.ExpectedAllAnchorsVisible ? LayoutStatus.Ready : LayoutStatus.Invalid;
        Assert.Equal(expectedStatus, resolution.Status);
        Assert.Equal(selection.Snapshot.Revision, resolution.SnapshotRevision);

        var (previewResolution, outlines) = LayoutProjection.Preview(selection);
        Assert.Equal(resolution.Status, previewResolution.Status);
        Assert.Equal(vector.ExpectedSlots.Select(slot => slot.Frame).ToArray(), outlines.ToArray());

        if (!vector.ExpectedAllAnchorsVisible)
        {
            Assert.Empty(resolution.Targets);
            var finding = Assert.Single(resolution.Findings);
            Assert.Equal(FitFindingKind.CannotFit, finding.Kind);
            Assert.Equal("A", finding.BindingId);
            Assert.Equal(vector.ExpectedSlots.Single(slot => !slot.AnchorVisibleInclusive).SlotIndex, finding.SlotIndex);
            return;
        }

        Assert.Empty(resolution.Findings);
        Assert.Equal(vector.ExpectedSlots.Length, resolution.Targets.Length);
        foreach (var (slot, target) in vector.ExpectedSlots.Zip(resolution.Targets))
        {
            Assert.Equal($"A:{slot.SlotIndex}", target.PositionId);
            Assert.Equal("A", target.Slot.BindingId);
            Assert.Equal(slot.SlotIndex, target.Slot.Index);
            Assert.Equal(Left, target.Display);
            Assert.Equal(slot.Frame, target.Bounds);
            Assert.Equal(vector.ExpectedWidthPx, target.Bounds.Width);
            Assert.Equal(vector.ExpectedHeightPx, target.Bounds.Height);
            Assert.Equal(slot.HorizontalAnchor, target.Horizontal);
            Assert.Equal(slot.VerticalAnchor, target.Vertical);
            Assert.Equal(slot.AnchorX, target.AnchorX);
            Assert.Equal(slot.AnchorY, target.AnchorY);
            Assert.Equal(slot.AnchorVisibleInclusive, target.Fits(selection.Snapshot));
            Assert.Equal(SizingPolicy.Resizable, target.Policy);
            Assert.True(target.PermitsOverlap);
            Assert.Equal(ConstraintState.Unknown, target.Constraints.State);
            Assert.Null(target.Constraints.Minimum);
            Assert.Equal(Left, target.Constraints.Display);
            Assert.Equal(Pixels, target.Constraints.Space);
            Assert.Equal(selection.Snapshot.Revision, target.Constraints.Revision);
            Assert.Equal(ConstraintEvidenceSource.Unavailable, target.Constraints.Source);
        }

        Assert.Equal(resolution.Targets.Length, resolution.Targets.Select(target => target.PositionId).Distinct().Count());
        Assert.Equal(resolution.Targets.Select(target => target.Bounds).ToArray(), outlines.ToArray());
        Assert.All(resolution.Targets, target => Assert.Equal(resolution.Targets[0].Constraints, target.Constraints));
    }

    [Fact]
    public void ConfiguredCountsOneFourAndSixteenDriveSpacingNotSize()
    {
        foreach (var (count, expectedLastX) in new[] { (1, 0), (4, 720), (16, 720) })
        {
            var selection = SelectSingle(Rect(0, 0, 1920, 1080), MonitorPreset.HorizontalTiles, 1200, 739, count);
            var resolution = LayoutProjection.Resolve(selection);
            Assert.Equal(LayoutStatus.Ready, resolution.Status);
            Assert.Equal(count, resolution.Targets.Length);
            Assert.All(resolution.Targets, target =>
            {
                Assert.Equal(1200, target.Bounds.Width);
                Assert.Equal(1080, target.Bounds.Height);
            });
            Assert.Equal(expectedLastX, resolution.Targets[resolution.Targets.Length - 1].Bounds.X);
        }

        foreach (var (count, expectedCapacity, expectedLastY) in new[] { (1, 2, 0), (4, 8, 280), (16, 32, 280) })
        {
            var selection = SelectSingle(Rect(0, 0, 1920, 1080), MonitorPreset.HalvesTiledLeftRight, 1040, 800, count);
            var resolution = LayoutProjection.Resolve(selection);
            Assert.Equal(LayoutStatus.Ready, resolution.Status);
            Assert.Equal(expectedCapacity, Assert.Single(selection.Monitors).Capacity);
            Assert.Equal(expectedCapacity, resolution.Targets.Length);
            Assert.All(resolution.Targets, target =>
            {
                Assert.Equal(1040, target.Bounds.Width);
                Assert.Equal(800, target.Bounds.Height);
            });
            var last = resolution.Targets[resolution.Targets.Length - 1];
            Assert.Equal(880, last.Bounds.X);
            Assert.Equal(expectedLastY, last.Bounds.Y);
            Assert.Equal(HorizontalAnchor.Right, last.Horizontal);
        }
    }

    [Fact]
    public void SavedSizeBelowNaturalPreferenceIsPreservedOnArrangement()
    {
        var selection = SelectSingle(Rect(0, 0, 1920, 1080), MonitorPreset.HalvesLeftRight, 800, 739, 4);
        var resolution = LayoutProjection.Resolve(selection);
        Assert.Equal(LayoutStatus.Ready, resolution.Status);
        Assert.Equal(new[] { Rect(0, 0, 800, 1080), Rect(1120, 0, 800, 1080) },
            resolution.Targets.Select(target => target.Bounds).ToArray());
        // Natural sizing would request 1040 here; it applies only without saved intent,
        // on initialization, preset switch, or Reset size -- never on reload or arrangement.
        Assert.Equal(1040, LayoutProjection.Size(MonitorPreset.HalvesLeftRight, 1920, 1080).Width);
    }

    [Fact]
    public void DefaultsDeriveNaturalSizesEphemerallyPerWorkArea()
    {
        DisplayDescriptor Display(DisplayId id, DesktopRect bounds, DesktopRect work, double scale, bool primary, int number) =>
            new(id, new(), bounds, work, new((int)bounds.Width, (int)bounds.Height), scale, primary, number: number);

        var primaryId = new DisplayId("primary");
        var secondaryId = new DisplayId("secondary");
        var primaryBounds = Rect(0, 0, 1920, 1080);
        var secondaryBounds = Rect(-3000, 0, 3000, 1200);
        var snapshot = new DisplaySnapshot(7,
        [
            Display(secondaryId, secondaryBounds, Rect(-3000, 0, 3000, 1160), 1.5, false, 2),
            Display(primaryId, primaryBounds, Rect(0, 0, 1920, 1040), 1.25, true, 1)
        ]);
        var selection = MonitorSelection.Select(snapshot, null, []);
        Assert.Equal(SelectionStatus.Ready, selection.Status);
        Assert.Equal(new[] { primaryId, secondaryId }, selection.Monitors.Select(monitor => monitor.Display).ToArray());
        Assert.All(selection.Monitors, monitor =>
        {
            Assert.Null(monitor.Saved);
            Assert.Equal(MonitorPreset.HalvesLeftRight, monitor.Preset);
            Assert.Equal(4, monitor.Count);
        });
        Assert.Equal("default:WindowsPhysicalPixels:0:0:1920:1080", selection.Monitors[0].Binding.Id);

        // Independent natural sizes: 1920 -> preferred 1040; 3000 -> round(3000*21/40)=1575.
        // Heights are the full work extents (1040/1160), never the bounds heights and never DPI-scaled.
        Assert.Equal(1040, LayoutProjection.Size(MonitorPreset.HalvesLeftRight, 1920, 1040).Width);
        Assert.Equal(1575, LayoutProjection.Size(MonitorPreset.HalvesLeftRight, 3000, 1160).Width);

        var resolution = LayoutProjection.Resolve(selection);
        Assert.Equal(LayoutStatus.Ready, resolution.Status);
        Assert.Equal(7, resolution.SnapshotRevision);
        Assert.Equal(new[]
            {
                Rect(0, 0, 1040, 1040), Rect(880, 0, 1040, 1040),
                Rect(-3000, 0, 1575, 1160), Rect(-1575, 0, 1575, 1160)
            },
            resolution.Targets.Select(target => target.Bounds).ToArray());
        Assert.Equal(new[] { primaryId, primaryId, secondaryId, secondaryId },
            resolution.Targets.Select(target => target.Display).ToArray());
        Assert.All(resolution.Targets, target => Assert.Equal(ConstraintState.Unknown, target.Constraints.State));

        var (previewResolution, outlines) = LayoutProjection.Preview(selection);
        Assert.Equal(LayoutStatus.Ready, previewResolution.Status);
        Assert.Equal(resolution.Targets.Select(target => target.Bounds).ToArray(), outlines.ToArray());
    }

    [Fact]
    public void MixedPresetsProjectInSettingsPriorityOrder()
    {
        DisplayDescriptor Display(DisplayId id, DesktopRect bounds) =>
            new(id, new(), bounds, bounds, new((int)bounds.Width, (int)bounds.Height), 1, id == Left);

        var aBounds = Rect(0, 0, 1920, 1080);
        var bBounds = Rect(1920, 0, 1600, 900);
        var snapshot = new DisplaySnapshot(3, [Display(Right, bBounds), Display(Left, aBounds)]);
        ImmutableArray<MonitorSettings> settings =
        [
            new(new("B", bBounds), true, MonitorPreset.HorizontalTiles, 1590, 739, 5),
            new(new("A", aBounds), true, MonitorPreset.Corners, 1040, 739, 4)
        ];
        var selection = MonitorSelection.Select(snapshot, settings,
            [new("A", MonitorMatchStatus.Resolved, [Left]), new("B", MonitorMatchStatus.Resolved, [Right])]);
        Assert.Equal(SelectionStatus.Ready, selection.Status);
        Assert.Equal(new[] { "B", "A" }, selection.Monitors.Select(monitor => monitor.Binding.Id).ToArray());

        var resolution = LayoutProjection.Resolve(selection);
        Assert.Equal(LayoutStatus.Ready, resolution.Status);
        Assert.Equal(new[]
            {
                Rect(1920, 0, 1590, 900), Rect(1930, 0, 1590, 900), Rect(1940, 0, 1590, 900),
                Rect(1950, 0, 1590, 900), Rect(1960, 0, 1590, 900),
                Rect(0, 0, 1040, 739), Rect(880, 0, 1040, 739), Rect(0, 341, 1040, 739), Rect(880, 341, 1040, 739)
            },
            resolution.Targets.Select(target => target.Bounds).ToArray());
        Assert.Equal(new[] { "B", "B", "B", "B", "B", "A", "A", "A", "A" },
            resolution.Targets.Select(target => target.Slot.BindingId).ToArray());
        Assert.Equal(Right, resolution.Targets[0].Display);
        Assert.Equal(Left, resolution.Targets[8].Display);
    }

    [Fact]
    public void BlockedSelectionsPropagateFindingsWithoutTargetsOrOutlines()
    {
        var aBounds = Rect(0, 0, 1920, 1080);

        var noEnabled = MonitorSelection.Select(Snapshot(aBounds),
            [new(new("A", aBounds), false, MonitorPreset.Full, 1040, 739)],
            [new("A", MonitorMatchStatus.Resolved, [Left])]);
        AssertBlocked(noEnabled, FitFindingKind.NoEnabled);

        var missingBounds = Rect(3840, 0, 1920, 1080);
        var noneConnected = MonitorSelection.Select(Snapshot(aBounds),
            [new(new("A", missingBounds), true, MonitorPreset.Full, 1040, 739)],
            [new("A", MonitorMatchStatus.Missing, [])]);
        AssertBlocked(noneConnected, FitFindingKind.NoneConnected);

        var ambiguousSnapshot = new DisplaySnapshot(1,
        [
            new DisplayDescriptor(Left, new(), aBounds, aBounds, new(1920, 1080), 1, true),
            new DisplayDescriptor(Right, new(), aBounds, aBounds, new(1920, 1080), 1, false)
        ]);
        var ambiguous = MonitorSelection.Select(ambiguousSnapshot,
            [new(new("A", aBounds), true, MonitorPreset.Full, 1040, 739)],
            [new("A", MonitorMatchStatus.Ambiguous, [Left, Right])]);
        AssertBlocked(ambiguous, FitFindingKind.AmbiguousMonitor);

        var unavailableSnapshot = new DisplaySnapshot(1,
        [
            new DisplayDescriptor(Left, new(), aBounds, aBounds, new(1920, 1080), 1, true,
                unavailableReason: SurfaceUnavailableReason.UncertainMapping)
        ]);
        var unavailable = MonitorSelection.Select(unavailableSnapshot,
            [new(new("A", aBounds), true, MonitorPreset.Full, 1040, 739)],
            [new("A", MonitorMatchStatus.Unavailable, [Left], SurfaceUnavailableReason.UncertainMapping)]);
        AssertBlocked(unavailable, FitFindingKind.UnavailableMonitor);
    }

    [Theory]
    [InlineData(0, 739, 4)]
    [InlineData(1040, 0, 4)]
    [InlineData(-800, 739, 4)]
    [InlineData(1040, -1, 4)]
    [InlineData(1040, 739, 0)]
    [InlineData(1040, 739, 17)]
    [InlineData(1040, 739, -1)]
    public void ResolveRejectsInvalidSavedDimensionsAndCounts(int width, int height, int count)
    {
        var selection = SelectSingle(Rect(0, 0, 1920, 1080), MonitorPreset.Corners, width, height, count);
        Assert.Equal(SelectionStatus.Invalid, selection.Status);
        AssertBlocked(selection, FitFindingKind.CannotFit);
    }

    [Fact]
    public void ResolveRejectsUndefinedSavedPreset()
    {
        var selection = SelectSingle(Rect(0, 0, 1920, 1080), (MonitorPreset)9, 1040, 739, 4);
        Assert.Equal(SelectionStatus.Invalid, selection.Status);
        AssertBlocked(selection, FitFindingKind.CannotFit);
    }

    [Fact]
    public void NonWindowsCoordinateSpaceBlocksProjectionWithoutDispatchableTargets()
    {
        DisplayDescriptor MacDisplay(DisplayId id, DesktopRect bounds, bool primary) =>
            new(id, new(), bounds, bounds, new((int)bounds.Width, (int)bounds.Height), 2, primary);

        var mainBounds = MacRect(0, 0, 1920, 1080);
        var leftBounds = MacRect(-1920, 0, 1920, 1080);
        var mainId = new DisplayId("mac-main");
        var leftId = new DisplayId("mac-left");
        var snapshot = new DisplaySnapshot(5, [MacDisplay(leftId, leftBounds, false), MacDisplay(mainId, mainBounds, true)]);
        ImmutableArray<MonitorSettings> settings =
        [
            new(new("M1", mainBounds), true, MonitorPreset.Corners, 1040, 739, 4),
            new(new("M2", leftBounds), true, MonitorPreset.HorizontalTiles, 1200, 739, 4)
        ];
        var selection = MonitorSelection.Select(snapshot, settings,
            [new("M1", MonitorMatchStatus.Resolved, [mainId]), new("M2", MonitorMatchStatus.Resolved, [leftId])]);
        Assert.Equal(SelectionStatus.Ready, selection.Status);
        Assert.Equal(new[] { "M1", "M2" }, selection.Monitors.Select(monitor => monitor.Binding.Id).ToArray());

        var resolution = LayoutProjection.Resolve(selection);
        Assert.Equal(LayoutStatus.Invalid, resolution.Status);
        Assert.Equal(5, resolution.SnapshotRevision);
        Assert.Empty(resolution.Targets);
        var finding = Assert.Single(resolution.Findings);
        Assert.Equal(FitFindingKind.CannotFit, finding.Kind);
        Assert.Equal("M1", finding.BindingId);
        Assert.Contains("Windows physical pixels", finding.Reason);

        var (previewResolution, outlines) = LayoutProjection.Preview(selection);
        Assert.Equal(LayoutStatus.Invalid, previewResolution.Status);
        Assert.Empty(previewResolution.Targets);
        Assert.Empty(outlines);
    }

    private static void AssertBlocked(MonitorSelection selection, FitFindingKind expectedKind)
    {
        var resolution = LayoutProjection.Resolve(selection);
        Assert.Empty(resolution.Targets);
        Assert.Equal(selection.Snapshot.Revision, resolution.SnapshotRevision);
        Assert.Equal(
            selection.Status == SelectionStatus.Invalid ? LayoutStatus.Invalid : LayoutStatus.NeedsInformation,
            resolution.Status);
        Assert.Equal(selection.Findings.Select(finding => finding.Kind).ToArray(),
            resolution.Findings.Select(finding => finding.Kind).ToArray());
        Assert.Contains(expectedKind, resolution.Findings.Select(finding => finding.Kind));

        var (previewResolution, outlines) = LayoutProjection.Preview(selection);
        Assert.Equal(resolution.Status, previewResolution.Status);
        Assert.Empty(previewResolution.Targets);
        Assert.Empty(outlines);
    }
}

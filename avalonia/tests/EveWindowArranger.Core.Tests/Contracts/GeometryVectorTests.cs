using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;
using Xunit;
using static EveWindowArranger.TestSupport.GeometryVectors;
using static EveWindowArranger.TestSupport.Scenarios;
using EveWindowArranger.TestSupport;

namespace EveWindowArranger.Core.Tests.Contracts;

public sealed class GeometryVectorTests
{
    private static DisplaySnapshot Snapshot(DesktopRect work) => new(1,
        [new(Left, new(), work, work, new((int)work.Width, (int)work.Height), 1, true)]);

    private static MonitorSelection Select(DesktopRect work, MonitorPreset preset, int width, int height, int count) =>
        MonitorSelection.Select(Snapshot(work), [new(new("A", work), true, preset, width, height, count)],
            [new("A", MonitorMatchStatus.Resolved, [Left])]);

    private static ResolvedTarget Target(DesktopRect frame, HorizontalAnchor horizontal, VerticalAnchor vertical, int index = 0) =>
        new($"slot-{index}", Left, frame, S07Unknown, true, new("A", index), SizingPolicy.Resizable, horizontal, vertical);

    [Fact]
    public void R2_06_PresetSlotsValidateInBindingOrder()
    {
        Assert.Equal(Enum.GetValues<MonitorPreset>().Order(), PresetOrders.Select(item => item.Preset).Order());
        foreach (var order in PresetOrders)
            Assert.Contains(SlotVectors, vector => vector.Preset == order.Preset);
        foreach (var vector in SlotVectors)
        {
            var selection = Select(vector.WorkArea, vector.Preset, vector.RequestedWidthPx, vector.RequestedHeightPx, vector.Count);
            Assert.Equal(vector.ExpectedSlots.Length, Assert.Single(selection.Monitors).Capacity);
            var targets = vector.ExpectedSlots.Select(slot =>
            {
                var target = Target(slot.Frame, slot.HorizontalAnchor, slot.VerticalAnchor, slot.SlotIndex);
                Assert.Equal(vector.ExpectedWidthPx, target.Bounds.Width);
                Assert.Equal(vector.ExpectedHeightPx, target.Bounds.Height);
                Assert.Equal(slot.AnchorX, target.AnchorX);
                Assert.Equal(slot.AnchorY, target.AnchorY);
                Assert.Equal(slot.FrameFullyInsideWorkArea, vector.WorkArea.Contains(target.Bounds));
                Assert.Equal(slot.AnchorVisibleInclusive, target.Fits(selection.Snapshot));
                return target;
            }).ToImmutableArray();
            var result = LayoutResolution.ValidateProjection(selection, targets);
            Assert.True(result.Status == (vector.ExpectedAllAnchorsVisible ? LayoutStatus.Ready : LayoutStatus.Invalid), vector.Id);
            if (!vector.ExpectedAllAnchorsVisible)
                Assert.Empty(result.Targets);
        }
    }

    [Fact]
    public void R2_07_VisibilityIsIndependentOfContainment()
    {
        foreach (var vector in AnchorVectors)
        {
            var target = Target(vector.Frame, vector.HorizontalAnchor, vector.VerticalAnchor);
            Assert.Equal(vector.ExpectedAnchorX, target.AnchorX);
            Assert.Equal(vector.ExpectedAnchorY, target.AnchorY);
            Assert.Equal(vector.ExpectedFrameFullyInsideWorkArea, vector.WorkArea.Contains(target.Bounds));
            Assert.True(vector.ExpectedVisibleInclusive == target.Fits(Snapshot(vector.WorkArea)), vector.Id);
        }
    }

    [Fact]
    public void R2_07_ScriptedSizesRespectThePhysicalFloor()
    {
        foreach (var vector in SizingVectors)
        {
            var width = vector.Axis == GeometryAxis.Width;
            DesktopRect Frame(int extent) => new(0, 0, width ? extent : WidthFloorPx, width ? HeightFloorPx : extent, Pixels);
            var snapshot = Snapshot(Frame(vector.UsableExtentPx));
            bool Fits(int extent) => Target(Frame(extent), HorizontalAnchor.Left, VerticalAnchor.Top).Fits(snapshot);
            Assert.True(Fits(vector.ExpectedEffectivePx), vector.Id);
            Assert.True(Fits(vector.AxisFloorPx), vector.Id);
            Assert.False(Fits(vector.AxisFloorPx - 1), vector.Id);
            if (vector.ExpectedUpperLimitPx is { } limit)
                Assert.InRange(vector.ExpectedEffectivePx, vector.AxisFloorPx, limit);
            else
                Assert.Equal(Math.Max(vector.UsableExtentPx, vector.AxisFloorPx), vector.ExpectedEffectivePx);
        }
    }

    [Fact]
    public void R2_07_InvalidInputsNeverReachProjection()
    {
        foreach (var vector in InvalidInputVectors)
        {
            MonitorSelection Selection() => Select(new(0, 0, vector.UsableWidthPx, vector.UsableHeightPx, Pixels),
                vector.Preset, vector.RequestedWidthPx, vector.RequestedHeightPx, vector.Count);
            if (vector.UsableWidthPx <= 0 || vector.UsableHeightPx <= 0)
                Assert.ThrowsAny<ArgumentException>(() => Selection());
            else
                Assert.Equal(SelectionStatus.Invalid, Selection().Status);
        }
    }
}

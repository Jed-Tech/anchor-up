using EveWindowArranger.Core.Contracts;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Core.Tests.Contracts;

public sealed class ProjectionTests
{
    private static readonly MonitorSettings Saved = new(new("A", S01.Displays[0].Bounds), true, MonitorPreset.Full, 1040, 739);
    private static MonitorSelection Select(MonitorPreset preset = MonitorPreset.Full) => MonitorSelection.Select(S01,
        [Saved with { Preset = preset }], [new("A", MonitorMatchStatus.Resolved, [Left])]);

    private static ResolvedTarget Frame(double left, double top, int index = 0, WindowConstraints? constraints = null,
        HorizontalAnchor horizontal = HorizontalAnchor.Left, VerticalAnchor vertical = VerticalAnchor.Top) =>
        new($"slot-{index}", Left, new(left, top, 1040, 739, Pixels), constraints ?? S07Unknown, true,
            new("A", index), SizingPolicy.Resizable, horizontal, vertical);

    [Theory]
    [InlineData(0, 0, LayoutStatus.Ready)]
    [InlineData(1920, 1040, LayoutStatus.Ready)]
    [InlineData(-1, 0, LayoutStatus.Invalid)]
    [InlineData(0, -1, LayoutStatus.Invalid)]
    [InlineData(1921, 0, LayoutStatus.Invalid)]
    [InlineData(0, 1041, LayoutStatus.Invalid)]
    public void AnchorVisibilityUsesInclusiveBoundariesNotContainment(int left, int top, LayoutStatus expected)
    {
        var target = Frame(left, top);
        var result = LayoutResolution.ValidateProjection(Select(), [target]);
        Assert.Equal(expected, result.Status);
        if (expected != LayoutStatus.Ready)
        {
            Assert.Empty(result.Targets);
            Assert.Equal("A", Assert.Single(result.Findings).BindingId);
        }
    }

    [Fact]
    public void FarEdgesAreTheAnchorAndUnknownMinimaAreNotFixtureEvidence()
    {
        var overhang = Frame(-1040, -739, horizontal: HorizontalAnchor.Right, vertical: VerticalAnchor.Bottom);
        Assert.Equal(0, overhang.AnchorX);
        Assert.Equal(0, overhang.AnchorY);
        Assert.True(overhang.Fits(S01));
        var strict = new ResolvedTarget("m1-left", Left, new(0, 0, 1040, 739, Pixels), S07Unknown, true, new("m1", 0));
        Assert.False(strict.Fits(S01));
        Assert.Throws<ArgumentException>(() => new LayoutResolution(LayoutStatus.Ready, 1, [strict], []));
        Assert.False(S02.Accepts(LayoutResolution.ValidateProjection(Select(), [overhang]), SizingPolicy.StrictFixture));
        Assert.True(S02.Accepts(S02Expected, SizingPolicy.StrictFixture));
    }

    [Fact]
    public void PartialReversedDuplicateStaleAndConflictingProjectionsCannotDispatch()
    {
        var pair = Select(MonitorPreset.HalvesLeftRight);
        var left = Frame(0, 0);
        var right = Frame(880, 0, 1, horizontal: HorizontalAnchor.Right);
        Assert.Equal(LayoutStatus.Ready, LayoutResolution.ValidateProjection(pair, [left, right]).Status);
        Assert.Equal(LayoutStatus.Invalid, LayoutResolution.ValidateProjection(pair, [left, Frame(880, 0, 1)]).Status);
        Assert.Equal(LayoutStatus.Invalid, LayoutResolution.ValidateProjection(Select(MonitorPreset.HalvesUpDown), [left, right]).Status);
        Assert.Equal(LayoutStatus.Invalid, LayoutResolution.ValidateProjection(pair, [left]).Status);
        Assert.Equal(LayoutStatus.Invalid, LayoutResolution.ValidateProjection(pair, [right, left]).Status);
        Assert.Equal(LayoutStatus.Invalid, LayoutResolution.ValidateProjection(pair, [left, left]).Status);
        var conflicting = Frame(880, 0, 1, InstallationMinimum, HorizontalAnchor.Right);
        Assert.Equal(LayoutStatus.NeedsInformation, LayoutResolution.ValidateProjection(pair, [left, conflicting]).Status);
        var stale = new WindowConstraints(ConstraintState.Unknown, null, Left, Pixels, 2, ConstraintEvidenceSource.Unavailable, "Stale.");
        Assert.Equal(LayoutStatus.NeedsInformation, LayoutResolution.ValidateProjection(Select(), [Frame(0, 0, constraints: stale)]).Status);
    }
}

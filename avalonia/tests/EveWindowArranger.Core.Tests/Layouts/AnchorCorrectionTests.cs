using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Core.Tests.Layouts;

public sealed class AnchorCorrectionTests
{
    [Fact]
    public void EphemeralDefaultsUsePhysicalPixelsAndKeepFarEdgeWhenClientGrows()
    {
        var selection = MonitorSelection.Select(S04, null, []);
        var result = LayoutProjection.Resolve(selection);
        Assert.All(selection.Monitors, monitor => Assert.Null(monitor.Saved));
        Assert.Equal(new[] { Right, Right, Left, Left }, result.Targets.Select(t => t.Display));
        Assert.Equal(new DesktopRect(-1344, 0, 1344, 1400, Pixels), result.Targets[3].Bounds);
        Assert.Equal(new DesktopRect(-1600, 0, 1600, 1500, Pixels),
            LayoutProjection.AtAnchor(result.Targets[3], 1600, 1500));
    }

    [Fact]
    public void BottomRightCorrectionPreservesBothEdgesEvenWithOverhang()
    {
        var settings = new MonitorSettings(new("A", S01.Displays[0].Bounds), true, MonitorPreset.Corners, 810, 520);
        var selection = MonitorSelection.Select(S01, [settings], [new("A", MonitorMatchStatus.Resolved, [Left])]);
        var target = LayoutProjection.Resolve(selection).Targets[3];
        Assert.Equal(new DesktopRect(-80, -60, 2000, 1100, Pixels), LayoutProjection.AtAnchor(target, 2000, 1100));
    }
}

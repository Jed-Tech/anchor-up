using EveWindowArranger.Core.Arrangement;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;
using System.Collections.Immutable;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Core.Tests.Arrangement;

public sealed class MoveOnlyTargetTests
{
    [Fact]
    public void PreservesDimensionsAndRejectsOversizedOrMissingWindows()
    {
        var snapshot = S01;
        var target = new ResolvedTarget("slot", Left, new(0, 0, 1040, 1040, Pixels), InstallationMinimum, true, new("m1", 0));
        var planned = MoveOnlyTarget.Plan(target, snapshot, new(50, 60, 800, 700, Pixels));
        Assert.Equal(OperationStatus.Succeeded, planned.Status);
        Assert.Equal(new DesktopRect(0, 0, 800, 700, Pixels), planned.Value);
        Assert.Equal(OperationStatus.Unavailable, MoveOnlyTarget.Plan(target, snapshot, new(0, 0, 1041, 700, Pixels)).Status);
        Assert.Equal(OperationStatus.Unavailable, MoveOnlyTarget.Plan(target, snapshot, null).Status);
        Assert.Equal(OperationStatus.Stale, MoveOnlyTarget.Plan(target, S06, new(0, 0, 800, 700, Pixels)).Status);
    }

    [Fact]
    public void OverlappingSlotsAreRejectedEvenWhenLayoutPermitsOverlap()
    {
        var layout = new LayoutDefinition("overlap", ImmutableDictionary<string, double>.Empty,
            [new("a", "m1", new(0, 0, 1, 1)), new("b", "m1", new(0, 0, 1, 1))],
            OverflowPolicy.RepeatAndStack, OverlapPolicy.Allow);
        var request = new LayoutRequest(layout, S01, [new("m1", MonitorMatchStatus.Resolved, [Left])], []);
        Assert.Equal(LayoutStatus.Invalid, new MoveOnlyLayoutResolver().Resolve(request).Status);
    }
}

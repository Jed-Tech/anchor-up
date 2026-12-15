using EveWindowArranger.Core.Contracts;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Core.Tests.Contracts;

public sealed class MonitorSelectionTests
{
    private static DisplayDescriptor Surface(string name, int? number, int origin, bool primary = false,
        SurfaceUnavailableReason? unavailable = null, int top = 0) =>
        new(new(name), new(), new(origin, 0, 1920, 1080, Pixels), new(origin, top, 1920, 1040 - top, Pixels),
            new(1920, 1080), 1, primary, number: number, unavailableReason: unavailable);

    private static readonly DisplayDescriptor First = Surface("main", 3, -1920, true);
    private static readonly DisplayDescriptor Second = Surface("middle", 2, 0);
    private static readonly DisplayDescriptor Third = Surface("far", 1, 1920);
    private static readonly MonitorSettings SavedA = new(new("A", First.Bounds), true, MonitorPreset.Full, 1040, 739);
    private static readonly MonitorSettings SavedB = new(new("B", Second.Bounds), true, MonitorPreset.Corners, 1040, 739);
    private static readonly MonitorSettings SavedC = new(new("C", Third.Bounds), true, MonitorPreset.VerticalTiles, 1040, 739);
    private static readonly MonitorMatchResult MatchA = new("A", MonitorMatchStatus.Resolved, [First.Id]);
    private static readonly MonitorMatchResult MatchC = new("C", MonitorMatchStatus.Resolved, [Third.Id]);
    private static readonly MonitorMatchResult MissingB = new("B", MonitorMatchStatus.Missing, []);

    [Fact]
    public void DefaultsUsePrimaryThenLowestEligibleNumberAndBoundsBasedKeys()
    {
        var defaults = MonitorSelection.Select(new(1, [Second, Third, First]), null, []);
        Assert.Equal(SelectionStatus.Ready, defaults.Status);
        Assert.Equal([First.Id, Third.Id], defaults.Monitors.Select(item => item.Display));
        Assert.All(defaults.Monitors, item =>
        {
            Assert.Null(item.Saved);
            Assert.Equal(MonitorPreset.HalvesLeftRight, item.Preset);
            Assert.Equal(4, item.Count);
            Assert.Equal(2, item.Capacity);
        });
        Assert.Empty(defaults.Findings);
        Assert.Equal(First.Bounds, defaults.Monitors[0].Binding.Bounds);
        Assert.Equal("default:WindowsPhysicalPixels:-1920:0:1920:1080", defaults.Monitors[0].Binding.Id);
        Assert.Equal(Third.Bounds, defaults.Monitors[1].Binding.Bounds);
        var renamed = Surface("renamed", 1, -1920, true, top: 40);
        var single = MonitorSelection.Select(new(2, [renamed]), null, []);
        Assert.Equal(SelectionStatus.Ready, single.Status);
        Assert.Equal(defaults.Monitors[0].Binding, Assert.Single(single.Monitors).Binding);
        var unavailable = Surface("blocked", 1, 1920, unavailable: SurfaceUnavailableReason.UncertainMapping);
        var filtered = MonitorSelection.Select(new(3, [unavailable, Second, First]), null, []);
        Assert.Equal([First.Id, Second.Id], filtered.Monitors.Select(item => item.Display));
    }

    [Fact]
    public void DefaultsBlockOnMultiplePrimariesOrAmbiguousSecondaryNumbers()
    {
        var extraPrimary = Surface("extra-primary", 1, 3840, true);
        var multiple = MonitorSelection.Select(new(1, [extraPrimary, Second, First]), null, []);
        Assert.Equal(SelectionStatus.NeedsInformation, multiple.Status);
        Assert.Empty(multiple.Monitors);
        Assert.Equal(FitFindingKind.AmbiguousMonitor, Assert.Single(multiple.Findings).Kind);

        var unnumberedA = Surface("unnumbered-a", null, 3840);
        var unnumberedB = Surface("unnumbered-b", null, 5760);
        Assert.Equal(SelectionStatus.NeedsInformation,
            MonitorSelection.Select(new(2, [First, unnumberedA, unnumberedB]), null, []).Status);
        Assert.Equal(SelectionStatus.NeedsInformation,
            MonitorSelection.Select(new(3, [First, unnumberedA, Second]), null, []).Status);
        var tied = MonitorSelection.Select(new(4, [First, Surface("tie-a", 2, 3840), Surface("tie-b", 2, 5760)]), null, []);
        Assert.Equal(SelectionStatus.NeedsInformation, tied.Status);

        var sole = MonitorSelection.Select(new(5, [unnumberedA, First]), null, []);
        Assert.Equal([First.Id, unnumberedA.Id], sole.Monitors.Select(item => item.Display));
        var duplicates = Surface("duplicate", 2, 3840);
        var unblocked = MonitorSelection.Select(new(6, [duplicates, Second, Third, First]), null, []);
        Assert.Equal(SelectionStatus.Ready, unblocked.Status);
        Assert.Equal([First.Id, Third.Id], unblocked.Monitors.Select(item => item.Display));
    }

    [Fact]
    public void DefaultsFilterUnavailableIgnoreOrderAndSelectAtMostTwo()
    {
        var blockedPrimary = Surface("blocked-primary", 1, 3840, true, unavailable: SurfaceUnavailableReason.UncertainMapping);
        var filtered = MonitorSelection.Select(new(1, [blockedPrimary, Second, First]), null, []);
        Assert.Equal(SelectionStatus.Ready, filtered.Status);
        Assert.Equal([First.Id, Second.Id], filtered.Monitors.Select(item => item.Display));

        var none = MonitorSelection.Select(new(2, [blockedPrimary]), null, []);
        Assert.Equal(SelectionStatus.NoneConnected, none.Status);
        Assert.Empty(none.Monitors);
        Assert.Equal(FitFindingKind.NoneConnected, Assert.Single(none.Findings).Kind);

        var forward = MonitorSelection.Select(new(3, [First, Second, Third]), null, []);
        var reversed = MonitorSelection.Select(new(4, [Third, Second, First]), null, []);
        Assert.Equal(forward.Monitors.Select(item => item.Display), reversed.Monitors.Select(item => item.Display));
        Assert.Equal(forward.Monitors.Select(item => item.Binding.Id), reversed.Monitors.Select(item => item.Binding.Id));

        var four = MonitorSelection.Select(new(5, [Surface("fourth", 3, 3840), Second, Third, First]), null, []);
        Assert.Equal(2, four.Monitors.Length);
        Assert.Equal([First.Id, Third.Id], four.Monitors.Select(item => item.Display));
    }

    [Fact]
    public void ConfirmedMirrorIsOneSuppliedSurfaceButCoincidenceCannotBeCollapsed()
    {
        var grouped = Surface("confirmed-group", 3, -1920, true);
        var confirmed = MonitorSelection.Select(new(1, [grouped, Second]), null, []);
        Assert.Equal([grouped.Id, Second.Id], confirmed.Monitors.Select(item => item.Display));
        var independent = Surface("other", 1, -1920);
        var snapshot = new DisplaySnapshot(2, [First, independent, Second]);
        Assert.Equal(SelectionStatus.NeedsInformation, MonitorSelection.Select(snapshot, null, []).Status);
        MonitorMatchResult ambiguous = new("A", MonitorMatchStatus.Ambiguous, [First.Id, independent.Id]);
        MonitorMatchResult resolved = new("B", MonitorMatchStatus.Resolved, [Second.Id]);
        var blocked = MonitorSelection.Select(snapshot, [SavedB, SavedA], [ambiguous, resolved]);
        Assert.Equal(FitFindingKind.AmbiguousMonitor, Assert.Single(blocked.Findings).Kind);
        Assert.Empty(blocked.Monitors);
        var usable = MonitorSelection.Select(snapshot, [SavedB, SavedA with { Enabled = false }], [ambiguous, resolved]);
        Assert.Equal(Second.Id, Assert.Single(usable.Monitors).Display);
    }

    [Fact]
    public void ReorderRewritesOnlyEnabledConnectedPositionsAndReturnPreservesSavedOrder()
    {
        var selected = MonitorSelection.Select(new(1, [Third, First]), [SavedA, SavedB, SavedC], [MatchC, MissingB, MatchA]);
        Assert.Equal([First.Id, Third.Id], selected.Monitors.Select(item => item.Display));
        Assert.Throws<ArgumentException>(() => selected.ReorderConnected(["C", "C"]));
        Assert.Throws<ArgumentException>(() => selected.ReorderConnected(["A", "B"]));
        var edited = selected.ReorderConnected(["C", "A"]);
        Assert.Equal([SavedC, SavedB, SavedA], edited.ToArray());
        var returned = Surface("returned", 4, 0, top: 40);
        var restored = MonitorSelection.Select(new(2, [First, returned, Third]), edited,
            [MatchA, new("B", MonitorMatchStatus.Resolved, [returned.Id]), MatchC]);
        Assert.Equal([Third.Id, returned.Id, First.Id], restored.Monitors.Select(item => item.Display));
    }

    [Fact]
    public void ExplicitIntentNeverFallsBackToDefaultsOrDispatchesPartialEvidence()
    {
        var unavailable = Surface("uncertain", 2, 0, unavailable: SurfaceUnavailableReason.UncertainMapping);
        var snapshot = new DisplaySnapshot(1, [First, unavailable]);
        var conflict = new MonitorMatchResult("B", MonitorMatchStatus.Unavailable, [unavailable.Id], unavailable.UnavailableReason);
        Assert.Equal(SelectionStatus.NoEnabled, MonitorSelection.Select(snapshot, [], []).Status);
        var disabled = SavedB with { Enabled = false };
        Assert.Equal(SelectionStatus.NoEnabled, MonitorSelection.Select(snapshot, [disabled], [conflict]).Status);
        Assert.Equal(SelectionStatus.Ready, MonitorSelection.Select(snapshot, [SavedA, disabled], [MatchA, conflict]).Status);
        var blocked = MonitorSelection.Select(snapshot, [SavedA, SavedB], [MatchA, conflict]);
        Assert.Empty(blocked.Monitors);
        Assert.Equal(FitFindingKind.UnavailableMonitor, Assert.Single(blocked.Findings).Kind);
        Assert.Equal(SelectionStatus.NeedsInformation, MonitorSelection.Select(snapshot, [SavedB], [MissingB]).Status);
        Assert.Equal(SelectionStatus.NoneConnected, MonitorSelection.Select(new(2, [First]), [SavedB], [MissingB]).Status);
        Assert.Equal(SelectionStatus.Invalid, MonitorSelection.Select(snapshot, [SavedA with { WidthPx = 0 }], [MatchA]).Status);
    }
}

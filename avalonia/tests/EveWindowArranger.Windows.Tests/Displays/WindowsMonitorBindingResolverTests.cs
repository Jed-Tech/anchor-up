using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Windows.Displays;
using Xunit;

namespace EveWindowArranger.Windows.Tests.Displays;

public sealed class WindowsMonitorBindingResolverTests
{
    private const string LegacyName = @"\\.\DISPLAY2";
    private static readonly MonitorIdentityEvidence Saved = new("old-path", "Fixture", "Twin", "serial-a", "dock-a", LegacyName);
    private static readonly DisplayId Left = new("fixture-a");
    private static readonly DisplayId Right = new("fixture-b");
    private static readonly DisplayId Third = new("fixture-c");
    private static readonly DesktopRect LeftBounds = new(-1920, 0, 1920, 1080, CoordinateSpace.WindowsPhysicalPixels);
    private static readonly DesktopRect MiddleBounds = new(0, 0, 1920, 1080, CoordinateSpace.WindowsPhysicalPixels);
    private static readonly DesktopRect RightBounds = new(1920, 0, 1920, 1080, CoordinateSpace.WindowsPhysicalPixels);
    private static readonly WindowsMonitorBindingResolver Resolver = new();

    [Fact]
    public void InspectsCorroboratingFieldsAndExcludesConflictingHardware()
    {
        var binding = new EvidenceBinding("saved", Saved);
        var corroborated = Display(Left, new(" OLD-PATH ", "FIXTURE", "Twin", "serial-a", "DOCK-A", LegacyName));
        var conflicting = Display(Right, Saved with { Serial = "serial-b" });
        var snapshot = new DisplaySnapshot(1, [conflicting, corroborated]);

        Assert.Equal(new MonitorEvidenceCandidate(Left, MonitorEvidenceMatch.DevicePath | MonitorEvidenceMatch.Model |
            MonitorEvidenceMatch.Serial | MonitorEvidenceMatch.LegacyDeviceName | MonitorEvidenceMatch.Connector),
            Assert.Single(Resolver.InspectEvidence(binding, snapshot)));
        AssertUnresolved(binding, snapshot, MonitorMatchStatus.Missing);
    }

    [Fact]
    public void DuplicateModelsRemainAmbiguousRegardlessOfEnumerationOrder()
    {
        var model = new MonitorIdentityEvidence(Manufacturer: "Fixture", Product: "Twin");
        var binding = new EvidenceBinding("twins", model);
        var left = Display(Left, model);
        var right = Display(Right, model);

        foreach (var snapshot in new DisplaySnapshot[] { new(1, [right, left]), new(1, [left, right]) })
        {
            var candidates = Resolver.InspectEvidence(binding, snapshot);
            Assert.Equal([new(Left, MonitorEvidenceMatch.Model), new(Right, MonitorEvidenceMatch.Model)], candidates);
            var match = AssertUnresolved(binding, snapshot, MonitorMatchStatus.Ambiguous);
            Assert.Equal([Left, Right], match.Candidates);
        }
    }

    [Fact]
    public void KeepsIdentityEvidenceAfterPortChangesWithoutUsingReassignedOrdinals()
    {
        var moved = Saved with { DevicePath = "new-path", Connector = "dock-b", LegacyDeviceName = @"\\.\DISPLAY3" };
        var replacement = new MonitorIdentityEvidence(DevicePath: "old-path", Manufacturer: "Fixture", Product: "Replacement",
            LegacyDeviceName: LegacyName);
        var snapshot = new DisplaySnapshot(1, [Display(Left, moved), Display(Right, replacement)]);
        var binding = new EvidenceBinding("moved", Saved);

        Assert.Equal(new MonitorEvidenceCandidate(Left, MonitorEvidenceMatch.Model | MonitorEvidenceMatch.Serial),
            Assert.Single(Resolver.InspectEvidence(binding, snapshot)));
        AssertUnresolved(binding, snapshot, MonitorMatchStatus.Missing);
    }

    [Fact]
    public void ExposesLegacyNameAsReviewEvidenceAndIgnoresAnUncorroboratedConnector()
    {
        var legacy = new EvidenceBinding("import", new(LegacyDeviceName: LegacyName));
        var connector = new EvidenceBinding("port", new(Connector: "dock-a"));
        var snapshot = new DisplaySnapshot(1, [Display(Left, Saved)]);

        Assert.Equal(new MonitorEvidenceCandidate(Left, MonitorEvidenceMatch.LegacyDeviceName),
            Assert.Single(Resolver.InspectEvidence(legacy, snapshot)));
        Assert.Empty(Resolver.InspectEvidence(connector, snapshot));
        AssertUnresolved(legacy, snapshot, MonitorMatchStatus.Missing);
        AssertUnresolved(connector, snapshot, MonitorMatchStatus.Missing);
    }

    [Fact]
    public void ReportsMissingWhenTheSavedMonitorDisappearsOrEvidenceIsAbsent()
    {
        var snapshot = new DisplaySnapshot(2, [Display(Right, new(DevicePath: " ", Manufacturer: "Fixture", Product: "Other"))]);
        var missing = new EvidenceBinding("missing", Saved);
        var blank = new EvidenceBinding("blank", new(DevicePath: " "));

        Assert.Empty(Resolver.InspectEvidence(missing, snapshot));
        Assert.Empty(Resolver.InspectEvidence(blank, snapshot));
        var results = Resolver.Resolve([missing, blank], snapshot);
        Assert.Equal(["missing", "blank"], results.Select(result => result.BindingId));
        Assert.All(results, result =>
        {
            Assert.Equal(MonitorMatchStatus.Missing, result.Status);
            Assert.Empty(result.Candidates);
            Assert.Null(result.ResolvedDisplay);
        });
    }

    [Fact]
    public void ResolveSavedResolvesUniqueUsableExactMatchIgnoringHardwareAndWorkArea()
    {
        var binding = new MonitorBinding("saved", LeftBounds);
        var replacement = SavedDisplay(Left, LeftBounds,
            workArea: Rect(-1920, 0, 1920, 1040),
            evidence: new(DevicePath: "new-path", Manufacturer: "Other", Product: "Replacement", Serial: "serial-z",
                Connector: "dock-z", LegacyDeviceName: @"\\.\DISPLAY9"),
            activePixels: new(2560, 1440), uiScale: 1.5, isPrimary: true, number: 4, friendlyName: "Replacement");
        var snapshot = new DisplaySnapshot(7, [SavedDisplay(Right, RightBounds), replacement]);

        var result = Assert.Single(Resolver.ResolveSaved([binding], snapshot));

        Assert.Equal("saved", result.BindingId);
        Assert.Equal(MonitorMatchStatus.Resolved, result.Status);
        Assert.Equal([Left], result.Candidates);
        Assert.Equal(Left, result.ResolvedDisplay);
        Assert.Null(result.UnavailableReason);
        result.ValidateFor(binding, snapshot);
    }

    [Fact]
    public void ResolveSavedReportsMissingWhenNoSurfaceHasExactBounds()
    {
        var binding = new MonitorBinding("gone", MiddleBounds);
        var snapshot = new DisplaySnapshot(3, [SavedDisplay(Left, LeftBounds), SavedDisplay(Right, RightBounds)]);

        var result = Assert.Single(Resolver.ResolveSaved([binding], snapshot));

        Assert.Equal(MonitorMatchStatus.Missing, result.Status);
        Assert.Empty(result.Candidates);
        Assert.Null(result.ResolvedDisplay);
        Assert.Null(result.UnavailableReason);
        result.ValidateFor(binding, snapshot);
    }

    [Theory]
    [InlineData(SurfaceUnavailableReason.UncertainMapping)]
    [InlineData(SurfaceUnavailableReason.UnsupportedSurface)]
    public void ResolveSavedReportsUnavailableForUniqueUnreliableExactMatch(SurfaceUnavailableReason reason)
    {
        var binding = new MonitorBinding("blocked", LeftBounds);
        var snapshot = new DisplaySnapshot(4, [
            SavedDisplay(Left, LeftBounds, unavailableReason: reason),
            SavedDisplay(Right, RightBounds)]);

        var result = Assert.Single(Resolver.ResolveSaved([binding], snapshot));

        Assert.Equal(MonitorMatchStatus.Unavailable, result.Status);
        Assert.Equal([Left], result.Candidates);
        Assert.Equal(reason, result.UnavailableReason);
        Assert.Null(result.ResolvedDisplay);
        result.ValidateFor(binding, snapshot);
    }

    [Fact]
    public void ResolveSavedReportsAmbiguousForMultipleIndependentExactMatches()
    {
        var binding = new MonitorBinding("shared", LeftBounds);
        var first = SavedDisplay(Left, LeftBounds, evidence: new(Manufacturer: "Fixture", Product: "One"));
        var second = SavedDisplay(Right, LeftBounds,
            evidence: new(Manufacturer: "Other", Product: "Two", Serial: "serial-b"), uiScale: 1.25, number: 2);
        var snapshot = new DisplaySnapshot(5, [second, SavedDisplay(Third, RightBounds), first]);

        var result = Assert.Single(Resolver.ResolveSaved([binding], snapshot));

        Assert.Equal(MonitorMatchStatus.Ambiguous, result.Status);
        Assert.Equal([Right, Left], result.Candidates);
        Assert.Null(result.ResolvedDisplay);
        Assert.Null(result.UnavailableReason);
        result.ValidateFor(binding, snapshot);
    }

    [Theory]
    [InlineData("x")]
    [InlineData("y")]
    [InlineData("width")]
    [InlineData("height")]
    [InlineData("space")]
    public void ResolveSavedRequiresExactDesktopRectTuple(string component)
    {
        var binding = new MonitorBinding("saved", LeftBounds);
        var variant = component switch
        {
            "x" => Rect(LeftBounds.X + 1, LeftBounds.Y, LeftBounds.Width, LeftBounds.Height),
            "y" => Rect(LeftBounds.X, LeftBounds.Y + 1, LeftBounds.Width, LeftBounds.Height),
            "width" => Rect(LeftBounds.X, LeftBounds.Y, LeftBounds.Width + 1, LeftBounds.Height),
            "height" => Rect(LeftBounds.X, LeftBounds.Y, LeftBounds.Width, LeftBounds.Height + 1),
            "space" => Rect(LeftBounds.X, LeftBounds.Y, LeftBounds.Width, LeftBounds.Height,
                CoordinateSpace.MacDesktopPoints),
            _ => throw new ArgumentOutOfRangeException(nameof(component))
        };
        var snapshot = new DisplaySnapshot(5, [SavedDisplay(Left, variant)]);

        var result = Assert.Single(Resolver.ResolveSaved([binding], snapshot));

        Assert.Equal(MonitorMatchStatus.Missing, result.Status);
        Assert.Empty(result.Candidates);
        Assert.Null(result.ResolvedDisplay);
    }

    [Fact]
    public void ResolveSavedPreservesBindingOrderAndMatchesEachBindingIndependently()
    {
        var bindingA = new MonitorBinding("A", LeftBounds);
        var bindingB = new MonitorBinding("B", MiddleBounds);
        var bindingC = new MonitorBinding("C", RightBounds);
        var snapshot = new DisplaySnapshot(6, [
            SavedDisplay(Third, RightBounds),
            SavedDisplay(Left, LeftBounds, unavailableReason: SurfaceUnavailableReason.UncertainMapping),
            SavedDisplay(Right, MiddleBounds)]);

        var results = Resolver.ResolveSaved([bindingC, bindingA, bindingB], snapshot);

        Assert.Equal(["C", "A", "B"], results.Select(result => result.BindingId));
        Assert.Equal([MonitorMatchStatus.Resolved, MonitorMatchStatus.Unavailable, MonitorMatchStatus.Resolved],
            results.Select(result => result.Status));
        Assert.Equal([Third], results[0].Candidates);
        Assert.Equal([Left], results[1].Candidates);
        Assert.Equal([Right], results[2].Candidates);
    }

    [Fact]
    public void ResolveSavedReturnsEmptyForEmptyCollection()
    {
        var snapshot = new DisplaySnapshot(1, [SavedDisplay(Left, LeftBounds)]);

        var results = Resolver.ResolveSaved(ImmutableArray.Create<MonitorBinding>(), snapshot);

        Assert.False(results.IsDefault);
        Assert.Empty(results);
    }

    [Fact]
    public void ResolveSavedRejectsInvalidInputsInsteadOfReportingMissing()
    {
        var snapshot = new DisplaySnapshot(1, [SavedDisplay(Left, LeftBounds)]);
        var binding = new MonitorBinding("A", LeftBounds);

        Assert.Throws<ArgumentException>(() => Resolver.ResolveSaved(default, snapshot));
        Assert.Throws<ArgumentException>(() =>
            Resolver.ResolveSaved(ImmutableArray.Create<MonitorBinding>(new MonitorBinding[] { null! }), snapshot));
        Assert.Throws<ArgumentException>(() => Resolver.ResolveSaved([binding, new("A", RightBounds)], snapshot));
        Assert.Throws<ArgumentException>(() => Resolver.ResolveSaved([binding, new("B", LeftBounds)], snapshot));
        Assert.Throws<ArgumentNullException>(() => Resolver.ResolveSaved([binding], null!));
        Assert.Throws<ArgumentException>(() => new MonitorBinding("degenerate", Rect(0, 0, 0, 1080)));
        Assert.Throws<ArgumentException>(() => new MonitorBinding("degenerate", default));
        Assert.Throws<ArgumentException>(() => new MonitorBinding(" ", LeftBounds));
    }

    [Fact]
    public async Task TaskbarOnlyChangePreservesSavedMatchButAdvancesRevision()
    {
        var geometry = new WindowsDisplayGeometry("left", new(0, 0, 1920, 1080), new(0, 0, 1920, 1080),
            new(1920, 1080), 96, false);
        var observations = new WindowsDisplayObservations([geometry], []);
        var source = new WindowsDisplaySource(_ => observations);
        var token = TestContext.Current.CancellationToken;
        var first = await source.GetSnapshotAsync(token);
        var binding = new MonitorBinding("saved", Rect(0, 0, 1920, 1080));
        var firstMatch = Assert.Single(Resolver.ResolveSaved([binding], first));
        Assert.Equal(MonitorMatchStatus.Resolved, firstMatch.Status);

        observations = new([geometry with { WorkArea = new(0, 0, 1920, 1040) }], []);
        var second = await source.GetSnapshotAsync(token);

        Assert.Equal(first.Revision + 1, second.Revision);
        Assert.Equal(first.Displays[0].Bounds, second.Displays[0].Bounds);
        Assert.NotEqual(first.Displays[0].WorkArea, second.Displays[0].WorkArea);
        var secondMatch = Assert.Single(Resolver.ResolveSaved([binding], second));
        Assert.Equal(MonitorMatchStatus.Resolved, secondMatch.Status);
        Assert.Equal(firstMatch.ResolvedDisplay, secondMatch.ResolvedDisplay);
        secondMatch.ValidateFor(binding, second);
    }

    [Fact]
    public void ResolveSavedResultsFeedMonitorSelectionAndSkipMissingBeforeValidation()
    {
        var bindingA = new MonitorBinding("A", LeftBounds);
        var bindingB = new MonitorBinding("B", MiddleBounds);
        var bindingC = new MonitorBinding("C", RightBounds);
        var snapshot = new DisplaySnapshot(8, [SavedDisplay(Left, LeftBounds), SavedDisplay(Third, RightBounds)]);
        var matches = Resolver.ResolveSaved([bindingA, bindingB, bindingC], snapshot);
        Assert.Equal([MonitorMatchStatus.Resolved, MonitorMatchStatus.Missing, MonitorMatchStatus.Resolved],
            matches.Select(match => match.Status));

        var selection = MonitorSelection.Select(snapshot,
            [SavedSettings(bindingA), SavedSettings(bindingB), SavedSettings(bindingC)], matches);
        Assert.Equal(SelectionStatus.Ready, selection.Status);
        Assert.Equal(["A", "C"], selection.Monitors.Select(monitor => monitor.Binding.Id));
        Assert.Equal([Left, Third], selection.Monitors.Select(monitor => monitor.Display));

        var returned = new DisplaySnapshot(9, [
            SavedDisplay(Left, LeftBounds), SavedDisplay(Right, MiddleBounds), SavedDisplay(Third, RightBounds)]);
        var restored = MonitorSelection.Select(returned,
            [SavedSettings(bindingA), SavedSettings(bindingB), SavedSettings(bindingC)],
            Resolver.ResolveSaved([bindingA, bindingB, bindingC], returned));
        Assert.Equal(SelectionStatus.Ready, restored.Status);
        Assert.Equal(["A", "B", "C"], restored.Monitors.Select(monitor => monitor.Binding.Id));

        var unrelated = new DisplaySnapshot(10, [SavedDisplay(Left, Rect(5760, 0, 1920, 1080))]);
        var none = MonitorSelection.Select(unrelated,
            [SavedSettings(bindingA), SavedSettings(bindingB), SavedSettings(bindingC)],
            Resolver.ResolveSaved([bindingA, bindingB, bindingC], unrelated));
        Assert.Equal(SelectionStatus.NoneConnected, none.Status);
        Assert.Empty(none.Monitors);
    }

    [Fact]
    public void ResolveSavedAmbiguousAndUnavailableOutcomesBlockSelectionUnlessDisabled()
    {
        var bindingA = new MonitorBinding("A", LeftBounds);
        var bindingB = new MonitorBinding("B", MiddleBounds);

        var ambiguousSnapshot = new DisplaySnapshot(11, [
            SavedDisplay(Left, LeftBounds), SavedDisplay(new("fixture-a2"), LeftBounds),
            SavedDisplay(Right, MiddleBounds)]);
        var ambiguousMatches = Resolver.ResolveSaved([bindingA, bindingB], ambiguousSnapshot);
        Assert.Equal(MonitorMatchStatus.Ambiguous, ambiguousMatches[0].Status);
        var blocked = MonitorSelection.Select(ambiguousSnapshot,
            [SavedSettings(bindingA), SavedSettings(bindingB)], ambiguousMatches);
        Assert.Equal(SelectionStatus.NeedsInformation, blocked.Status);
        Assert.Equal(FitFindingKind.AmbiguousMonitor, Assert.Single(blocked.Findings).Kind);
        Assert.Empty(blocked.Monitors);
        var usable = MonitorSelection.Select(ambiguousSnapshot,
            [SavedSettings(bindingA, enabled: false), SavedSettings(bindingB)], ambiguousMatches);
        Assert.Equal(SelectionStatus.Ready, usable.Status);
        Assert.Equal([Right], usable.Monitors.Select(monitor => monitor.Display));

        var unavailableSnapshot = new DisplaySnapshot(12, [
            SavedDisplay(Left, LeftBounds),
            SavedDisplay(Right, MiddleBounds, unavailableReason: SurfaceUnavailableReason.UncertainMapping)]);
        var unavailableMatches = Resolver.ResolveSaved([bindingA, bindingB], unavailableSnapshot);
        Assert.Equal(MonitorMatchStatus.Unavailable, unavailableMatches[1].Status);
        var blockedUnavailable = MonitorSelection.Select(unavailableSnapshot,
            [SavedSettings(bindingA), SavedSettings(bindingB)], unavailableMatches);
        Assert.Equal(SelectionStatus.NeedsInformation, blockedUnavailable.Status);
        Assert.Equal(FitFindingKind.UnavailableMonitor, Assert.Single(blockedUnavailable.Findings).Kind);
        Assert.Empty(blockedUnavailable.Monitors);
        var usableUnavailable = MonitorSelection.Select(unavailableSnapshot,
            [SavedSettings(bindingA), SavedSettings(bindingB, enabled: false)], unavailableMatches);
        Assert.Equal(SelectionStatus.Ready, usableUnavailable.Status);
        Assert.Equal([Left], usableUnavailable.Monitors.Select(monitor => monitor.Display));
    }

    private static DesktopRect Rect(double x, double y, double width, double height,
        CoordinateSpace space = CoordinateSpace.WindowsPhysicalPixels) => new(x, y, width, height, space);

    private static DisplayDescriptor SavedDisplay(DisplayId id, DesktopRect bounds, DesktopRect? workArea = null,
        SurfaceUnavailableReason? unavailableReason = null, MonitorIdentityEvidence? evidence = null,
        PixelSize? activePixels = null, double uiScale = 1, bool isPrimary = false, int? number = null,
        string? friendlyName = null) =>
        new(id, evidence ?? new(), bounds, workArea ?? bounds, activePixels ?? new(1920, 1080), uiScale, isPrimary,
            friendlyName, number, unavailableReason);

    private static MonitorSettings SavedSettings(MonitorBinding binding, bool enabled = true) =>
        new(binding, enabled, MonitorPreset.Full, 1040, 739);

    private static MonitorMatchResult AssertUnresolved(EvidenceBinding binding, DisplaySnapshot snapshot, MonitorMatchStatus status)
    {
        var match = Assert.Single(((IMonitorBindingResolver)Resolver).Resolve([binding], snapshot));
        Assert.Equal(binding.Id, match.BindingId);
        Assert.Equal(status, match.Status);
        Assert.Null(match.ResolvedDisplay);
        if (status == MonitorMatchStatus.Missing)
            Assert.Empty(match.Candidates);
        return match;
    }

    private static DisplayDescriptor Display(DisplayId id, MonitorIdentityEvidence evidence)
    {
        var bounds = new DesktopRect(0, 0, 1920, 1080, CoordinateSpace.WindowsPhysicalPixels);
        return new DisplayDescriptor(id, evidence, bounds, bounds, new(1920, 1080), 1, false);
    }
}

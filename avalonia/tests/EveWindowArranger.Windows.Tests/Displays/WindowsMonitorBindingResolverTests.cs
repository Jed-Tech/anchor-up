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

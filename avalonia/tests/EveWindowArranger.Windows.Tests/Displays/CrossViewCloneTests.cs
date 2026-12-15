using System.ComponentModel;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Windows.Displays;
using Xunit;
using static EveWindowArranger.Windows.Displays.WindowsNativeDisplayReader;

namespace EveWindowArranger.Windows.Tests.Displays;

public sealed class CrossViewCloneTests
{
    private const string PrimaryView = @"\\.\DISPLAY1";
    private const string SecondaryView = @"\\.\DISPLAY2";
    private const string VisibleSourceKey = "adapter:source-a";
    private const string ShadowSourceKey = "adapter:source-b";
    private const string VisibleTargetKey = "adapter:target-a";
    private const string ShadowTargetKey = "adapter:target-b";

    private static readonly DesktopMonitor Primary = new(PrimaryView, new(0, 0, 1920, 1080),
        new(0, 0, 1920, 1040), 100, true);
    private static readonly DesktopMonitor Secondary = new(SecondaryView, new(1920, 0, 3840, 1080),
        new(1920, 0, 3840, 1080), 100, false);
    private static readonly MonitorIdentityEvidence VisibleIdentity = PanelIdentity("visible-panel");
    private static readonly MonitorIdentityEvidence ShadowIdentity = PanelIdentity("shadow-panel");
    private static readonly ActivePath VisibleRoute = new(PrimaryView, VisibleSourceKey, VisibleTargetKey,
        Primary.Bounds, true, VisibleIdentity, "Visible panel");
    private static readonly ActivePath ShadowRoute = new(SecondaryView, ShadowSourceKey, ShadowTargetKey,
        Primary.Bounds, true, ShadowIdentity, "Shadow panel");
    private static readonly ActivePath SecondaryRoute = ShadowRoute with { SourceBounds = Secondary.Bounds };
    private static readonly DatabaseTopology CloneTopology = new(2u, [ShadowTargetKey, VisibleTargetKey]);
    private static readonly DatabaseTopology ExtendTopology = new(4u, [VisibleTargetKey, ShadowTargetKey]);

    [Fact]
    public async Task CrossViewCloneWithDatabaseCloneProofJoinsDistinctViewsIntoOnePrimarySurface()
    {
        var traced = JoinWithProof([Primary], [ShadowRoute, VisibleRoute], CloneTopology);
        var geometry = Assert.Single(traced.Observations.Geometry);
        Assert.Null(geometry.UnavailableReason);
        Assert.True(geometry.IsPrimary);
        Assert.Equal(1, geometry.Number);
        Assert.Equal(Primary.Bounds, geometry.Bounds);
        Assert.Equal(Primary.WorkArea, geometry.WorkArea);
        Assert.Equal(new PixelSize(1920, 1080), geometry.ActivePixels);
        Assert.Empty(traced.Observations.Identities);

        var proof = Assert.Single(traced.Proof);
        Assert.Equal(PrimaryView, proof.ViewName);
        Assert.Equal(2, proof.RouteCount);
        Assert.Equal(2, proof.DistinctSourceCount);
        Assert.Equal(geometry.SourceKey, proof.GeometrySourceKey);

        var source = new WindowsDisplaySource(_ => traced.Observations);
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
        var display = Assert.Single(snapshot.Displays);
        Assert.True(display.IsPrimary);
        Assert.Equal(1, display.Number);
        Assert.Equal(Primary.Bounds.ToDesktopRect(), display.Bounds);
        Assert.Equal(Primary.WorkArea.ToDesktopRect(), display.WorkArea);
        Assert.Equal(new PixelSize(1920, 1080), display.ActivePixels);
        Assert.Equal(1, display.UiScale);
        Assert.True(display.IsAvailable);
        Assert.Null(display.UnavailableReason);
        Assert.Equal(new MonitorIdentityEvidence(), display.Identity);
        Assert.Null(display.FriendlyName);

        var resolver = new WindowsMonitorBindingResolver();
        var saved = Assert.Single(resolver.ResolveSaved([SavedBinding("saved-primary", Primary)], snapshot));
        Assert.Equal(MonitorMatchStatus.Resolved, saved.Status);
        Assert.Equal(display.Id, saved.ResolvedDisplay);
        Assert.Empty(resolver.InspectEvidence(new EvidenceBinding("visible", VisibleIdentity), snapshot));
        Assert.Empty(resolver.InspectEvidence(new EvidenceBinding("shadow", ShadowIdentity), snapshot));
    }

    [Fact]
    public async Task ExtendDuplicateExtendReplayAdvancesRevisionsAndRestoresSavedBindings()
    {
        var token = TestContext.Current.CancellationToken;
        var primaryBinding = SavedBinding("primary", Primary);
        var secondaryBinding = SavedBinding("secondary", Secondary);
        var observations = JoinWithProof([Primary, Secondary], [VisibleRoute, SecondaryRoute],
            ExtendTopology).Observations;
        var source = new WindowsDisplaySource(_ => observations);
        var resolver = new WindowsMonitorBindingResolver();

        var extend = await source.GetSnapshotAsync(token);
        Assert.Equal(1, extend.Revision);
        Assert.Equal(2, extend.Displays.Length);
        var extendMatches = resolver.ResolveSaved([primaryBinding, secondaryBinding], extend);
        Assert.All(extendMatches, match => Assert.Equal(MonitorMatchStatus.Resolved, match.Status));
        Assert.Equal(2, extendMatches.Select(match => match.ResolvedDisplay).Distinct().Count());
        extendMatches[0].ValidateFor(primaryBinding, extend);
        extendMatches[1].ValidateFor(secondaryBinding, extend);

        observations = JoinWithProof([Primary], [VisibleRoute, ShadowRoute],
            new DatabaseTopology(2u, [VisibleTargetKey, ShadowTargetKey])).Observations;
        var duplicate = await source.GetSnapshotAsync(token);
        Assert.Equal(2, duplicate.Revision);
        var only = Assert.Single(duplicate.Displays);
        Assert.True(only.IsPrimary);
        Assert.Equal(1, only.Number);
        Assert.True(only.IsAvailable);
        Assert.Equal(new MonitorIdentityEvidence(), only.Identity);
        Assert.Null(only.FriendlyName);
        var duplicateMatches = resolver.ResolveSaved([primaryBinding, secondaryBinding], duplicate);
        Assert.Equal(MonitorMatchStatus.Resolved, duplicateMatches[0].Status);
        Assert.Equal(only.Id, duplicateMatches[0].ResolvedDisplay);
        Assert.Equal(MonitorMatchStatus.Missing, duplicateMatches[1].Status);
        Assert.Empty(duplicateMatches[1].Candidates);
        Assert.Null(duplicateMatches[1].ResolvedDisplay);
        duplicateMatches[0].ValidateFor(primaryBinding, duplicate);
        duplicateMatches[1].ValidateFor(secondaryBinding, duplicate);

        observations = JoinWithProof([Primary], [ShadowRoute, VisibleRoute], CloneTopology).Observations;
        Assert.Same(duplicate, await source.GetSnapshotAsync(token));

        observations = JoinWithProof([Secondary, Primary], [SecondaryRoute, VisibleRoute],
            new DatabaseTopology(4u, [ShadowTargetKey, VisibleTargetKey])).Observations;
        var restored = await source.GetSnapshotAsync(token);
        Assert.Equal(3, restored.Revision);
        Assert.Equal(2, restored.Displays.Length);
        var restoredMatches = resolver.ResolveSaved([primaryBinding, secondaryBinding], restored);
        Assert.All(restoredMatches, match => Assert.Equal(MonitorMatchStatus.Resolved, match.Status));
        Assert.Equal(2, restoredMatches.Select(match => match.ResolvedDisplay).Distinct().Count());
        restoredMatches[0].ValidateFor(primaryBinding, restored);
        restoredMatches[1].ValidateFor(secondaryBinding, restored);
        var restoredPrimary = Assert.Single(restored.Displays, display => display.Number == 1);
        Assert.True(restoredPrimary.IsPrimary);
        Assert.Equal(Primary.Bounds.ToDesktopRect(), restoredPrimary.Bounds);
        var restoredSecondary = Assert.Single(restored.Displays, display => display.Number == 2);
        Assert.False(restoredSecondary.IsPrimary);
        Assert.Equal(Secondary.Bounds.ToDesktopRect(), restoredSecondary.Bounds);

        observations = JoinWithProof([Primary, Secondary], [VisibleRoute, SecondaryRoute],
            ExtendTopology).Observations;
        Assert.Same(restored, await source.GetSnapshotAsync(token));
    }

    [Fact]
    public void CrossViewCloneWithoutExactDatabaseCloneEvidenceStillThrowsUnmatchedView()
    {
        AssertCloneRejection(Assert.Throws<Win32Exception>(() => JoinWithProof([Primary], [VisibleRoute, ShadowRoute])),
            new(["NoDatabaseEvidence"], null, null, null, 2, Primary.Bounds, true,
                [new RouteCheck(Primary.Bounds, true, true, false, false, null),
                 new RouteCheck(Primary.Bounds, true, false, false, false, null)]));
        AssertCloneRejection(Assert.Throws<Win32Exception>(() => JoinWithProof([Primary], [VisibleRoute, ShadowRoute], null)),
            new(["NoDatabaseEvidence"], null, null, null, 2, Primary.Bounds, true,
                [new RouteCheck(Primary.Bounds, true, true, false, false, null),
                 new RouteCheck(Primary.Bounds, true, false, false, false, null)]));
        AssertCloneRejection(Assert.Throws<Win32Exception>(() => JoinWithProof([Primary], [VisibleRoute, ShadowRoute], ExtendTopology)),
            new(["NotClone"], 4u, 2, 2, 2, Primary.Bounds, true,
                [new RouteCheck(Primary.Bounds, true, true, true, false, null),
                 new RouteCheck(Primary.Bounds, true, false, true, false, null)]));
        AssertCloneRejection(Assert.Throws<Win32Exception>(() => JoinWithProof([Primary], [VisibleRoute, ShadowRoute],
            new DatabaseTopology(2u, [VisibleTargetKey, "adapter:target-other"]))),
            new(["TargetSetMismatch"], 2u, 2, 2, 2, Primary.Bounds, true,
                [new RouteCheck(Primary.Bounds, true, true, true, false, null),
                 new RouteCheck(Primary.Bounds, true, false, false, false, null)]));
        AssertCloneRejection(Assert.Throws<Win32Exception>(() => JoinWithProof([Primary], [VisibleRoute, ShadowRoute],
            new DatabaseTopology(2u, [VisibleTargetKey, VisibleTargetKey]))),
            new(["DuplicateDatabaseTarget", "TargetSetMismatch"], 2u, 2, 1, 2, Primary.Bounds, true,
                [new RouteCheck(Primary.Bounds, true, true, true, false, null),
                 new RouteCheck(Primary.Bounds, true, false, false, false, null)]));
        AssertCloneRejection(Assert.Throws<Win32Exception>(() => JoinWithProof([Primary], [VisibleRoute, ShadowRoute],
            new DatabaseTopology(2u, [VisibleTargetKey]))),
            new(["TargetCountMismatch", "TargetSetMismatch"], 2u, 1, 1, 2, Primary.Bounds, true,
                [new RouteCheck(Primary.Bounds, true, true, true, false, null),
                 new RouteCheck(Primary.Bounds, true, false, false, false, null)]));
    }

    [Fact]
    public void CrossViewCloneWithIncoherentLiveRoutesStillThrowsUnmatchedView()
    {
        var conflictingSource = ShadowRoute with { SourceKey = VisibleSourceKey };
        AssertCloneRejection(Assert.Throws<Win32Exception>(() => JoinWithProof([Primary], [VisibleRoute, conflictingSource],
            CloneTopology)),
            new(["ConflictingSourceOwnership"], 2u, 2, 2, 2, Primary.Bounds, true,
                [new RouteCheck(Primary.Bounds, true, true, true, false, null),
                 new RouteCheck(Primary.Bounds, true, false, true, false, null)]));

        var missingMode = ShadowRoute with { SourceBounds = null };
        AssertCloneRejection(Assert.Throws<Win32Exception>(() => JoinWithProof([Primary], [VisibleRoute, missingMode], CloneTopology)),
            new(["MissingSourceMode"], 2u, 2, 2, 2, Primary.Bounds, true,
                [new RouteCheck(Primary.Bounds, true, true, true, false, null),
                 new RouteCheck(null, true, false, true, false, null)]));

        var mismatchedMode = ShadowRoute with { SourceBounds = new WindowsPixelEdges(0, 0, 1280, 720) };
        AssertCloneRejection(Assert.Throws<Win32Exception>(() => JoinWithProof([Primary], [VisibleRoute, mismatchedMode],
            CloneTopology)),
            new(["SourceBoundsMismatch"], 2u, 2, 2, 2, Primary.Bounds, true,
                [new RouteCheck(Primary.Bounds, true, true, true, false, null),
                 new RouteCheck(new WindowsPixelEdges(0, 0, 1280, 720), true, false, true, false, null)]));

        var unavailableTarget = ShadowRoute with { TargetAvailable = false, Identity = null };
        AssertCloneRejection(Assert.Throws<Win32Exception>(() => JoinWithProof([Primary], [VisibleRoute, unavailableTarget],
            CloneTopology)),
            new(["TargetUnavailable"], 2u, 2, 2, 2, Primary.Bounds, true,
                [new RouteCheck(Primary.Bounds, true, true, true, false, null),
                 new RouteCheck(Primary.Bounds, false, false, true, false, null)]));

        AssertCloneRejection(Assert.Throws<Win32Exception>(() => JoinWithProof([Primary with { Primary = false }],
            [VisibleRoute, ShadowRoute], CloneTopology)),
            new(["NotPrimary"], 2u, 2, 2, 2, Primary.Bounds, false,
                [new RouteCheck(Primary.Bounds, true, true, true, false, null),
                 new RouteCheck(Primary.Bounds, true, false, true, false, null)]));

        var simultaneousFirst = new ActivePath(SecondaryView, "adapter:source-shared", "adapter:target-shared",
            new WindowsPixelEdges(0, 0, 1280, 720), false, null, null, SupportsVirtualMode: true);
        var simultaneousSecond = new ActivePath(@"\\.\DISPLAY3", "adapter:source-shared", "adapter:target-shared",
            null, true, null, null);
        AssertCloneRejection(Assert.Throws<Win32Exception>(() => JoinWithProof([Primary with { Primary = false }],
            [simultaneousFirst, simultaneousSecond],
            new DatabaseTopology(4u, ["adapter:target-other", "adapter:target-other", "adapter:target-third"]))),
            new(["NotClone", "TargetCountMismatch", "DuplicateDatabaseTarget", "TargetSetMismatch", "NotPrimary",
                "NoMatchingView", "SourceBoundsMismatch", "DuplicateActiveTarget", "TargetUnavailable", "MissingSourceMode",
                "ConflictingSourceOwnership"], 4u, 3, 2, 1, Primary.Bounds, false,
                [new RouteCheck(new WindowsPixelEdges(0, 0, 1280, 720), false, false, false, true, null),
                 new RouteCheck(null, true, false, false, false, null)]));
    }

    [Fact]
    public void CrossViewCloneWithMultipleMonitorsAndUnmatchedExtraPathStillThrowsUnmatchedView()
    {
        var extraRoute = new ActivePath(@"\\.\DISPLAY3", "adapter:source-c", "adapter:target-c",
            Primary.Bounds, true, PanelIdentity("extra-panel"), "Extra panel");
        AssertCloneRejection(Assert.Throws<Win32Exception>(() => JoinWithProof([Primary, Secondary],
            [VisibleRoute, SecondaryRoute, extraRoute],
            new DatabaseTopology(2u, ["adapter:target-c", VisibleTargetKey]))),
            new(["TargetCountMismatch", "TargetSetMismatch", "ExpectedSingleMonitor"], 2u, 2, 2, 3, null, null,
                [new RouteCheck(Primary.Bounds, true, false, true, false, null),
                 new RouteCheck(Secondary.Bounds, true, false, false, false, null),
                 new RouteCheck(Primary.Bounds, true, false, true, false, null)]));
    }

    [Fact]
    public async Task MatchedIndependentMonitorsNeverCollapseEvenWithStaleDatabaseClone()
    {
        var traced = JoinWithProof([Primary, Secondary], [SecondaryRoute, VisibleRoute], CloneTopology);
        Assert.Equal(2, traced.Observations.Geometry.Length);
        Assert.All(traced.Observations.Geometry, geometry =>
        {
            Assert.Null(geometry.UnavailableReason);
            Assert.NotNull(geometry.Number);
        });
        Assert.Equal(new int?[] { 1, 2 },
            traced.Observations.Geometry.Select(geometry => geometry.Number).OrderBy(number => number));
        Assert.Equal(2, traced.Observations.Identities.Length);
        Assert.Equal(2, traced.Proof.Length);
        Assert.All(traced.Proof, proof =>
        {
            Assert.Equal(1, proof.RouteCount);
            Assert.Equal(1, proof.DistinctSourceCount);
        });
        Assert.Contains(traced.Proof, proof => proof.ViewName == PrimaryView && proof.RouteCount == 1);
        Assert.Contains(traced.Proof, proof => proof.ViewName == SecondaryView && proof.RouteCount == 1);

        var source = new WindowsDisplaySource(_ => traced.Observations);
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.Equal(2, snapshot.Displays.Length);
        Assert.Equal(2, snapshot.Displays.Select(display => display.Id).Distinct().Count());
        var primary = Assert.Single(snapshot.Displays, display => display.Number == 1);
        Assert.True(primary.IsPrimary);
        Assert.Equal(Primary.Bounds.ToDesktopRect(), primary.Bounds);
        Assert.Equal(VisibleIdentity with { LegacyDeviceName = PrimaryView }, primary.Identity);
        var secondary = Assert.Single(snapshot.Displays, display => display.Number == 2);
        Assert.False(secondary.IsPrimary);
        Assert.Equal(Secondary.Bounds.ToDesktopRect(), secondary.Bounds);
        Assert.Equal(ShadowIdentity with { LegacyDeviceName = SecondaryView }, secondary.Identity);

        var matches = new WindowsMonitorBindingResolver().ResolveSaved(
            [SavedBinding("primary", Primary), SavedBinding("secondary", Secondary)], snapshot);
        Assert.All(matches, match => Assert.Equal(MonitorMatchStatus.Resolved, match.Status));
        Assert.Equal(primary.Id, matches[0].ResolvedDisplay);
        Assert.Equal(secondary.Id, matches[1].ResolvedDisplay);
    }

    private static void AssertCloneRejection(Win32Exception error, CloneRejection expected)
    {
        var failure = Assert.IsType<ReadFailure>(error.Data[typeof(ReadFailure)]);
        Assert.Equal("UnmatchedView", failure.Operation);
        var clone = Assert.IsType<CloneRejection>(failure.Rejection);
        Assert.Equal(expected.Reasons, clone.Reasons);
        Assert.Equal(expected.DatabaseTopologyId, clone.DatabaseTopologyId);
        Assert.Equal(expected.DatabaseTargets, clone.DatabaseTargets);
        Assert.Equal(expected.DistinctDatabaseTargets, clone.DistinctDatabaseTargets);
        Assert.Equal(expected.DistinctActiveTargets, clone.DistinctActiveTargets);
        Assert.Equal(expected.DesktopBounds, clone.DesktopBounds);
        Assert.Equal(expected.IsPrimary, clone.IsPrimary);
        Assert.Equal(expected.ActiveRoutes, clone.ActiveRoutes);
    }

    private static MonitorIdentityEvidence PanelIdentity(string devicePath) =>
        new(DevicePath: devicePath, Manufacturer: "1234", Product: "ABCD", Connector: "000A:1");

    private static MonitorBinding SavedBinding(string id, DesktopMonitor monitor) =>
        new(id, monitor.Bounds.ToDesktopRect());
}

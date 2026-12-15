using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Channels;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Windows.Displays;
using Xunit;
using static EveWindowArranger.Windows.Displays.WindowsNativeDisplayReader;

namespace EveWindowArranger.Windows.Tests.Displays;

public sealed class WindowsNativeDisplayTests
{
    private const string PrimaryName = @"\\.\DISPLAY1";
    private static readonly DesktopMonitor Primary = new(PrimaryName, new(0, 0, 1920, 1080),
        new(0, 0, 1920, 1040), 125, true);
    private static readonly MonitorIdentityEvidence Hardware = new(DevicePath: "fixture-path", Manufacturer: "1234", Product: "ABCD");
    private static readonly ActivePath Route = new(PrimaryName, "adapter:source-a", "adapter:target-a", Primary.Bounds, true, Hardware, "Primary panel");

    private static DesktopMonitor Monitor(string name, int x, int y, int width, int height, int scalePercent = 100,
        bool primary = false, int workAreaInsetBottom = 0) =>
        new(name, new(x, y, x + width, y + height), new(x, y, x + width, y + height - workAreaInsetBottom),
            scalePercent, primary);

    private static ActivePath PathFor(DesktopMonitor monitor, string sourceKey = "adapter:source-a",
        string targetKey = "adapter:target-a", MonitorIdentityEvidence? identity = null,
        string? friendlyName = "Panel", bool targetAvailable = true, WindowsPixelEdges? sourceBounds = null,
        bool omitSourceBounds = false) =>
        new(monitor.Name, sourceKey, targetKey, omitSourceBounds ? null : sourceBounds ?? monitor.Bounds,
            targetAvailable, identity ?? Hardware, friendlyName);

    private static MonitorIdentityEvidence PanelIdentity(string devicePath) =>
        new(DevicePath: devicePath, Manufacturer: "1234", Product: "ABCD", Connector: "000A:1");

    private static MonitorBinding SavedBinding(string id, DesktopMonitor monitor) =>
        new(id, monitor.Bounds.ToDesktopRect());

    [Fact]
    public void Win32LayoutsMatchTheirNativeBufferSizes()
    {
        Assert.Equal(72, Marshal.SizeOf<WindowsDisplayApi.PathInfo>());
        Assert.Equal(64, Marshal.SizeOf<WindowsDisplayApi.ModeInfo>());
        Assert.Equal(84, Marshal.SizeOf<WindowsDisplayApi.SourceName>());
        Assert.Equal(420, Marshal.SizeOf<WindowsDisplayApi.TargetName>());
        Assert.Equal(104, Marshal.SizeOf<WindowsDisplayApi.MonitorInfo>());
    }

    [Fact]
    public async Task CloningASourceRetiresItsTargetAndSuppressesPhysicalIdentity()
    {
        var observed = Join([Primary], [Route]);
        var source = new WindowsDisplaySource(_ => observed);
        var token = TestContext.Current.CancellationToken;
        var normal = await source.GetSnapshotAsync(token);
        var original = Assert.Single(normal.Displays);
        Assert.Equal(Hardware with { LegacyDeviceName = PrimaryName }, original.Identity);
        Assert.Equal(1.25, original.UiScale);

        var second = Route with { TargetKey = "adapter:target-b", Identity = new(DevicePath: "mirror") };
        observed = Join([Primary], [Route, second]);
        var cloned = await source.GetSnapshotAsync(token);
        var desktop = Assert.Single(cloned.Displays);
        Assert.Equal(2, cloned.Revision);
        Assert.NotEqual(original.Id, desktop.Id);
        Assert.Equal(original.Bounds, desktop.Bounds);
        Assert.Equal(new MonitorIdentityEvidence(), desktop.Identity);
        Assert.Null(desktop.FriendlyName);
        Assert.Null(desktop.UnavailableReason);
        Assert.Equal(1, desktop.Number);
        var resolver = new WindowsMonitorBindingResolver();
        var savedClone = Assert.Single(resolver.ResolveSaved([SavedBinding("saved-primary", Primary)], cloned));
        Assert.Equal(MonitorMatchStatus.Resolved, savedClone.Status);
        Assert.Equal(desktop.Id, savedClone.ResolvedDisplay);
        var binding = new EvidenceBinding("original", original.Identity);
        Assert.Empty(resolver.InspectEvidence(binding, cloned));
        Assert.Equal(MonitorMatchStatus.Missing, Assert.Single(resolver.Resolve([binding], cloned)).Status);

        observed = Join([Primary], [second, Route]);
        Assert.Same(cloned, await source.GetSnapshotAsync(token));
    }

    [Fact]
    public void RepeatingOneRouteCannotConfirmAMirror()
    {
        var observed = Join([Primary], [Route, Route]);
        Assert.Equal(SurfaceUnavailableReason.UncertainMapping, Assert.Single(observed.Geometry).UnavailableReason);
    }

    [Fact]
    public async Task SharedSourceCloneIsOneAvailableSurfaceWithRedactedProof()
    {
        var second = Route with { TargetKey = "adapter:target-b", Identity = PanelIdentity("mirror-b") };
        var third = Route with { TargetKey = "adapter:target-c", Identity = PanelIdentity("mirror-c") };
        var traced = JoinWithProof([Primary], [third, Route, second]);
        var geometry = Assert.Single(traced.Observations.Geometry);
        Assert.Null(geometry.UnavailableReason);
        Assert.Equal(1, geometry.Number);
        Assert.Empty(traced.Observations.Identities);

        var proof = Assert.Single(traced.Proof);
        Assert.Equal(PrimaryName, proof.ViewName);
        Assert.Equal(3, proof.RouteCount);
        Assert.Equal(1, proof.DistinctSourceCount);
        Assert.Equal(geometry.SourceKey, proof.GeometrySourceKey);

        var source = new WindowsDisplaySource(_ => traced.Observations);
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
        var display = Assert.Single(snapshot.Displays);
        Assert.Equal(new MonitorIdentityEvidence(), display.Identity);
        Assert.Null(display.FriendlyName);
        var saved = Assert.Single(new WindowsMonitorBindingResolver()
            .ResolveSaved([SavedBinding("saved-primary", Primary)], snapshot));
        Assert.Equal(MonitorMatchStatus.Resolved, saved.Status);
        Assert.Equal(display.Id, saved.ResolvedDisplay);
    }

    [Fact]
    public async Task SharedViewAcrossDifferentSourcesIsOneSurfaceWithoutPanelIdentity()
    {
        var mirror = Route with
        {
            SourceKey = "adapter:source-b", TargetKey = "adapter:target-b",
            Identity = PanelIdentity("mirror-panel"), FriendlyName = "Mirror panel"
        };
        var traced = JoinWithProof([Primary], [mirror, Route]);
        var geometry = Assert.Single(traced.Observations.Geometry);
        Assert.Null(geometry.UnavailableReason);
        Assert.Equal(1, geometry.Number);
        Assert.Empty(traced.Observations.Identities);

        var proof = Assert.Single(traced.Proof);
        Assert.Equal(PrimaryName, proof.ViewName);
        Assert.Equal(2, proof.RouteCount);
        Assert.Equal(2, proof.DistinctSourceCount);
        Assert.Equal(geometry.SourceKey, proof.GeometrySourceKey);

        var source = new WindowsDisplaySource(_ => traced.Observations);
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
        var display = Assert.Single(snapshot.Displays);
        Assert.Equal(new MonitorIdentityEvidence(), display.Identity);
        Assert.Null(display.FriendlyName);
        var resolver = new WindowsMonitorBindingResolver();
        Assert.Empty(resolver.InspectEvidence(new EvidenceBinding("original", Hardware), snapshot));
        var saved = Assert.Single(resolver.ResolveSaved([SavedBinding("saved-primary", Primary)], snapshot));
        Assert.Equal(MonitorMatchStatus.Resolved, saved.Status);
        Assert.Equal(display.Id, saved.ResolvedDisplay);
    }

    [Fact]
    public async Task SharedViewWithoutSourceModesDoesNotProveSelectableMirror()
    {
        var first = Route with { SourceBounds = null };
        var second = first with { SourceKey = "adapter:source-b", TargetKey = "adapter:target-b" };
        var observed = Join([Primary], [first, second]);
        var source = new WindowsDisplaySource(_ => observed);
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
        var match = Assert.Single(new WindowsMonitorBindingResolver()
            .ResolveSaved([SavedBinding("saved-primary", Primary)], snapshot));
        Assert.Equal(MonitorMatchStatus.Unavailable, match.Status);
        Assert.Equal(SurfaceUnavailableReason.UncertainMapping, match.UnavailableReason);
    }

    [Fact]
    public void SharedViewWithContradictorySourceGeometryIsTornNotMerged()
    {
        var incoherent = Route with
        {
            SourceKey = "adapter:source-b", TargetKey = "adapter:target-b",
            SourceBounds = new(0, 0, 1280, 720)
        };
        Assert.Throws<Win32Exception>(() => Join([Primary], [Route, incoherent]));
    }

    [Fact]
    public async Task SameTargetClaimedByTwoSourcesInOneViewIsUncertain()
    {
        var claimant = Route with
        {
            SourceKey = "adapter:source-b", Identity = PanelIdentity("other-claimant")
        };
        var traced = JoinWithProof([Primary], [Route, claimant]);
        var geometry = Assert.Single(traced.Observations.Geometry);
        Assert.Equal(SurfaceUnavailableReason.UncertainMapping, geometry.UnavailableReason);
        Assert.Equal(1, geometry.Number);
        Assert.Empty(traced.Observations.Identities);
        var proof = Assert.Single(traced.Proof);
        Assert.Equal(2, proof.RouteCount);
        Assert.Equal(2, proof.DistinctSourceCount);
        Assert.Equal(geometry.SourceKey, proof.GeometrySourceKey);

        var source = new WindowsDisplaySource(_ => traced.Observations);
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
        var saved = Assert.Single(new WindowsMonitorBindingResolver()
            .ResolveSaved([SavedBinding("saved-primary", Primary)], snapshot));
        Assert.Equal(MonitorMatchStatus.Unavailable, saved.Status);
        Assert.Equal(SurfaceUnavailableReason.UncertainMapping, saved.UnavailableReason);
        Assert.Equal(Assert.Single(snapshot.Displays).Id, saved.Candidates[0]);
    }

    [Fact]
    public async Task DistinctCoincidentViewsNeverCollapseAndExactSavedMatchIsAmbiguous()
    {
        var other = Primary with { Name = @"\\.\DISPLAY2", Primary = false };
        var otherPath = PathFor(other, sourceKey: "other-adapter:source-b", targetKey: "other-adapter:target-b",
            identity: PanelIdentity("other-path"), friendlyName: "Other panel");

        var observed = Join([Primary, other], [Route, otherPath]);
        Assert.Equal(2, observed.Geometry.Length);
        Assert.All(observed.Geometry, geometry =>
        {
            Assert.Null(geometry.UnavailableReason);
            Assert.Equal(Primary.Bounds, geometry.Bounds);
        });
        Assert.Equal(new int?[] { 1, 2 }, observed.Geometry.Select(geometry => geometry.Number).OrderBy(number => number));
        Assert.Empty(observed.Identities);

        var source = new WindowsDisplaySource(_ => observed);
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.Equal(2, snapshot.Displays.Length);
        Assert.Equal(2, snapshot.Displays.Select(display => display.Id).Distinct().Count());
        var saved = Assert.Single(new WindowsMonitorBindingResolver()
            .ResolveSaved([SavedBinding("saved-primary", Primary)], snapshot));
        Assert.Equal(MonitorMatchStatus.Ambiguous, saved.Status);
        Assert.Equal(
            snapshot.Displays.Select(display => display.Id).OrderBy(id => id.Value, StringComparer.Ordinal),
            saved.Candidates.OrderBy(id => id.Value, StringComparer.Ordinal));
    }

    [Fact]
    public void DistinctViewsWithSimilarGeometryStaySeparateWithIdentity()
    {
        var other = Monitor(@"\\.\DISPLAY2", 1920, 0, 1920, 1080, scalePercent: 125);
        var otherPath = PathFor(other, sourceKey: "other-adapter:source-b", targetKey: "other-adapter:target-b",
            identity: PanelIdentity("other-path"), friendlyName: "Other panel");

        var observed = Join([Primary, other], [Route, otherPath]);
        Assert.Equal(2, observed.Geometry.Length);
        Assert.All(observed.Geometry, geometry => Assert.Null(geometry.UnavailableReason));
        Assert.Equal(new int?[] { 1, 2 }, observed.Geometry.Select(geometry => geometry.Number).OrderBy(number => number));
        Assert.Equal(2, observed.Identities.Length);
    }

    [Fact]
    public void RejectsATornGeometryJoinAndRetainsGeometryWhenTargetEvidenceIsUnavailable()
    {
        Assert.Throws<Win32Exception>(() => Join([Primary], [Route with { SourceBounds = new(0, 0, 1280, 720) }]));
        Assert.Throws<Win32Exception>(() => Join([Primary], [Route with { SourceName = "unmatched" }]));
        Assert.Throws<Win32Exception>(() => Join([Primary, Primary with { Name = PrimaryName.ToLowerInvariant() }], [Route]));

        var unknown = Join([Primary], [Route with { Identity = null }]);
        var geometry = Assert.Single(unknown.Geometry);
        Assert.Null(geometry.UnavailableReason);
        Assert.Equal(1, geometry.Number);
        Assert.Empty(unknown.Identities);
    }

    [Theory]
    [InlineData(@"\\.\DISPLAY1", 1)]
    [InlineData(@"\\.\DISPLAY12", 12)]
    [InlineData(@"\\.\display3", 3)]
    [InlineData(@"\\.\DISPLAY01", 1)]
    [InlineData(@"\\.\DISPLAY2147483647", 2147483647)]
    [InlineData(@"\\.\DISPLAY0", 0)]
    [InlineData(@"\\.\DISPLAY00", 0)]
    [InlineData(@"\\.\DISPLAY", 0)]
    [InlineData(@"\\.\DISPLAYX", 0)]
    [InlineData(@"\\.\DISPLAY1A", 0)]
    [InlineData(@"\\.\DISPLAY-1", 0)]
    [InlineData(@"\\.\DISPLAY+1", 0)]
    [InlineData(@"\\.\DISPLAY 1", 0)]
    [InlineData(@"DISPLAY1", 0)]
    [InlineData(@"\\.\DISPLAY2147483648", 0)]
    [InlineData(@"\\.\DISPLAY9999999999", 0)]
    [InlineData("virtual-display", 0)]
    public void ViewNumbersAreStrictPositiveDecimalSuffixesWithoutEnumerationFallback(string viewName, int expectedNumber)
    {
        var monitor = Monitor(viewName, 0, 0, 800, 600);
        var geometry = Assert.Single(Join([monitor], [PathFor(monitor)]).Geometry);
        Assert.Equal(expectedNumber == 0 ? null : expectedNumber, geometry.Number);
    }

    [Fact]
    public void CollidingViewNumbersStayNullForEveryCollidingView()
    {
        var canonical = Monitor(@"\\.\DISPLAY1", 0, 0, 800, 600);
        var leadingZero = Monitor(@"\\.\DISPLAY01", 800, 0, 800, 600);
        var observed = Join([canonical, leadingZero],
            [PathFor(canonical), PathFor(leadingZero, sourceKey: "adapter:source-b", targetKey: "adapter:target-b",
                identity: PanelIdentity("leading-zero-path"))]);

        Assert.Equal(2, observed.Geometry.Length);
        Assert.All(observed.Geometry, geometry =>
        {
            Assert.Null(geometry.Number);
            Assert.Null(geometry.UnavailableReason);
        });
        Assert.Equal(2, observed.Identities.Length);
    }

    [Fact]
    public async Task UnavailableTargetAndMissingModeSurfaceUncertaintyOnOnlyTheAffectedView()
    {
        var other = Monitor(@"\\.\DISPLAY2", 1920, 0, 1920, 1080, scalePercent: 150);
        var otherPath = PathFor(other, sourceKey: "other-adapter:source-b", targetKey: "other-adapter:target-b",
            identity: PanelIdentity("other-path"), friendlyName: "Other panel");
        var affectedPath = Route with { TargetAvailable = false, Identity = null };

        var observed = Join([Primary, other], [affectedPath, otherPath]);
        var affected = Assert.Single(observed.Geometry, geometry => geometry.Number == 1);
        Assert.Equal(SurfaceUnavailableReason.UncertainMapping, affected.UnavailableReason);
        Assert.Equal(new PixelSize(1920, 1080), affected.ActivePixels);
        var neighbor = Assert.Single(observed.Geometry, geometry => geometry.Number == 2);
        Assert.Null(neighbor.UnavailableReason);
        var identity = Assert.Single(observed.Identities);
        Assert.Equal(@"\\.\DISPLAY2", identity.Evidence.LegacyDeviceName);

        var source = new WindowsDisplaySource(_ => observed);
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
        var resolver = new WindowsMonitorBindingResolver();
        var results = resolver.ResolveSaved([SavedBinding("primary", Primary), SavedBinding("other", other)], snapshot);
        var primaryResult = Assert.Single(results, result => result.BindingId == "primary");
        Assert.Equal(MonitorMatchStatus.Unavailable, primaryResult.Status);
        Assert.Equal(SurfaceUnavailableReason.UncertainMapping, primaryResult.UnavailableReason);
        var otherResult = Assert.Single(results, result => result.BindingId == "other");
        Assert.Equal(MonitorMatchStatus.Resolved, otherResult.Status);
        var neighborCandidate = Assert.Single(resolver.InspectEvidence(new EvidenceBinding("original", Hardware), snapshot));
        Assert.Equal(otherResult.ResolvedDisplay, neighborCandidate.DisplayId);
        Assert.Equal(MonitorEvidenceMatch.Model, neighborCandidate.Matches);

        var missingMode = Join([Primary], [Route with { SourceBounds = null }]);
        var missingGeometry = Assert.Single(missingMode.Geometry);
        Assert.Equal(SurfaceUnavailableReason.UncertainMapping, missingGeometry.UnavailableReason);
        Assert.Equal(new PixelSize(1920, 1080), missingGeometry.ActivePixels);
        Assert.Empty(missingMode.Identities);
    }

    [Fact]
    public async Task ContradictoryOwnershipAcrossViewsMarksOnlyAffectedViewsUncertain()
    {
        var first = Monitor(@"\\.\DISPLAY1", 0, 0, 1000, 800);
        var second = Monitor(@"\\.\DISPLAY2", 1000, 0, 1000, 800);
        var third = Monitor(@"\\.\DISPLAY3", 2000, 0, 1000, 800);
        var thirdPath = PathFor(third, sourceKey: "adapter:source-c", targetKey: "adapter:target-c",
            identity: PanelIdentity("third-path"), friendlyName: "Third panel");

        var sharedTarget = Join([first, second, third],
            [PathFor(first, sourceKey: "adapter:source-a", targetKey: "adapter:target-shared", identity: PanelIdentity("first-path")),
             PathFor(second, sourceKey: "adapter:source-b", targetKey: "adapter:target-shared", identity: PanelIdentity("second-path")),
             thirdPath]);
        AssertUncertainNeighbors(sharedTarget, third);

        var sharedSource = Join([first, second, third],
            [PathFor(first, sourceKey: "adapter:source-shared", targetKey: "adapter:target-a", identity: PanelIdentity("first-path")),
             PathFor(second, sourceKey: "adapter:source-shared", targetKey: "adapter:target-b", identity: PanelIdentity("second-path")),
             thirdPath]);
        AssertUncertainNeighbors(sharedSource, third);

        var source = new WindowsDisplaySource(_ => sharedTarget);
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
        var results = new WindowsMonitorBindingResolver().ResolveSaved(
            [SavedBinding("first", first), SavedBinding("second", second), SavedBinding("third", third)], snapshot);
        Assert.Equal(MonitorMatchStatus.Unavailable, results[0].Status);
        Assert.Equal(SurfaceUnavailableReason.UncertainMapping, results[0].UnavailableReason);
        Assert.Equal(MonitorMatchStatus.Unavailable, results[1].Status);
        Assert.Equal(SurfaceUnavailableReason.UncertainMapping, results[1].UnavailableReason);
        Assert.Equal(MonitorMatchStatus.Resolved, results[2].Status);
    }

    private static void AssertUncertainNeighbors(WindowsDisplayObservations observed, DesktopMonitor third)
    {
        Assert.Equal(SurfaceUnavailableReason.UncertainMapping,
            Assert.Single(observed.Geometry, geometry => geometry.Number == 1).UnavailableReason);
        Assert.Equal(SurfaceUnavailableReason.UncertainMapping,
            Assert.Single(observed.Geometry, geometry => geometry.Number == 2).UnavailableReason);
        Assert.Null(Assert.Single(observed.Geometry, geometry => geometry.Number == 3).UnavailableReason);
        var identity = Assert.Single(observed.Identities);
        Assert.Equal(third.Name, identity.Evidence.LegacyDeviceName);
    }

    [Fact]
    public async Task MissingEdidAloneDoesNotMakeASurfaceUncertainOrSuppressItsIdentity()
    {
        var withoutEdid = new MonitorIdentityEvidence(DevicePath: "panel-path", Connector: "000A:1");
        var observed = Join([Primary], [Route with { Identity = withoutEdid, FriendlyName = "No EDID panel" }]);

        var geometry = Assert.Single(observed.Geometry);
        Assert.Null(geometry.UnavailableReason);
        Assert.Equal(1, geometry.Number);
        var identity = Assert.Single(observed.Identities);
        Assert.Equal(withoutEdid with { LegacyDeviceName = PrimaryName }, identity.Evidence);
        Assert.Equal("No EDID panel", identity.FriendlyName);

        var source = new WindowsDisplaySource(_ => observed);
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
        var resolver = new WindowsMonitorBindingResolver();
        var candidate = Assert.Single(resolver.InspectEvidence(
            new EvidenceBinding("saved", new MonitorIdentityEvidence(DevicePath: "panel-path", Connector: "000A:1")), snapshot));
        Assert.Equal(MonitorEvidenceMatch.DevicePath | MonitorEvidenceMatch.Connector, candidate.Matches);
        var saved = Assert.Single(resolver.ResolveSaved([SavedBinding("saved-primary", Primary)], snapshot));
        Assert.Equal(MonitorMatchStatus.Resolved, saved.Status);
    }

    [Fact]
    public async Task SignedPortraitMixedScaleViewsKeepSourceGeometryAndResolveExactly()
    {
        var monitors = new[]
        {
            Monitor(@"\\.\DISPLAY1", 0, 0, 1920, 1080, scalePercent: 125, primary: true, workAreaInsetBottom: 40),
            Monitor(@"\\.\DISPLAY2", -1080, 0, 1080, 1920, scalePercent: 150, workAreaInsetBottom: 40),
            Monitor(@"\\.\DISPLAY3", 1920, -300, 1200, 1600, scalePercent: 175, workAreaInsetBottom: 30),
            Monitor(@"\\.\DISPLAY4", 500, 1080, 1600, 900)
        };
        var paths = monitors.Select((monitor, index) => PathFor(monitor,
            sourceKey: $"adapter:source-{index + 1}", targetKey: $"adapter:target-{index + 1}",
            identity: PanelIdentity($"panel-{index + 1}"), friendlyName: $"Panel {index + 1}")).ToArray();
        var source = new WindowsDisplaySource(_ => Join([.. monitors], [.. paths]));
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);

        Assert.Equal(4, snapshot.Displays.Length);
        for (var index = 0; index < monitors.Length; index++)
        {
            var monitor = monitors[index];
            var display = Assert.Single(snapshot.Displays, candidate => candidate.Number == index + 1);
            Assert.Equal(monitor.Bounds.ToDesktopRect(), display.Bounds);
            Assert.Equal(monitor.WorkArea.ToDesktopRect(), display.WorkArea);
            Assert.Equal(new PixelSize(monitor.Bounds.Right - monitor.Bounds.Left,
                monitor.Bounds.Bottom - monitor.Bounds.Top), display.ActivePixels);
            Assert.Equal(monitor.ScalePercent / 100d, display.UiScale);
            Assert.Equal(monitor.Primary, display.IsPrimary);
            Assert.Equal(monitor.Name, display.Identity.LegacyDeviceName);
            Assert.Equal($"Panel {index + 1}", display.FriendlyName);
            Assert.True(display.IsAvailable);
        }

        var resolver = new WindowsMonitorBindingResolver();
        var bindings = monitors.Select((monitor, index) => SavedBinding($"saved-{index + 1}", monitor)).ToArray();
        var results = resolver.ResolveSaved([.. bindings], snapshot);
        for (var index = 0; index < monitors.Length; index++)
        {
            Assert.Equal(MonitorMatchStatus.Resolved, results[index].Status);
            Assert.Equal(Assert.Single(snapshot.Displays, display => display.Number == index + 1).Id,
                results[index].ResolvedDisplay);
        }

        var changedWidth = Assert.Single(resolver.ResolveSaved(
            [new MonitorBinding("changed", new DesktopRect(-1080, 0, 1079, 1920, CoordinateSpace.WindowsPhysicalPixels))], snapshot));
        Assert.Equal(MonitorMatchStatus.Missing, changedWidth.Status);
        var otherSpace = Assert.Single(resolver.ResolveSaved(
            [new MonitorBinding("other-space", new DesktopRect(0, 0, 1920, 1080, CoordinateSpace.MacDesktopPoints))], snapshot));
        Assert.Equal(MonitorMatchStatus.Missing, otherSpace.Status);
    }

    [Fact]
    public async Task EmptyAndGeneratedInventoriesKeepArbitraryCounts()
    {
        var empty = JoinWithProof([], []);
        Assert.Empty(empty.Observations.Geometry);
        Assert.Empty(empty.Observations.Identities);
        Assert.Empty(empty.Proof);

        var monitors = Enumerable.Range(1, 5)
            .Select(index => Monitor($@"\\.\DISPLAY{index}", (index - 1) * 1000, 0, 1000, 600)).ToArray();
        var paths = monitors.Select((monitor, index) => PathFor(monitor,
            sourceKey: $"adapter:source-{index + 1}", targetKey: $"adapter:target-{index + 1}",
            identity: PanelIdentity($"panel-{index + 1}"))).ToArray();
        var observed = Join([.. monitors], [.. paths]);
        Assert.Equal(5, observed.Geometry.Length);
        Assert.Equal(new int?[] { 1, 2, 3, 4, 5 }, observed.Geometry.Select(geometry => geometry.Number).OrderBy(number => number));
        Assert.All(observed.Geometry, geometry => Assert.Null(geometry.UnavailableReason));
        Assert.Equal(5, observed.Identities.Length);

        var source = new WindowsDisplaySource(_ => observed);
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.Equal(5, snapshot.Displays.Length);
    }

    [Fact]
    public async Task AvailabilityLossAdvancesRevisionAndChangesTheSavedOutcome()
    {
        var observations = Join([Primary], [Route]);
        var source = new WindowsDisplaySource(_ => observations);
        var token = TestContext.Current.CancellationToken;
        var resolver = new WindowsMonitorBindingResolver();
        var original = await source.GetSnapshotAsync(token);
        Assert.Equal(MonitorMatchStatus.Resolved,
            Assert.Single(resolver.ResolveSaved([SavedBinding("saved", Primary)], original)).Status);

        observations = Join([Primary], [Route with { TargetAvailable = false, Identity = null }]);
        var unavailable = await source.GetSnapshotAsync(token);
        var unavailableDisplay = Assert.Single(unavailable.Displays);
        Assert.Equal(original.Revision + 1, unavailable.Revision);
        Assert.NotEqual(Assert.Single(original.Displays).Id, unavailableDisplay.Id);
        Assert.Equal(SurfaceUnavailableReason.UncertainMapping, unavailableDisplay.UnavailableReason);
        Assert.Equal(new MonitorIdentityEvidence(), unavailableDisplay.Identity);
        var unavailableResult = Assert.Single(resolver.ResolveSaved([SavedBinding("saved", Primary)], unavailable));
        Assert.Equal(MonitorMatchStatus.Unavailable, unavailableResult.Status);
        Assert.Equal(SurfaceUnavailableReason.UncertainMapping, unavailableResult.UnavailableReason);

        observations = Join([Primary], [Route]);
        var restored = await source.GetSnapshotAsync(token);
        Assert.Equal(unavailable.Revision + 1, restored.Revision);
        Assert.NotEqual(unavailableDisplay.Id, Assert.Single(restored.Displays).Id);
        Assert.Equal(MonitorMatchStatus.Resolved,
            Assert.Single(resolver.ResolveSaved([SavedBinding("saved", Primary)], restored)).Status);
    }

    [Fact]
    public async Task RouteAndMonitorReorderPreserveSnapshotAndProof()
    {
        var other = Monitor(@"\\.\DISPLAY2", 1920, 0, 1920, 1080, scalePercent: 150);
        var otherPath = PathFor(other, sourceKey: "other-adapter:source-b", targetKey: "other-adapter:target-b",
            identity: PanelIdentity("other-path"), friendlyName: "Other panel");
        var observations = Join([Primary, other], [Route, otherPath]);
        var source = new WindowsDisplaySource(_ => observations);
        var token = TestContext.Current.CancellationToken;
        var snapshot = await source.GetSnapshotAsync(token);

        observations = Join([other, Primary], [otherPath, Route]);
        Assert.Same(snapshot, await source.GetSnapshotAsync(token));

        var first = JoinWithProof([Primary, other], [Route, otherPath]).Proof;
        var second = JoinWithProof([other, Primary], [otherPath, Route]).Proof;
        Assert.Equal(first.OrderBy(proof => proof.ViewName, StringComparer.Ordinal),
            second.OrderBy(proof => proof.ViewName, StringComparer.Ordinal));
    }

    [Fact]
    public void ProofStaysInternalRedactedAndOffTheSharedObservationsContract()
    {
        var mirror = Route with { SourceKey = "adapter:source-b", TargetKey = "adapter:target-b" };
        var traced = JoinWithProof([Primary], [Route, mirror]);

        var propertyNames = typeof(ViewProof).GetProperties().Select(property => property.Name)
            .OrderBy(name => name, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "DistinctSourceCount", "GeometrySourceKey", "RouteCount", "ViewName" }, propertyNames);
        Assert.Null(typeof(WindowsDisplayObservations).GetProperty("Proof"));
        Assert.Null(typeof(WindowsDisplayObservations).GetProperty("ViewProof"));
        var proof = Assert.Single(traced.Proof);
        Assert.Contains(traced.Observations.Geometry, geometry => geometry.SourceKey == proof.GeometrySourceKey);
    }

    [Fact]
    public async Task ReplacingAPanelOnTheSameRouteRetiresTheOldDisplayId()
    {
        var observations = Join([Primary], [Route]);
        var source = new WindowsDisplaySource(_ => observations);
        var token = TestContext.Current.CancellationToken;
        var original = await source.GetSnapshotAsync(token);

        observations = Join([Primary], [Route with { Identity = Hardware with { DevicePath = "replacement" } }]);
        var replacement = await source.GetSnapshotAsync(token);

        Assert.Equal(original.Revision + 1, replacement.Revision);
        Assert.NotEqual(Assert.Single(original.Displays).Id, Assert.Single(replacement.Displays).Id);
    }

    [Fact]
    public async Task PollingInvalidatesThenRecoversWithoutExplicitRefresh()
    {
        WindowsDisplayObservations? observations = Join([Primary], [Route]);
        var source = new WindowsDisplaySource(_ => Volatile.Read(ref observations) ?? throw new Win32Exception(5),
            TimeSpan.FromMilliseconds(20));
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        var initial = await source.GetSnapshotAsync(timeout.Token);
        var changes = Channel.CreateUnbounded<DisplaySnapshot>();
        var failures = Channel.CreateUnbounded<int>();
        var failureCount = 0;
        using var subscription = source.Subscribe(
            snapshot => changes.Writer.TryWrite(snapshot),
            () => failures.Writer.TryWrite(Interlocked.Increment(ref failureCount)));
        var disposedCalls = new List<DisplaySnapshot>();
        using var disposed = source.Subscribe(disposedCalls.Add);
        disposed.Dispose();

        Volatile.Write(ref observations, null);
        Assert.Equal(1, await failures.Reader.ReadAsync(timeout.Token));
        Assert.False(changes.Reader.TryRead(out _));
        await Assert.ThrowsAsync<Win32Exception>(() => source.GetSnapshotAsync(timeout.Token));
        Assert.False(failures.Reader.TryRead(out _));

        Volatile.Write(ref observations, Join([Primary], [Route]));
        var recovered = await changes.Reader.ReadAsync(timeout.Token);
        Assert.Same(initial, recovered);
        Assert.Equal(initial.Revision, recovered.Revision);
        Assert.Equal(initial.Displays[0].Id, Assert.Single(recovered.Displays).Id);
        Assert.Empty(disposedCalls);

        Volatile.Write(ref observations, null);
        Assert.Equal(2, await failures.Reader.ReadAsync(timeout.Token));
        Volatile.Write(ref observations, Join([], []));
        var empty = await changes.Reader.ReadAsync(timeout.Token);
        Assert.Empty(empty.Displays);
        Assert.Equal(initial.Revision + 1, empty.Revision);
        Assert.False(failures.Reader.TryRead(out _));
        Assert.Empty(disposedCalls);
    }

    [Fact]
    public async Task ReadsAndRecordsTheActiveWindowsDesktop()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("EVE_MONITOR_NATIVE_EVIDENCE") == "1",
            "Set EVE_MONITOR_NATIVE_EVIDENCE=1 to read the active Windows desktop.");
        var root = Environment.GetEnvironmentVariable("EVE_FOUNDATION_TEST_ROOT");
        Assert.False(string.IsNullOrWhiteSpace(root));
        var token = TestContext.Current.CancellationToken;
        var sequence = Environment.GetEnvironmentVariable("EVE_MONITOR_SEQUENCE") == "1";
        var capture = new MonitorSequenceCapture(root!, WindowsNativeDisplayReader.ReadWithProof,
            stageTimeout: sequence ? TimeSpan.FromMinutes(1) : null,
            databaseTopology: sequence ? MonitorSequenceCapture.ReadDatabaseTopology : null);
        if (!sequence)
        {
            var captured = await capture.ReadStableAsync(token);
            Assert.NotEmpty(captured.Snapshot.Displays);
            Assert.Single(captured.Snapshot.Displays, display => display.IsPrimary);
            Assert.Empty(captured.AlignmentFailures);
            Assert.All(captured.Displays, display =>
            {
                Assert.Equal(CoordinateSpace.WindowsPhysicalPixels, display.Bounds.Space);
                Assert.True(display.Bounds.Contains(display.WorkArea));
                Assert.Equal(display.Bounds.Width, display.ActivePixels.Width);
                Assert.Equal(display.Bounds.Height, display.ActivePixels.Height);
                Assert.True(display.UiScale > 0);
            });
            var evidence = new { OS = Environment.OSVersion.VersionString,
                CoordinateSpace = "WindowsPhysicalPixels", captured.Snapshot.Revision,
                RepeatedRevision = captured.Snapshot.Revision, Displays = captured.Displays };
            await File.WriteAllTextAsync(Path.Combine(root!, "native-displays.json"),
                JsonSerializer.Serialize(evidence, new JsonSerializerOptions { WriteIndented = true }), token);
            return;
        }

        var preliminary = await capture.ReadStableAsync(token);
        var bindings = MonitorSequenceCapture.OriginalBindings(preliminary.Snapshot);
        var extend = await capture.WaitForStageAsync(MonitorSequenceStage.Extend, bindings, null, token);
        var duplicate = await capture.WaitForStageAsync(MonitorSequenceStage.Duplicate, bindings,
            extend.Snapshot.Revision, token);
        _ = await capture.WaitForStageAsync(MonitorSequenceStage.ExtendRestored, bindings,
            duplicate.Snapshot.Revision, token);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MonitorSequenceCapturesExtendDuplicateAndExtendRestored(bool crossView)
    {
        var root = NewSequenceRoot();
        try
        {
            var extendJoin = SequenceExtend();
            var current = extendJoin;
            var capture = new MonitorSequenceCapture(root, _ => current,
                TimeSpan.FromMilliseconds(1), TimeSpan.FromSeconds(2));
            var token = TestContext.Current.CancellationToken;
            var preliminary = await capture.ReadStableAsync(token);
            var bindings = MonitorSequenceCapture.OriginalBindings(preliminary.Snapshot);
            var extend = await capture.WaitForStageAsync(MonitorSequenceStage.Extend, bindings, null, token);
            Assert.Equal(2, extend.Displays.Length);

            var duplicateJoin = SequenceDuplicate(crossView);
            current = duplicateJoin;
            var duplicate = await capture.WaitForStageAsync(MonitorSequenceStage.Duplicate, bindings,
                extend.Snapshot.Revision, token);
            Assert.Equal(2, Assert.Single(duplicate.Displays).RouteCount);
            Assert.Equal(crossView, duplicate.Displays[0].CrossViewClone);
            Assert.Equal(crossView ? 2 : 1, duplicate.Displays[0].DistinctSourceCount);
            Assert.True(duplicate.Snapshot.Revision > extend.Snapshot.Revision);

            var restoredJoin = SequenceExtend();
            current = restoredJoin;
            var restored = await capture.WaitForStageAsync(MonitorSequenceStage.ExtendRestored, bindings,
                duplicate.Snapshot.Revision, token);
            Assert.Equal(2, restored.Displays.Length);
            Assert.True(restored.Snapshot.Revision > duplicate.Snapshot.Revision);

            var extendJson = await File.ReadAllTextAsync(Path.Combine(root, "extend.json"), token);
            var duplicateJson = await File.ReadAllTextAsync(Path.Combine(root, "duplicate.json"), token);
            var restoredJson = await File.ReadAllTextAsync(Path.Combine(root, "extend-restored.json"), token);
            AssertSequenceStage(extendJson, true, 2);
            AssertSequenceStage(duplicateJson, true, 1);
            AssertSequenceStage(restoredJson, true, 2);
            AssertResolvedBindings(extendJson);
            AssertDuplicateBindings(duplicateJson);
            AssertResolvedBindings(restoredJson);
            AssertRedacted(extendJson, [extendJoin, duplicateJoin, restoredJoin],
                [preliminary.Snapshot, extend.Snapshot, duplicate.Snapshot, restored.Snapshot]);
            AssertRedacted(duplicateJson, [extendJoin, duplicateJoin, restoredJoin],
                [preliminary.Snapshot, extend.Snapshot, duplicate.Snapshot, restored.Snapshot]);
            AssertRedacted(restoredJson, [extendJoin, duplicateJoin, restoredJoin],
                [preliminary.Snapshot, extend.Snapshot, duplicate.Snapshot, restored.Snapshot]);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task DuplicateMayUseAnEntirelyDifferentResolution()
    {
        var root = NewSequenceRoot();
        try
        {
            var bindings = MonitorSequenceCapture.OriginalBindings(
                (await new MonitorSequenceCapture(root, _ => SequenceExtend())
                    .ReadStableAsync(TestContext.Current.CancellationToken)).Snapshot);
            var bounds = new WindowsPixelEdges(0, 0, 1280, 720);
            var route = Route with { SourceBounds = bounds };
            var joined = JoinWithProof([Primary with { Bounds = bounds, WorkArea = bounds }],
                [route, route with { TargetKey = "mirror" }]);
            var capture = new MonitorSequenceCapture(root, _ => joined, stageTimeout: TimeSpan.Zero);
            var duplicate = await capture.WaitForStageAsync(MonitorSequenceStage.Duplicate, bindings,
                null, TestContext.Current.CancellationToken);
            Assert.All(new WindowsMonitorBindingResolver().ResolveSaved(bindings, duplicate.Snapshot),
                match => Assert.Equal(MonitorMatchStatus.Missing, match.Status));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task MonitorSequenceRejectsAnUnconfirmedMirrorAndWritesRedactedDiagnosis()
    {
        var root = NewSequenceRoot();
        try
        {
            var extendJoin = SequenceExtend();
            var current = extendJoin;
            var capture = new MonitorSequenceCapture(root, _ => current,
                TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(200));
            var token = TestContext.Current.CancellationToken;
            var preliminary = await capture.ReadStableAsync(token);
            var bindings = MonitorSequenceCapture.OriginalBindings(preliminary.Snapshot);
            var extend = await capture.WaitForStageAsync(MonitorSequenceStage.Extend, bindings, null, token);

            var unconfirmedJoin = SequenceUnconfirmedDuplicate();
            current = unconfirmedJoin;
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                capture.WaitForStageAsync(MonitorSequenceStage.Duplicate, bindings, extend.Snapshot.Revision, token));

            var duplicateJson = await File.ReadAllTextAsync(Path.Combine(root, "duplicate.json"), token);
            AssertSequenceStage(duplicateJson, false, 1);
            using var document = JsonDocument.Parse(duplicateJson);
            var display = Assert.Single(document.RootElement.GetProperty("Displays").EnumerateArray());
            Assert.Equal("UncertainMapping", display.GetProperty("UnavailableReason").GetString());
            Assert.Equal(2, display.GetProperty("RouteCount").GetInt32());
            AssertRedacted(duplicateJson, [extendJoin, unconfirmedJoin], [extend.Snapshot]);
            Assert.False(File.Exists(Path.Combine(root, "extend-restored.json")));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task MonitorSequenceRejectsASingleRouteAsDuplicate()
    {
        var root = NewSequenceRoot();
        try
        {
            var singleJoin = SequenceSingleView();
            var capture = new MonitorSequenceCapture(root, _ => singleJoin,
                TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(200));
            var token = TestContext.Current.CancellationToken;
            var preliminary = await capture.ReadStableAsync(token);
            var bindings = MonitorSequenceCapture.OriginalBindings(preliminary.Snapshot);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                capture.WaitForStageAsync(MonitorSequenceStage.Duplicate, bindings, null, token));

            var duplicateJson = await File.ReadAllTextAsync(Path.Combine(root, "duplicate.json"), token);
            AssertSequenceStage(duplicateJson, false, 1);
            using var document = JsonDocument.Parse(duplicateJson);
            var display = Assert.Single(document.RootElement.GetProperty("Displays").EnumerateArray());
            Assert.Equal(1, display.GetProperty("RouteCount").GetInt32());
            Assert.Contains("two routes",
                string.Join(" ", document.RootElement.GetProperty("Failures").EnumerateArray()
                    .Select(failure => failure.GetString())));
            AssertRedacted(duplicateJson, [singleJoin], [preliminary.Snapshot]);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task DuplicateAcquisitionFailureAfterStableExtendWritesSafeFailedRecordAndJournal()
    {
        var root = NewSequenceRoot();
        try
        {
            var extendJoin = SequenceExtend();
            var failAfterExtendPair = false;
            var duplicateReads = 0;
            var capture = new MonitorSequenceCapture(root, _ =>
            {
                if (!failAfterExtendPair)
                    return extendJoin;
                if (++duplicateReads <= 2)
                    return extendJoin;
                throw new Win32Exception(5, "SECRET-ACCESS-DENIED");
            }, TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(250));
            var token = TestContext.Current.CancellationToken;
            var preliminary = await capture.ReadStableAsync(token);
            var bindings = MonitorSequenceCapture.OriginalBindings(preliminary.Snapshot);
            var extend = await capture.WaitForStageAsync(MonitorSequenceStage.Extend, bindings, null, token);

            failAfterExtendPair = true;
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                capture.WaitForStageAsync(MonitorSequenceStage.Duplicate, bindings, extend.Snapshot.Revision, token));

            var duplicateJson = await File.ReadAllTextAsync(Path.Combine(root, "duplicate.json"), token);
            AssertAcquisitionFailed(duplicateJson);
            AssertRedacted(duplicateJson, [extendJoin], [preliminary.Snapshot, extend.Snapshot]);
            var journalPath = Path.Combine(root, "duplicate.jsonl");
            var journal = await ReadJournalAsync(journalPath, token);
            var outcomes = journal.Select(line => line.GetProperty("Outcome").GetString()).ToArray();
            Assert.Equal("Stable", outcomes[0]);
            Assert.Equal("Failed", outcomes[outcomes.Length - 1]);
            Assert.True(Array.IndexOf(outcomes, "Stable") < Array.IndexOf(outcomes, "Failed"));
            Assert.Equal(5, journal[journal.Length - 1].GetProperty("ErrorCode").GetInt32());
            Assert.Equal(JsonValueKind.Null, journal[journal.Length - 1].GetProperty("CloneRejection").ValueKind);
            Assert.DoesNotContain("SECRET",
                await File.ReadAllTextAsync(journalPath, token), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task DuplicateAcquisitionFailureBeforeAnyReadWritesSafeUnmatchedViewRecordAndJournal()
    {
        var root = NewSequenceRoot();
        try
        {
            var token = TestContext.Current.CancellationToken;
            var bindings = MonitorSequenceCapture.OriginalBindings(
                await new WindowsDisplaySource(_ => SequenceExtend().Observations).GetSnapshotAsync(token));
            var tornRoute = SequencePrimaryRoute() with { SourceName = "unmatched-secret-view", SupportsVirtualMode = true };
            var shadowRoute = SequenceSecondRoute(SequenceSecond()) with { SourceBounds = new WindowsPixelEdges(0, 0, 1280, 720) };
            var capture = new MonitorSequenceCapture(root, _ => JoinWithProof([Primary], [tornRoute, shadowRoute],
                new DatabaseTopology(4u, [tornRoute.TargetKey, "secret-adapter:target-unknown"])),
                TimeSpan.Zero, TimeSpan.Zero, databaseTopology: () => "Clone");
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                capture.WaitForStageAsync(MonitorSequenceStage.Duplicate, bindings, null, token));

            var duplicateJson = await File.ReadAllTextAsync(Path.Combine(root, "duplicate.json"), token);
            AssertAcquisitionFailed(duplicateJson);
            AssertRedacted(duplicateJson, [SequenceExtend()], []);
            var journalPath = Path.Combine(root, "duplicate.jsonl");
            var journal = await ReadJournalAsync(journalPath, token);
            var last = journal[journal.Length - 1];
            Assert.Equal("Failed", last.GetProperty("Outcome").GetString());
            Assert.Equal("UnmatchedView", last.GetProperty("Operation").GetString());
            Assert.Equal("Clone", last.GetProperty("DatabaseTopology").GetString());
            Assert.Equal(2, last.GetProperty("Routes").GetInt32());
            Assert.Equal(2, last.GetProperty("Sources").GetInt32());
            Assert.Equal(2, last.GetProperty("Views").GetInt32());
            Assert.Equal(1, last.GetProperty("Monitors").GetInt32());
            Assert.Equal(0, last.GetProperty("MissingModes").GetInt32());
            Assert.Equal(JsonValueKind.Null, last.GetProperty("Revision").ValueKind);
            Assert.Equal(1237, last.GetProperty("ErrorCode").GetInt32());
            var clone = last.GetProperty("CloneRejection");
            Assert.Equal(new[] { "NotClone", "TargetSetMismatch", "NoMatchingView", "SourceBoundsMismatch" },
                clone.GetProperty("Reasons").EnumerateArray().Select(reason => reason.GetString()).ToArray());
            Assert.Equal(4u, clone.GetProperty("DatabaseTopologyId").GetUInt32());
            Assert.Equal(2, clone.GetProperty("DatabaseTargets").GetInt32());
            Assert.Equal(2, clone.GetProperty("DistinctDatabaseTargets").GetInt32());
            Assert.Equal(2, clone.GetProperty("DistinctActiveTargets").GetInt32());
            var desktopBounds = clone.GetProperty("DesktopBounds");
            Assert.Equal(0, desktopBounds.GetProperty("Left").GetInt32());
            Assert.Equal(0, desktopBounds.GetProperty("Top").GetInt32());
            Assert.Equal(1920, desktopBounds.GetProperty("Right").GetInt32());
            Assert.Equal(1080, desktopBounds.GetProperty("Bottom").GetInt32());
            Assert.True(clone.GetProperty("IsPrimary").GetBoolean());
            var routes = clone.GetProperty("ActiveRoutes").EnumerateArray().ToArray();
            Assert.Equal(2, routes.Length);
            AssertRouteCheck(routes[0], Primary.Bounds, true, false, true, true);
            AssertRouteCheck(routes[1], new WindowsPixelEdges(0, 0, 1280, 720), true, false, false, false);
            var journalText = await File.ReadAllTextAsync(journalPath, token);
            Assert.DoesNotContain("SECRET", journalText, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("unmatched-secret-view", journalText, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(tornRoute.SourceKey, journalText, StringComparison.Ordinal);
            Assert.DoesNotContain(tornRoute.TargetKey, journalText, StringComparison.Ordinal);
            Assert.DoesNotContain(shadowRoute.SourceKey, journalText, StringComparison.Ordinal);
            Assert.DoesNotContain(shadowRoute.TargetKey, journalText, StringComparison.Ordinal);
            Assert.DoesNotContain("secret-adapter:target-unknown", journalText, StringComparison.Ordinal);
            Assert.DoesNotContain(@"\.\DISPLAY", journalText, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task TransientDuplicateAcquisitionFailureRecoversAndJournalsFailedThenStable()
    {
        var root = NewSequenceRoot();
        try
        {
            var extendJoin = SequenceExtend();
            var duplicateJoin = SequenceDuplicate();
            var current = extendJoin;
            var failNextDuplicateRead = false;
            var capture = new MonitorSequenceCapture(root, _ =>
            {
                if (failNextDuplicateRead)
                {
                    failNextDuplicateRead = false;
                    throw new Win32Exception(5, "SECRET-TRANSIENT-FAILURE");
                }
                return current;
            }, TimeSpan.FromMilliseconds(1), TimeSpan.FromSeconds(2));
            var token = TestContext.Current.CancellationToken;
            var preliminary = await capture.ReadStableAsync(token);
            var bindings = MonitorSequenceCapture.OriginalBindings(preliminary.Snapshot);
            var extend = await capture.WaitForStageAsync(MonitorSequenceStage.Extend, bindings, null, token);

            current = duplicateJoin;
            failNextDuplicateRead = true;
            var duplicate = await capture.WaitForStageAsync(MonitorSequenceStage.Duplicate, bindings,
                extend.Snapshot.Revision, token);
            Assert.Equal(2, Assert.Single(duplicate.Displays).RouteCount);

            var journal = await ReadJournalAsync(Path.Combine(root, "duplicate.jsonl"), token);
            Assert.Equal(new[] { "Failed", "Stable" },
                journal.Select(line => line.GetProperty("Outcome").GetString()).ToArray());
            Assert.Equal(5, journal[0].GetProperty("ErrorCode").GetInt32());
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private static string NewSequenceRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    private static MonitorIdentityEvidence SequenceIdentity(string path) =>
        new(DevicePath: path, Manufacturer: "SECRETMAKER", Product: "SECRETPRODUCT",
            Serial: "SECRET-SERIAL", Connector: "SECRET-CONNECTOR");

    private static ActivePath SequencePrimaryRoute() =>
        Route with { SourceKey = "secret-adapter:source-primary", TargetKey = "secret-adapter:target-primary",
            Identity = SequenceIdentity("SECRET-DEVICE-PRIMARY"), FriendlyName = "SECRET PANEL PRIMARY" };

    private static DesktopMonitor SequenceSecond() =>
        Monitor(@"\\.\DISPLAY2", 1920, 0, 1920, 1080, workAreaInsetBottom: 40);

    private static ActivePath SequenceSecondRoute(DesktopMonitor second) =>
        PathFor(second, sourceKey: "secret-adapter:source-second", targetKey: "secret-adapter:target-second",
            identity: SequenceIdentity("SECRET-DEVICE-SECOND"), friendlyName: "SECRET PANEL SECOND");

    private static JoinResult SequenceExtend()
    {
        var second = SequenceSecond();
        return JoinWithProof([Primary, second], [SequencePrimaryRoute(), SequenceSecondRoute(second)]);
    }

    private static JoinResult SequenceDuplicate(bool crossView = false)
    {
        var primaryRoute = SequencePrimaryRoute();
        if (crossView)
        {
            var second = SequenceSecondRoute(SequenceSecond()) with { SourceBounds = Primary.Bounds };
            return JoinWithProof([Primary], [primaryRoute, second],
                new DatabaseTopology(2, [second.TargetKey, primaryRoute.TargetKey]));
        }
        var mirrorRoute = primaryRoute with { TargetKey = "secret-adapter:target-mirror",
            Identity = SequenceIdentity("SECRET-DEVICE-MIRROR"), FriendlyName = "SECRET PANEL MIRROR" };
        return JoinWithProof([Primary], [primaryRoute, mirrorRoute]);
    }

    private static JoinResult SequenceUnconfirmedDuplicate()
    {
        var primaryRoute = SequencePrimaryRoute();
        return JoinWithProof([Primary], [primaryRoute, primaryRoute]);
    }

    private static JoinResult SequenceSingleView() =>
        JoinWithProof([Primary], [SequencePrimaryRoute()]);

    private static void AssertSequenceStage(string json, bool matchesExpected, int displayCount)
    {
        using var document = JsonDocument.Parse(json);
        Assert.Equal(matchesExpected, document.RootElement.GetProperty("MatchesExpected").GetBoolean());
        Assert.Equal(displayCount, document.RootElement.GetProperty("Displays").GetArrayLength());
        if (matchesExpected)
            Assert.Equal(0, document.RootElement.GetProperty("Failures").GetArrayLength());
        else
            Assert.NotEqual(0, document.RootElement.GetProperty("Failures").GetArrayLength());
    }

    private static void AssertResolvedBindings(string json)
    {
        using var document = JsonDocument.Parse(json);
        var bindings = document.RootElement.GetProperty("Bindings");
        Assert.Equal(2, bindings.GetArrayLength());
        Assert.All(bindings.EnumerateArray(), binding =>
            Assert.Equal("Resolved", binding.GetProperty("Status").GetString()));
    }

    private static void AssertDuplicateBindings(string json)
    {
        using var document = JsonDocument.Parse(json);
        var bindings = document.RootElement.GetProperty("Bindings").EnumerateArray().ToArray();
        Assert.Equal(2, bindings.Length);
        var primary = Assert.Single(bindings,
            binding => binding.GetProperty("Bounds").GetProperty("X").GetDouble() == 0);
        Assert.Equal("Resolved", primary.GetProperty("Status").GetString());
        var secondary = Assert.Single(bindings,
            binding => binding.GetProperty("Bounds").GetProperty("X").GetDouble() == 1920);
        Assert.Equal("Missing", secondary.GetProperty("Status").GetString());
    }

    private static void AssertRouteCheck(JsonElement route, WindowsPixelEdges sourceBounds, bool targetAvailable,
        bool namesDesktop, bool inDatabase, bool virtualMode)
    {
        var bounds = route.GetProperty("SourceBounds");
        Assert.Equal(sourceBounds.Left, bounds.GetProperty("Left").GetInt32());
        Assert.Equal(sourceBounds.Top, bounds.GetProperty("Top").GetInt32());
        Assert.Equal(sourceBounds.Right, bounds.GetProperty("Right").GetInt32());
        Assert.Equal(sourceBounds.Bottom, bounds.GetProperty("Bottom").GetInt32());
        Assert.Equal(targetAvailable, route.GetProperty("TargetAvailable").GetBoolean());
        Assert.Equal(namesDesktop, route.GetProperty("NamesDesktop").GetBoolean());
        Assert.Equal(inDatabase, route.GetProperty("InDatabase").GetBoolean());
        Assert.Equal(virtualMode, route.GetProperty("VirtualMode").GetBoolean());
        Assert.Equal(JsonValueKind.Null, route.GetProperty("Image").ValueKind);
    }

    private static void AssertAcquisitionFailed(string json)
    {
        AssertSequenceStage(json, false, 0);
        using var document = JsonDocument.Parse(json);
        Assert.Equal("AcquisitionFailed",
            document.RootElement.GetProperty("ObservedTopology").GetString());
    }

    private static async Task<JsonElement[]> ReadJournalAsync(string path, CancellationToken token)
    {
        var lines = await File.ReadAllLinesAsync(path, token);
        return lines.Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line =>
            {
                using var document = JsonDocument.Parse(line);
                return document.RootElement.Clone();
            }).ToArray();
    }

    private static void AssertRedacted(string json, JoinResult[] joins, DisplaySnapshot[] snapshots)
    {
        Assert.DoesNotContain("SECRET", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(@"\.\DISPLAY", json, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture-path", json, StringComparison.Ordinal);
        foreach (var join in joins)
            foreach (var geometry in join.Observations.Geometry)
                Assert.DoesNotContain(geometry.SourceKey, json, StringComparison.Ordinal);
        foreach (var snapshot in snapshots)
            foreach (var display in snapshot.Displays)
                Assert.DoesNotContain(display.Id.Value, json, StringComparison.Ordinal);
    }
}

using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Windows.Displays;
using Xunit;

namespace EveWindowArranger.Windows.Tests.Displays;

public sealed class DownstreamDisplayReplayTests
{
    private static readonly WindowsMonitorBindingResolver Resolver = new();

    [Fact]
    public async Task SignedPortraitMixedScaleTaskbarMissingBAndReturnReplayThroughConsumerBoundaries()
    {
        var observations = DownstreamDisplayFixtures.InitialReplay();
        var source = new WindowsDisplaySource(_ => observations);
        var token = TestContext.Current.CancellationToken;

        var initial = await source.GetSnapshotAsync(token);
        Assert.Equal(1, initial.Revision);
        AssertSurfaces(initial,
            DownstreamDisplayFixtures.ExpectedA,
            DownstreamDisplayFixtures.ExpectedB,
            DownstreamDisplayFixtures.ExpectedC);
        var initialSelection = AssertReadySelection(initial, "A", "B", "C");
        var initialIds = initialSelection.Monitors.ToDictionary(
            monitor => monitor.Binding.Id, monitor => monitor.Display, StringComparer.Ordinal);

        observations = DownstreamDisplayFixtures.TaskbarOnlyReplay();
        var withTaskbar = await source.GetSnapshotAsync(token);
        Assert.Equal(2, withTaskbar.Revision);
        AssertSurfaces(withTaskbar,
            DownstreamDisplayFixtures.ExpectedA,
            DownstreamDisplayFixtures.ExpectedBWithTaskbar,
            DownstreamDisplayFixtures.ExpectedC);
        var taskbarSelection = AssertReadySelection(withTaskbar, "A", "B", "C");
        Assert.Equal(
            initialSelection.Monitors.Select(monitor => monitor.Display),
            taskbarSelection.Monitors.Select(monitor => monitor.Display));

        observations = DownstreamDisplayFixtures.MissingBReplay();
        var missingB = await source.GetSnapshotAsync(token);
        Assert.Equal(3, missingB.Revision);
        AssertSurfaces(missingB,
            DownstreamDisplayFixtures.ExpectedA,
            DownstreamDisplayFixtures.ExpectedC);
        Assert.DoesNotContain(missingB.Displays, display => display.Id == initialIds["B"]);
        var missingMatches = ResolveAndValidate(missingB);
        var missingBMatch = Assert.Single(missingMatches, match => match.BindingId == "B");
        Assert.Equal(MonitorMatchStatus.Missing, missingBMatch.Status);
        Assert.Empty(missingBMatch.Candidates);
        Assert.Null(missingBMatch.ResolvedDisplay);
        Assert.Null(missingBMatch.UnavailableReason);
        var missingSelection = AssertReadySelection(missingB, "A", "C");
        Assert.Equal(
            [initialIds["A"], initialIds["C"]],
            missingSelection.Monitors.Select(monitor => monitor.Display));

        observations = DownstreamDisplayFixtures.ReturnedBReplay();
        var returned = await source.GetSnapshotAsync(token);
        Assert.Equal(4, returned.Revision);
        AssertSurfaces(returned,
            DownstreamDisplayFixtures.ExpectedA,
            DownstreamDisplayFixtures.ExpectedBWithTaskbar,
            DownstreamDisplayFixtures.ExpectedC);
        var returnedSelection = AssertReadySelection(returned, "A", "B", "C");
        Assert.Equal(initialIds["A"], returnedSelection.Monitors[0].Display);
        Assert.NotEqual(initialIds["B"], returnedSelection.Monitors[1].Display);
        Assert.Equal(initialIds["C"], returnedSelection.Monitors[2].Display);

        observations = observations with
        {
            Geometry = [.. observations.Geometry.Reverse()],
            Identities = [.. observations.Identities.Reverse()]
        };
        Assert.Same(returned, await source.GetSnapshotAsync(token));
    }

    [Theory]
    [InlineData("ambiguous")]
    [InlineData("unavailable")]
    public async Task RequiredBlockerPreventsSelectionUntilItsBindingIsDisabled(string blocker)
    {
        var observations = blocker == "ambiguous"
            ? DownstreamDisplayFixtures.AmbiguousReplay()
            : DownstreamDisplayFixtures.UnavailableReplay();
        var source = new WindowsDisplaySource(_ => observations);
        var snapshot = await source.GetSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.Equal(1, snapshot.Revision);

        var matches = ResolveAndValidate(snapshot);
        var selection = MonitorSelection.Select(snapshot, DownstreamDisplayFixtures.SavedSettings, matches);
        Assert.Same(snapshot, selection.Snapshot);
        Assert.Equal(SelectionStatus.NeedsInformation, selection.Status);
        Assert.Empty(selection.Monitors);
        var finding = Assert.Single(selection.Findings);

        string blockerBinding;
        string[] usableKeys;
        if (blocker == "ambiguous")
        {
            blockerBinding = "A";
            usableKeys = ["B", "C"];
            var match = Assert.Single(matches, candidate => candidate.BindingId == "A");
            Assert.Equal(MonitorMatchStatus.Ambiguous, match.Status);
            Assert.Equal(2, match.Candidates.Length);
            Assert.All(match.Candidates,
                candidate => Assert.Equal(DownstreamDisplayFixtures.ExpectedA.Bounds, snapshot.RequireDisplay(candidate).Bounds));
            Assert.Equal(FitFindingKind.AmbiguousMonitor, finding.Kind);
            Assert.All(snapshot.Displays, display => Assert.True(display.IsAvailable));
        }
        else
        {
            blockerBinding = "C";
            usableKeys = ["A", "B"];
            var match = Assert.Single(matches, candidate => candidate.BindingId == "C");
            Assert.Equal(MonitorMatchStatus.Unavailable, match.Status);
            Assert.Equal(SurfaceUnavailableReason.UncertainMapping, match.UnavailableReason);
            Assert.Equal(DownstreamDisplayFixtures.ExpectedC.Bounds,
                snapshot.RequireDisplay(Assert.Single(match.Candidates)).Bounds);
            Assert.Equal(FitFindingKind.UnavailableMonitor, finding.Kind);
            var blocked = Assert.Single(snapshot.Displays,
                display => display.Bounds == DownstreamDisplayFixtures.ExpectedC.Bounds);
            Assert.Equal(SurfaceUnavailableReason.UncertainMapping, blocked.UnavailableReason);
            Assert.False(blocked.IsAvailable);
            Assert.Equal(2, snapshot.Displays.Count(display => display.IsAvailable));
        }
        Assert.Equal(blockerBinding, finding.BindingId);
        var affected = Assert.Single(matches, match => match.BindingId == blockerBinding);
        Assert.All(affected.Candidates, candidate =>
        {
            var display = snapshot.RequireDisplay(candidate);
            Assert.Equal(new MonitorIdentityEvidence(), display.Identity);
            Assert.Null(display.FriendlyName);
        });

        var usableSettings = DownstreamDisplayFixtures.SavedSettings
            .Select(setting => setting.Binding.Id == blockerBinding ? setting with { Enabled = false } : setting)
            .ToImmutableArray();
        var usable = MonitorSelection.Select(snapshot, usableSettings, matches);
        Assert.Equal(SelectionStatus.Ready, usable.Status);
        Assert.Empty(usable.Findings);
        Assert.Equal(usableKeys, usable.Monitors.Select(monitor => monitor.Binding.Id));
    }

    private static ImmutableArray<MonitorMatchResult> ResolveAndValidate(DisplaySnapshot snapshot)
    {
        var matches = Resolver.ResolveSaved(DownstreamDisplayFixtures.SavedBindings, snapshot);
        Assert.Equal(
            DownstreamDisplayFixtures.SavedBindings.Select(binding => binding.Id),
            matches.Select(match => match.BindingId));
        for (var index = 0; index < matches.Length; index++)
            matches[index].ValidateFor(DownstreamDisplayFixtures.SavedBindings[index], snapshot);
        return matches;
    }

    private static MonitorSelection AssertReadySelection(DisplaySnapshot snapshot, params string[] expectedKeys)
    {
        var matches = ResolveAndValidate(snapshot);
        var selection = MonitorSelection.Select(snapshot, DownstreamDisplayFixtures.SavedSettings, matches);
        Assert.Same(snapshot, selection.Snapshot);
        Assert.Equal(SelectionStatus.Ready, selection.Status);
        Assert.Empty(selection.Findings);
        Assert.Equal(expectedKeys, selection.Monitors.Select(monitor => monitor.Binding.Id));
        Assert.All(selection.Monitors, monitor =>
        {
            var saved = DownstreamDisplayFixtures.SavedSettings.Single(
                setting => setting.Binding.Id == monitor.Binding.Id);
            Assert.Same(saved, monitor.Saved);
            Assert.Equal(saved.Binding, monitor.Binding);
            Assert.Equal(snapshot.RequireDisplay(monitor.Display).Bounds, monitor.Binding.Bounds);
            Assert.Equal(MonitorPreset.Full, monitor.Preset);
        });
        return selection;
    }

    private static void AssertSurfaces(DisplaySnapshot snapshot, params ExpectedDisplaySurface[] expected)
    {
        Assert.Equal(expected.Length, snapshot.Displays.Length);
        Assert.Equal(snapshot.Displays.Length,
            snapshot.Displays.Select(display => display.Id).Distinct().Count());
        Assert.All(snapshot.Displays, display =>
        {
            Assert.Equal(CoordinateSpace.WindowsPhysicalPixels, display.Bounds.Space);
            Assert.Equal(CoordinateSpace.WindowsPhysicalPixels, display.WorkArea.Space);
            Assert.True(display.Bounds.Contains(display.WorkArea));
        });
        foreach (var surface in expected)
        {
            var display = Assert.Single(snapshot.Displays, candidate =>
                candidate.Bounds == surface.Bounds && candidate.Number == surface.Number);
            Assert.Equal(surface.WorkArea, display.WorkArea);
            Assert.Equal(surface.ActivePixels, display.ActivePixels);
            Assert.Equal(surface.UiScale, display.UiScale);
            Assert.Equal(surface.IsPrimary, display.IsPrimary);
            Assert.Equal(surface.UnavailableReason, display.UnavailableReason);
            Assert.Equal(surface.UnavailableReason is null, display.IsAvailable);
            Assert.Equal(surface.FriendlyName, display.FriendlyName);
            Assert.Equal(surface.Identity, display.Identity);
        }
    }
}

using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;
using EveWindowArranger.TestSupport;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Core.Tests.Contracts;

public sealed class ContractTests
{
    [Fact]
    public void SavedBindingsRejectDegenerateBoundsAndCollectionConflicts()
    {
        var bounds = S03.RequireDisplay(Left).Bounds;
        var saved = new MonitorBinding("A", bounds);
        Assert.Throws<ArgumentException>(() => new MonitorBinding(" ", bounds));
        Assert.Throws<ArgumentException>(() => new MonitorBinding("A", default));
        Assert.Throws<ArgumentException>(() => new MonitorBinding("A", new(0, 0, 1, 0, Pixels)));
        Assert.Throws<ArgumentException>(() => MonitorBinding.ValidateCollection([saved, new("B", bounds)]));
        Assert.Throws<ArgumentException>(() => MonitorBinding.ValidateCollection([saved, new("A", S01.Displays[0].Bounds)]));
        var points = new DesktopRect(-1.75, 0, 22.5, 17.25, CoordinateSpace.MacDesktopPoints);
        Assert.Equal(points, new MonitorBinding("B", points).Bounds);
    }

    [Fact]
    public void SuppliedFactsRequireExactBoundsButNotWorkAreaOrHardware()
    {
        var binding = new MonitorBinding("B", S01.RequireDisplay(Right).Bounds);
        var missing = new ScriptedDisplays(S06, [new("B", MonitorMatchStatus.Missing, [])]);
        Assert.Equal(MonitorMatchStatus.Missing, Assert.Single(missing.ResolveSaved([binding], S06)).Status);
        var returned = new DisplayId("reconnected");
        var display = new DisplayDescriptor(returned, new(), binding.Bounds, new(1920, 40, 1920, 1000, Pixels),
            new(1920, 1080), 1.5, false, number: 3);
        var snapshot = new DisplaySnapshot(3, [display]);
        Assert.Throws<ArgumentException>(() => missing.ResolveSaved([binding], snapshot));
        var resolved = new ScriptedDisplays(snapshot, [new("B", MonitorMatchStatus.Resolved, [returned])]);
        Assert.Equal(returned, Assert.Single(resolved.ResolveSaved([binding], snapshot)).ResolvedDisplay);
        var coincident = new DisplaySnapshot(4, [display, S01.RequireDisplay(Right)]);
        Assert.Throws<ArgumentException>(() => resolved.ResolveSaved([binding], coincident));
        new MonitorMatchResult("B", MonitorMatchStatus.Ambiguous, [Right, returned]).ValidateFor(binding, coincident);
    }

    [Fact]
    public void UncertainSurfaceBlocksOnlyRequiredSelections()
    {
        const SurfaceUnavailableReason reason = SurfaceUnavailableReason.UncertainMapping;
        var right = S01.RequireDisplay(Right);
        var uncertain = new DisplayDescriptor(Right, new(), right.Bounds, right.WorkArea, right.ActivePixels,
            1, false, unavailableReason: reason);
        var snapshot = new DisplaySnapshot(1, [S01.RequireDisplay(Left), uncertain]);
        var binding = new MonitorBinding("m2", right.Bounds);
        var blocked = new MonitorMatchResult("m2", MonitorMatchStatus.Unavailable, [Right], reason);
        blocked.ValidateFor(binding, snapshot);
        Assert.Null(blocked.ResolvedDisplay);
        Assert.Throws<ArgumentException>(() => new MonitorMatchResult("m2", MonitorMatchStatus.Unavailable, [Right]));
        Assert.Throws<ArgumentException>(() => new MonitorMatchResult("m2", MonitorMatchStatus.Unavailable, [], reason));
        Assert.Throws<ArgumentException>(() => new MonitorMatchResult("m2", MonitorMatchStatus.Resolved, [Right], reason));
        Assert.Throws<ArgumentException>(() => new LayoutRequest(Compatibility, snapshot,
            [S02.Matches[0], new("m2", MonitorMatchStatus.Resolved, [Right])], []));
        var leftSettings = new MonitorSettings(new("m1", S01.RequireDisplay(Left).Bounds), true,
            MonitorPreset.Full, 1040, 739);
        var rightSettings = new MonitorSettings(binding, true, MonitorPreset.Full, 1040, 739);
        var required = MonitorSelection.Select(snapshot, [leftSettings, rightSettings], [S02.Matches[0], blocked]);
        Assert.Equal(SelectionStatus.NeedsInformation, required.Status);
        var blockedResolution = LayoutProjection.Resolve(required);
        Assert.Equal(LayoutStatus.NeedsInformation, blockedResolution.Status);
        Assert.Empty(blockedResolution.Targets);
        var leftOnly = MonitorSelection.Select(snapshot, [leftSettings], S02.Matches);
        Assert.Equal(SelectionStatus.Ready, leftOnly.Status);
        Assert.Equal(LayoutStatus.Ready, LayoutProjection.Resolve(leftOnly).Status);
    }

    [Fact]
    public void SharedGeometryPreservesUnitsOrderAndWorkAreas()
    {
        Assert.Equal(2, S01.Displays.Length);
        Assert.All(S01.Displays, display =>
        {
            Assert.Equal(new PixelSize(1920, 1080), display.ActivePixels);
            Assert.Equal(1040, display.WorkArea.Height);
            Assert.Equal(1, display.UiScale);
        });
        Assert.Equal(["m1-left", "m1-right", "m2-left", "m2-right"], Compatibility.Positions.Select(position => position.Id));
        Assert.Equal(OverflowPolicy.RepeatAndStack, Compatibility.Overflow);
        Assert.Equal(new DesktopExtent(1040, 739, Pixels), InstallationMinimum.Minimum);
        Assert.Equal(ConstraintEvidenceSource.InstallationObservation, InstallationMinimum.Source);

        Assert.Equal(new DesktopRect(-2560, -160, 2560, 1440, Pixels), S03.Displays[0].Bounds);
        Assert.Equal(new PixelSize(1080, 1920), S03.Displays[1].ActivePixels);
        Assert.Equal(1872, S03.Displays[1].WorkArea.Height);
        Assert.Equal(-2560, S04.Displays[0].Bounds.X);
        Assert.Equal(1.5, S04.Displays[0].UiScale);
        Assert.Equal(Pixels, S04.Displays[0].Space);
        Assert.Equal(1.25, new DesktopRect(1.25, 0, 300.5, 200, CoordinateSpace.MacDesktopPoints).X);
    }

    [Fact]
    public void InvalidGeometryAndIdentityAreRejected()
    {
        Assert.Throws<ArgumentException>(() => new DesktopRect(double.NaN, 0, 1, 1, Pixels));
        Assert.Throws<ArgumentException>(() => new DesktopRect(0, 0, double.PositiveInfinity, 1, Pixels));
        Assert.Throws<ArgumentException>(() => new DesktopRect(0, 0, -1, 1, Pixels));
        Assert.Throws<ArgumentException>(() => new DesktopRect(.5, 0, 1, 1, Pixels));
        Assert.Throws<ArgumentException>(() => new DesktopRect(0, 0, 1, 1, (CoordinateSpace)99));
        Assert.Throws<ArgumentException>(() => new DisplaySnapshot(1, [S01.Displays[0], S01.Displays[0]]));
        Assert.Throws<ArgumentException>(() => new DisplayDescriptor(Left, new(), S01.Displays[0].Bounds,
            new(0, 0, 1, 1, CoordinateSpace.MacDesktopPoints), new(1, 1), 1, true));
        Assert.Throws<ArgumentException>(() => new LayoutRequest(S02.Definition, S06,
            [new("m1", MonitorMatchStatus.Resolved, [Right])], []));
        Assert.Throws<ArgumentException>(() => new LayoutRequest(S02.Definition, S06,
            [new("m1", MonitorMatchStatus.Resolved, [Left])], [InstallationMinimum]));
        Assert.Throws<ArgumentException>(() => new MonitorMatchResult("same", MonitorMatchStatus.Resolved, [Left, Right]));
    }

    [Fact]
    public void ConstraintsDistinguishStaleUnknownAndImpossible()
    {
        Assert.True(S02Expected.Targets[0].IsCurrent(S01));
        Assert.False(S02Expected.Targets[0].IsCurrent(S06));
        Assert.Equal(FitFindingKind.StaleRevision, S06Stale.Kind);
        Assert.Equal(MonitorMatchStatus.Missing, S06Missing.Status);
        Assert.Null(S06Missing.ResolvedDisplay);
        Assert.Equal(ConstraintState.Unknown, S07Unknown.State);
        Assert.Null(S07Unknown.Minimum);
        Assert.True(S07Oversize.Minimum!.Value.Width > S01.Displays[0].WorkArea.Width);
        Assert.Equal(FitFindingKind.CannotFit, Assert.Single(S07CannotFit.Findings).Kind);
        Assert.Equal(LayoutStatus.NeedsInformation, S07NeedsInformation.Status);
        Assert.Equal(FitFindingKind.UnknownConstraint, Assert.Single(S07NeedsInformation.Findings).Kind);
        Assert.Throws<ArgumentException>(() => new WindowConstraints(ConstraintState.Unknown,
            new DesktopExtent(1, 1, Pixels), Left, Pixels, 1, ConstraintEvidenceSource.Unavailable, "Unknown."));
    }

    [Fact]
    public void SettingsRoundTripAndReportInvalidData()
    {
        var json = SettingsJson.Write(AppSettingsV2.Default);
        var restored = SettingsJson.Read(json);
        Assert.Equal(SettingsStatus.Valid, restored.Status);
        Assert.Equal(AppSettingsV2.Default, restored.Settings);
        Assert.DoesNotContain("monitors", json);
        Assert.Equal(SettingsStatus.Invalid, SettingsJson.Read("{}").Status);
    }
}

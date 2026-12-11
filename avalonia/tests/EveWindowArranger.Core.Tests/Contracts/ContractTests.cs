using EveWindowArranger.Core.Contracts;
using EveWindowArranger.TestSupport;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Core.Tests.Contracts;

public sealed class ContractTests
{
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
        var json = SettingsJson.Write(S09);
        var restored = SettingsJson.Read(json);
        Assert.Equal(SettingsStatus.Valid, restored.Status);
        Assert.Equal(json, SettingsJson.Write(restored.Settings!));
        Assert.Equal(SettingsStatus.UnsupportedSchema, SettingsJson.Read("""{"schemaVersion":2}""").Status);
        Assert.Equal(SettingsStatus.Invalid, SettingsJson.Read(json.Replace("\"width\":0.5", "\"width\":1.5")).Status);
        var unresolved = json.Replace("\"bindingId\":\"m1\"", "\"bindingId\":\"missing\"");
        Assert.Contains("Unresolved monitor binding: missing.", SettingsJson.Read(unresolved).Issues);
    }
}

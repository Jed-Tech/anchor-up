using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;
using EveWindowArranger.TestSupport;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Core.Tests.Layouts;

public sealed class AdaptiveLayoutResolverTests
{
    private const string FirstBinding = "m1";
    private const string SecondBinding = "m2";
    private static readonly ILayoutResolver Resolver = new AdaptiveLayoutResolver();

    [Fact]
    public void UnavailableSurfaceRetainsItsReasonInBothResolvers()
    {
        const SurfaceUnavailableReason reason = SurfaceUnavailableReason.UncertainMapping;
        var bounds = S01.RequireDisplay(Left).Bounds;
        var snapshot = new DisplaySnapshot(1, [new(Left, new(), bounds, bounds, new(1920, 1080), 1, true,
            unavailableReason: reason)]);
        var request = new LayoutRequest(S02.Definition, snapshot,
            [new(FirstBinding, MonitorMatchStatus.Unavailable, [Left], reason)], []);
        foreach (var resolver in new ILayoutResolver[] { Resolver, new MoveOnlyLayoutResolver() })
        {
            var result = resolver.Resolve(request);
            Assert.Equal(LayoutStatus.NeedsInformation, result.Status);
            Assert.Empty(result.Targets);
            var finding = Assert.Single(result.Findings);
            Assert.Equal(FitFindingKind.UnavailableMonitor, finding.Kind);
            Assert.Contains(reason.ToString(), finding.Reason);
        }
    }

    [Fact]
    public void CompatibilityOrderFollowsTheDefinitionAndRetainsSizingEvidence()
    {
        var rightMinimum = Known(S01, Right, 1040, 739);
        var result = Resolver.Resolve(new(Compatibility, S01,
            [Resolved(SecondBinding, Right), Resolved(FirstBinding, Left)],
            [rightMinimum, InstallationMinimum]));

        Assert.Equal(LayoutStatus.Ready, result.Status);
        Assert.Equal(new[] { "m1-left", "m1-right", "m2-left", "m2-right" },
            result.Targets.Select(target => target.PositionId));
        Assert.Equal(new[]
        {
            new DesktopRect(0, 0, 1040, 1040, Pixels),
            new DesktopRect(880, 0, 1040, 1040, Pixels),
            new DesktopRect(1920, 0, 1040, 1040, Pixels),
            new DesktopRect(2800, 0, 1040, 1040, Pixels)
        }, result.Targets.Select(target => target.Bounds));
        Assert.Same(InstallationMinimum, result.Targets[0].Constraints);
        Assert.Same(rightMinimum, result.Targets[2].Constraints);
        Assert.All(result.Targets, target => Assert.True(target.PermitsOverlap));
        Assert.Equal(result.Targets.Select(target => target.PositionId),
            result.Findings.Select(finding => finding.PositionId));
        Assert.All(result.Findings, finding => Assert.Equal(FitFindingKind.Overlap, finding.Kind));
    }

    [Fact]
    public void OddWindowsSplitSharesAnEdgeAndUsesOnlyTheSelectedWorkArea()
    {
        var left = new DisplayDescriptor(Left, new(), new(-1100, -100, 1100, 800, Pixels),
            new(-1043, -90, 1001, 751, Pixels), new(1100, 800), 1.5, false);
        var snapshot = new DisplaySnapshot(19, [S01.RequireDisplay(Right), left]);
        var result = Resolver.Resolve(Request(snapshot,
            [new("right-half", FirstBinding, new(.5, 0, .5, 1)),
             new("left-half", FirstBinding, new(0, 0, .5, 1))],
            [Resolved(SecondBinding, Right), Resolved(FirstBinding, Left)],
            [Known(snapshot, Right, 100, 100), Known(snapshot, Left, 500, 200)]));

        Assert.Equal(LayoutStatus.Ready, result.Status);
        Assert.Empty(result.Findings);
        Assert.Collection(result.Targets,
            target => Assert.Equal(new(-542, -90, 500, 751, Pixels), target.Bounds),
            target => Assert.Equal(new(-1043, -90, 501, 751, Pixels), target.Bounds));
        Assert.All(result.Targets, target =>
        {
            Assert.Equal(Left, target.Display);
            Assert.Equal(19, target.SnapshotRevision);
            Assert.False(target.PermitsOverlap);
        });
    }

    [Fact]
    public void MixedShapesUseUnequalWorkAreasIncludingPortrait()
    {
        var result = Resolver.Resolve(Request(S03,
            [new("portrait-bottom", SecondBinding, new(0, .5, 1, .5)),
             new("landscape-full", FirstBinding, new(0, 0, 1, 1)),
             new("portrait-top", SecondBinding, new(0, 0, 1, .5))],
            [Resolved(FirstBinding, Left), Resolved(SecondBinding, Right)],
            [Known(S03, Left, 400, 400), Known(S03, Right, 400, 400)]));

        Assert.Equal(LayoutStatus.Ready, result.Status);
        Assert.Empty(result.Findings);
        Assert.Collection(result.Targets,
            target => Assert.Equal(new(0, 936, 1080, 936, Pixels), target.Bounds),
            target => Assert.Equal(new(-2560, -160, 2560, 1400, Pixels), target.Bounds),
            target => Assert.Equal(new(0, 0, 1080, 936, Pixels), target.Bounds));
    }

    [Fact]
    public void DesktopPointsRemainFractional()
    {
        const CoordinateSpace points = CoordinateSpace.MacDesktopPoints;
        var workArea = new DesktopRect(-900.5, 22.25, 800.5, 600.5, points);
        var snapshot = new DisplaySnapshot(3,
            [new(Left, new(), workArea, workArea, new(1601, 1201), 2, true)]);
        var result = Resolver.Resolve(Request(snapshot, [new("quarter", FirstBinding, new(.25, .5, .25, .5))],
            [Resolved(FirstBinding, Left)], [Known(snapshot, Left, 100.5, 200.25)]));

        Assert.Equal(LayoutStatus.Ready, result.Status);
        Assert.Equal(new(-700.375, 322.5, 200.125, 300.25, points), Assert.Single(result.Targets).Bounds);
    }

    [Theory]
    [InlineData(OverlapPolicy.Allow, LayoutStatus.Ready)]
    [InlineData(OverlapPolicy.Disallow, LayoutStatus.Invalid)]
    public void ExpansionPreservesTrailingEdgesAndAppliesOverlapPolicy(OverlapPolicy overlap, LayoutStatus status)
    {
        var result = Resolver.Resolve(Request(S01,
            [new("bottom-right", FirstBinding, new(.5, .5, .5, .5))], [Resolved(FirstBinding, Left)],
            [InstallationMinimum], overlap));

        Assert.Equal(status, result.Status);
        var target = Assert.Single(result.Targets);
        Assert.Equal(new(880, 301, 1040, 739, Pixels), target.Bounds);
        Assert.Equal(overlap == OverlapPolicy.Allow, target.PermitsOverlap);
        Assert.Equal(FitFindingKind.Overlap, Assert.Single(result.Findings).Kind);
    }

    [Fact]
    public void InteriorExpansionMovesOnlyAsFarAsNeededToStayInTheWorkArea()
    {
        var result = Resolver.Resolve(Request(S01,
            [new("interior", FirstBinding, new(.5, .5, .25, .25))], [Resolved(FirstBinding, Left)],
            [Known(S01, Left, 1040, 400)], OverlapPolicy.Allow));

        Assert.Equal(LayoutStatus.Ready, result.Status);
        Assert.Equal(new(880, 520, 1040, 400, Pixels), Assert.Single(result.Targets).Bounds);
    }

    [Theory]
    [InlineData(OverlapPolicy.Allow, LayoutStatus.Ready)]
    [InlineData(OverlapPolicy.Disallow, LayoutStatus.Invalid)]
    public void ExplicitlyIntersectingSlotsReportEachAffectedPosition(OverlapPolicy overlap, LayoutStatus status)
    {
        var result = Resolver.Resolve(Request(S01,
            [new("first", FirstBinding, new(0, 0, .75, 1)),
             new("second", FirstBinding, new(.5, 0, .5, 1))],
            [Resolved(FirstBinding, Left)], [Known(S01, Left, 500, 500)], overlap));

        Assert.Equal(status, result.Status);
        Assert.Equal(new[] { "first", "second" }, result.Targets.Select(target => target.PositionId));
        Assert.Equal(new[] { "first", "second" }, result.Findings.Select(finding => finding.PositionId));
        Assert.All(result.Findings, finding => Assert.Equal(FitFindingKind.Overlap, finding.Kind));
    }

    [Theory]
    [InlineData(2000, 739)]
    [InlineData(1040, 1050)]
    public void MinimumOutsideTheWorkAreaIsInvalidEvenWhenOverlapIsAllowed(int width, int height)
    {
        var result = Resolver.Resolve(Request(S01,
            [new("oversize", FirstBinding, new(0, 0, 1, 1)),
             new("valid", SecondBinding, new(0, 0, 1, 1))],
            [Resolved(FirstBinding, Left), Resolved(SecondBinding, Right)],
            [Known(S01, Left, width, height), Known(S01, Right, 800, 800)], OverlapPolicy.Allow));

        Assert.Equal(LayoutStatus.Invalid, result.Status);
        Assert.Equal("valid", Assert.Single(result.Targets).PositionId);
        var finding = Assert.Single(result.Findings);
        Assert.Equal("oversize", finding.PositionId);
        Assert.Equal(FitFindingKind.CannotFit, finding.Kind);
    }

    [Fact]
    public void RoundedAwayPositionProducesACannotFitFinding()
    {
        var result = Resolver.Resolve(Request(S01, [new("tiny", FirstBinding, new(0, 0, .0001, 1))],
            [Resolved(FirstBinding, Left)], [InstallationMinimum], OverlapPolicy.Allow));

        Assert.Equal(LayoutStatus.Invalid, result.Status);
        Assert.Empty(result.Targets);
        Assert.Equal(FitFindingKind.CannotFit, Assert.Single(result.Findings).Kind);
    }

    [Fact]
    public void MissingAndAmbiguousMonitorsRetainPositionSpecificFindings()
    {
        var result = Resolver.Resolve(Request(S01,
            [new("missing", SecondBinding, new(0, 0, 1, 1)),
             new("ambiguous", S05.BindingId, new(0, 0, 1, 1)),
             new("valid", FirstBinding, new(0, 0, 1, 1))],
            [S05, S06Missing, Resolved(FirstBinding, Left)], [InstallationMinimum]));

        Assert.Equal(LayoutStatus.NeedsInformation, result.Status);
        Assert.Equal("valid", Assert.Single(result.Targets).PositionId);
        Assert.Equal(new (FitFindingKind, string?)[] {
            (FitFindingKind.MissingMonitor, "missing"), (FitFindingKind.AmbiguousMonitor, "ambiguous")
        },
            result.Findings.Select(finding => (finding.Kind, finding.PositionId)));
    }

    [Theory]
    [InlineData(ConstraintState.Unknown, LayoutStatus.NeedsInformation, FitFindingKind.UnknownConstraint)]
    [InlineData(ConstraintState.Unsupported, LayoutStatus.Invalid, FitFindingKind.CannotFit)]
    public void UnavailableEvidenceKeepsItsReason(ConstraintState state, LayoutStatus status, FitFindingKind kind)
    {
        var evidence = new WindowConstraints(state, null, Left, Pixels, 1, ConstraintEvidenceSource.Unavailable,
            "Sizing evidence is unavailable for this fixture.");
        var result = Resolver.Resolve(WithLeftSizing([evidence]));

        Assert.Equal(status, result.Status);
        Assert.Empty(result.Targets);
        Assert.Equal(new(kind, "full", evidence.Reason), Assert.Single(result.Findings));
    }

    [Fact]
    public void AbsentOrConflictingEvidenceCannotEstablishFit()
    {
        var absent = Resolver.Resolve(WithLeftSizing([Known(S01, Right, 800, 800)]));
        var mixed = Resolver.Resolve(WithLeftSizing([InstallationMinimum, Known(S01, Left, 1100, 750)]));

        foreach (var result in new[] { absent, mixed })
        {
            Assert.Equal(LayoutStatus.NeedsInformation, result.Status);
            Assert.Empty(result.Targets);
            Assert.Equal(FitFindingKind.UnknownConstraint, Assert.Single(result.Findings).Kind);
        }

        var repeated = Resolver.Resolve(WithLeftSizing([InstallationMinimum, InstallationMinimum]));
        Assert.Equal(LayoutStatus.Ready, repeated.Status);
        Assert.Same(InstallationMinimum, Assert.Single(repeated.Targets).Constraints);
    }

    [Fact]
    public void RequestRejectsStaleEvidenceAndTargetRequiresRevalidation()
    {
        Assert.Throws<ArgumentException>(() => Request(S06, [new("full", FirstBinding, new(0, 0, 1, 1))],
            [Resolved(FirstBinding, Left)], [InstallationMinimum]));

        var result = Resolver.Resolve(WithLeftSizing([InstallationMinimum]));
        var target = Assert.Single(result.Targets);
        Assert.Equal(S01.Revision, result.SnapshotRevision);
        Assert.Equal(result.SnapshotRevision, target.SnapshotRevision);
        Assert.True(target.IsCurrent(S01));
        Assert.False(target.IsCurrent(S06));
    }

    private static LayoutRequest WithLeftSizing(ImmutableArray<WindowConstraints> constraints) =>
        Request(S01, [new("full", FirstBinding, new(0, 0, 1, 1))], [Resolved(FirstBinding, Left)], constraints);

    private static LayoutRequest Request(DisplaySnapshot snapshot, ImmutableArray<LayoutPosition> positions,
        ImmutableArray<MonitorMatchResult> matches, ImmutableArray<WindowConstraints> constraints,
        OverlapPolicy overlap = OverlapPolicy.Disallow) =>
        new(new("fixture", ImmutableDictionary<string, double>.Empty, positions, OverflowPolicy.ReportCapacity, overlap),
            snapshot, matches, constraints);

    private static MonitorMatchResult Resolved(string binding, DisplayId display) =>
        new(binding, MonitorMatchStatus.Resolved, [display]);

    private static WindowConstraints Known(DisplaySnapshot snapshot, DisplayId display, double width, double height)
    {
        var space = snapshot.RequireDisplay(display).Space;
        return new(ConstraintState.Known, new(width, height, space), display, space, snapshot.Revision,
            ConstraintEvidenceSource.Simulated, "Fixture minimum.");
    }
}

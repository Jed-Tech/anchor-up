using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.TestSupport;

public static class Scenarios
{
    public const CoordinateSpace Pixels = CoordinateSpace.WindowsPhysicalPixels;
    public static readonly DisplayId Left = new("synthetic-left");
    public static readonly DisplayId Right = new("synthetic-right");
    public static readonly WindowIdentity Client = new("synthetic-client-1");
    public static readonly Guid Batch = Guid.Parse("94b00c9b-39e2-426c-86bd-af20b64d20d8");

    public static readonly DisplaySnapshot S01 = new(1,
    [
        Display(Left, 0, 0, 1920, 1080, 1040, 1, true),
        Display(Right, 1920, 0, 1920, 1080, 1040, 1, false)
    ]);
    public static readonly LayoutDefinition Compatibility = Definition(
        new("m1-left", "m1", new(0, 0, .5, 1)),
        new("m1-right", "m1", new(.5, 0, .5, 1)),
        new("m2-left", "m2", new(0, 0, .5, 1)),
        new("m2-right", "m2", new(.5, 0, .5, 1)));
    public static readonly WindowConstraints InstallationMinimum = new(ConstraintState.Known,
        new(1040, 739, Pixels), Left, Pixels, 1, ConstraintEvidenceSource.InstallationObservation,
        "One existing Windows install at 100% scaling.");

    public static readonly LayoutRequest S02 = new(Definition(new LayoutPosition("m1-left", "m1", new(0, 0, .5, 1))),
        S01, [new("m1", MonitorMatchStatus.Resolved, [Left])], [InstallationMinimum]);
    public static readonly LayoutResolution S02Expected = new(LayoutStatus.Ready, 1,
        [new("m1-left", Left, new(0, 0, 1040, 739, Pixels), InstallationMinimum, true, new("m1", 0))],
        [new(FitFindingKind.Overlap, "m1-left", "Explicitly permitted by the fixture.")]);

    public static readonly DisplaySnapshot S03 = new(1,
    [
        Display(Left, -2560, -160, 2560, 1440, 1400, 1, false),
        Display(Right, 0, 0, 1080, 1920, 1872, 1, true)
    ]);
    public static readonly DisplaySnapshot S04 = new(1,
    [
        Display(Left, -2560, 0, 2560, 1440, 1400, 1.5, false),
        Display(Right, 0, 0, 1920, 1080, 1040, 1, true)
    ]);
    public static readonly EvidenceBinding SameModel = new("same", new(Manufacturer: "Fixture", Product: "Twin"));
    public static readonly MonitorMatchResult S05 = new("same", MonitorMatchStatus.Ambiguous, [Left, Right]);

    public static readonly DisplaySnapshot S06 = new(2, [S01.RequireDisplay(Left)]);
    public static readonly MonitorMatchResult S06Missing = new("m2", MonitorMatchStatus.Missing, []);
    public static readonly FitFinding S06Stale = new(FitFindingKind.StaleRevision, "m1-left", "Revalidate the target.");
    public static readonly WindowConstraints S07Oversize = new(ConstraintState.Known,
        new(2000, 1100, Pixels), Left, Pixels, 1, ConstraintEvidenceSource.Simulated, "Synthetic oversize minimum.");
    public static readonly WindowConstraints S07Unknown = new(ConstraintState.Unknown, null, Left, Pixels, 1,
        ConstraintEvidenceSource.Unavailable, "The backend has no sizing evidence.");
    public static readonly LayoutResolution S07CannotFit = new(LayoutStatus.Invalid, 1, [],
        [new(FitFindingKind.CannotFit, "m1-left", "The minimum exceeds the work area.")]);
    public static readonly LayoutResolution S07NeedsInformation = new(LayoutStatus.NeedsInformation, 1, [],
        [new(FitFindingKind.UnknownConstraint, "m1-left", "The minimum is unknown.")]);

    public static readonly WindowDescriptor S08Window = new(Client, DateTimeOffset.UnixEpoch,
        new(40, 50, 1100, 760, Pixels), WindowState.Normal, WindowCapabilities.Observe | WindowCapabilities.Move, WindowReadiness.Ready);
    public static readonly BatchProgress S08Busy = new(Batch, BatchStatus.Busy, EvidenceKind.Simulated, new(1, 0, 0, 0, 0), []);
    public static readonly BatchOutcome S08Failed = new(Batch, BatchStatus.Failed, EvidenceKind.Simulated,
        new(0, 0, 1, 0, 0), [new(Client, OperationStatus.Failed, new(0, 0, 1040, 739, Pixels),
            S08Window.VisibleBounds, 2, "Synthetic move failure.")], "Synthetic batch failure.");
    public static readonly BatchOutcome S08Released = new(Batch, BatchStatus.Released, EvidenceKind.Simulated,
        new(0, 0, 0, 1, 0), [new(Client, OperationStatus.Released, null, S08Window.VisibleBounds, 0, "Manual adjustment.")]);
    public static readonly BatchOutcome S08Cancelled = new(Batch, BatchStatus.Cancelled, EvidenceKind.Simulated,
        new(0, 0, 0, 0, 1), [new(Client, OperationStatus.Cancelled, null, null, 0, "Requested cancellation.")]);
    public static readonly BatchOutcome S08Completed = new(Batch, BatchStatus.Completed, EvidenceKind.Simulated,
        new(0, 1, 0, 0, 0), [new(Client, OperationStatus.Succeeded, new(0, 0, 1040, 739, Pixels),
            new(0, 0, 1040, 739, Pixels), 1)]);

    public static readonly AppSettingsV1 S09 = new(1, Compatibility,
        [new("m1", S01.Displays[0].Identity), new("m2", S01.Displays[1].Identity)],
        new("synthetic-client.exe", "Fixture", null), [new(ShortcutAction.ArrangeAll, ShortcutModifiers.Control, "F8")],
        TrayAction.OpenPanel, DiagnosticPreference.Normal);

    private static DisplayDescriptor Display(DisplayId id, int x, int y, int width, int height, int workHeight, double scale, bool primary) =>
        new(id, new(Manufacturer: "Fixture", Product: "Twin"),
            new(x, y, width, height, Pixels), new(x, y, width, workHeight, Pixels),
            new(width, height), scale, primary);

    private static LayoutDefinition Definition(params LayoutPosition[] positions) =>
        new("compatibility", ImmutableDictionary<string, double>.Empty, [.. positions], OverflowPolicy.RepeatAndStack, OverlapPolicy.Allow);
}

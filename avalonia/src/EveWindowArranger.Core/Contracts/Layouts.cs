using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace EveWindowArranger.Core.Contracts;

public readonly record struct NormalizedRect
{
    [JsonConstructor]
    public NormalizedRect(double x, double y, double width, double height)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(width) || !double.IsFinite(height) ||
            x < 0 || y < 0 || width <= 0 || height <= 0 || x + width > 1 || y + height > 1)
            throw new ArgumentException("Layout fractions must describe a positive rectangle inside the work area.");

        (X, Y, Width, Height) = (x, y, width, height);
    }

    public double X { get; }
    public double Y { get; }
    public double Width { get; }
    public double Height { get; }
}

public sealed record LayoutPosition
{
    [JsonConstructor]
    public LayoutPosition(string id, string bindingId, NormalizedRect intent)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(bindingId);
        if (intent.Width <= 0 || intent.Height <= 0)
            throw new ArgumentException("Position intent must have positive dimensions.", nameof(intent));

        (Id, BindingId, Intent) = (id, bindingId, intent);
    }

    public string Id { get; }
    public string BindingId { get; }
    public NormalizedRect Intent { get; }
}

public enum OverflowPolicy { ReportCapacity, RepeatAndStack }
public enum OverlapPolicy { Disallow, Allow }

public sealed record LayoutDefinition
{
    [JsonConstructor]
    public LayoutDefinition(string presetId, ImmutableDictionary<string, double> parameters,
        ImmutableArray<LayoutPosition> positions, OverflowPolicy overflow, OverlapPolicy overlap)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(presetId);
        ArgumentNullException.ThrowIfNull(parameters);
        if (parameters.Any(parameter => string.IsNullOrWhiteSpace(parameter.Key) || !double.IsFinite(parameter.Value)) ||
            positions.IsDefaultOrEmpty || positions.Any(position => position is null) ||
            positions.Select(position => position.Id).Distinct(StringComparer.Ordinal).Count() != positions.Length ||
            !Enum.IsDefined(overflow) || !Enum.IsDefined(overlap))
            throw new ArgumentException("Layout positions, parameters, or policies are invalid.");

        (PresetId, Parameters, Positions, Overflow, Overlap) = (presetId, parameters, positions, overflow, overlap);
    }

    public string PresetId { get; }
    public ImmutableDictionary<string, double> Parameters { get; }
    public ImmutableArray<LayoutPosition> Positions { get; }
    public OverflowPolicy Overflow { get; }
    public OverlapPolicy Overlap { get; }
}

public sealed record LayoutRequest
{
    public LayoutRequest(LayoutDefinition definition, DisplaySnapshot displays,
        ImmutableArray<MonitorMatchResult> matches, ImmutableArray<WindowConstraints> constraints)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(displays);
        if (matches.IsDefault || constraints.IsDefault || matches.Any(match => match is null) ||
            constraints.Any(constraint => constraint is null) ||
            matches.Select(match => match.BindingId).Distinct(StringComparer.Ordinal).Count() != matches.Length ||
            definition.Positions.Any(position => matches.All(match => match.BindingId != position.BindingId)))
            throw new ArgumentException("Supply one result per layout binding and an explicit constraints collection.");

        foreach (var candidate in matches.SelectMany(match => match.Candidates))
            displays.RequireDisplay(candidate);
        foreach (var match in matches.Where(match => match.Candidates.Length == 1))
            if (displays.RequireDisplay(match.Candidates[0]).UnavailableReason != match.UnavailableReason)
                throw new ArgumentException("Surface availability does not match the supplied snapshot.");
        foreach (var constraint in constraints)
        {
            var display = displays.RequireDisplay(constraint.Display);
            if (constraint.Space != display.Space || constraint.Revision != displays.Revision)
                throw new ArgumentException("Constraint context does not match the supplied display snapshot.");
        }

        (Definition, Displays, Matches, Constraints) = (definition, displays, matches, constraints);
    }

    public LayoutDefinition Definition { get; }
    public DisplaySnapshot Displays { get; }
    public ImmutableArray<MonitorMatchResult> Matches { get; }
    public ImmutableArray<WindowConstraints> Constraints { get; }
}

public sealed record ResolvedTarget
{
    public ResolvedTarget(string positionId, DisplayId display, DesktopRect bounds,
        WindowConstraints constraints, bool permitsOverlap)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(positionId);
        ArgumentNullException.ThrowIfNull(constraints);
        if (display != constraints.Display || bounds.Space != constraints.Space || bounds.Width <= 0 || bounds.Height <= 0)
            throw new ArgumentException("Target bounds do not match the constraint context.");

        (PositionId, Display, Bounds, Constraints, PermitsOverlap) =
            (positionId, display, bounds, constraints, permitsOverlap);
    }

    public string PositionId { get; }
    public DisplayId Display { get; }
    public DesktopRect Bounds { get; }
    public WindowConstraints Constraints { get; }
    public bool PermitsOverlap { get; }
    public long SnapshotRevision => Constraints.Revision;

    public bool IsCurrent(DisplaySnapshot snapshot) => SnapshotRevision == snapshot.Revision &&
        snapshot.Displays.Any(display => display.Id == Display && display.Space == Bounds.Space);
}

public enum LayoutStatus { Ready, NeedsInformation, Invalid }
public enum FitFindingKind { Overlap, MissingMonitor, AmbiguousMonitor, UnknownConstraint, CannotFit, StaleRevision }
public sealed record FitFinding(FitFindingKind Kind, string? PositionId, string Reason);

public sealed record LayoutResolution
{
    public LayoutResolution(LayoutStatus status, long snapshotRevision, ImmutableArray<ResolvedTarget> targets,
        ImmutableArray<FitFinding> findings)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(snapshotRevision);
        if (!Enum.IsDefined(status) || targets.IsDefault || findings.IsDefault ||
            targets.Any(target => target is null || target.SnapshotRevision != snapshotRevision) ||
            findings.Any(finding => finding is null) ||
            targets.Select(target => target.PositionId).Distinct(StringComparer.Ordinal).Count() != targets.Length ||
            (status == LayoutStatus.Ready && (targets.IsEmpty || targets.Any(target => target.Constraints.State is not (ConstraintState.Known or ConstraintState.MoveOnly)))))
            throw new ArgumentException("Layout resolution status, targets, and snapshot revision disagree.");

        (Status, SnapshotRevision, Targets, Findings) = (status, snapshotRevision, targets, findings);
    }

    public LayoutStatus Status { get; }
    public long SnapshotRevision { get; }
    public ImmutableArray<ResolvedTarget> Targets { get; }
    public ImmutableArray<FitFinding> Findings { get; }
}

public interface ILayoutResolver
{
    LayoutResolution Resolve(LayoutRequest request);
}

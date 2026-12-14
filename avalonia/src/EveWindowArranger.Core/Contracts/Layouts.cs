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

    public ExplicitLayoutIntent ExplicitIntent() => new(Definition, Displays.Revision, Matches, Constraints);

    public SlotKey SlotFor(LayoutPosition position) => new(position.BindingId,
        Definition.Positions.TakeWhile(item => item.Id != position.Id).Count(item => item.BindingId == position.BindingId));

    public bool Accepts(LayoutResolution resolution, SizingPolicy policy)
    {
        if (resolution.Status != LayoutStatus.Ready || resolution.SnapshotRevision != Displays.Revision ||
            resolution.Targets.Length != Definition.Positions.Length || policy == SizingPolicy.Resizable)
            return false;
        foreach (var (position, target) in Definition.Positions.Zip(resolution.Targets))
        {
            var match = Matches.Single(item => item.BindingId == position.BindingId);
            if (target.PositionId != position.Id || target.Slot != SlotFor(position) || target.Policy != policy ||
                target.Display != match.ResolvedDisplay || !target.Fits(Displays))
                return false;
            if (policy == SizingPolicy.StrictFixture &&
                !Constraints.Where(item => item.Display == target.Display).Distinct().SequenceEqual([target.Constraints]))
                return false;
        }
        return true;
    }
}

public enum SizingPolicy { StrictFixture, MoveOnly, Resizable }
public enum HorizontalAnchor { Left, Right }
public enum VerticalAnchor { Top, Bottom }

public sealed record SlotKey
{
    public SlotKey(string bindingId, int index)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bindingId);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        BindingId = bindingId;
        Index = index;
    }

    public string BindingId { get; }
    public int Index { get; }
}

public sealed record ResolvedTarget
{
    public ResolvedTarget(string positionId, DisplayId display, DesktopRect bounds,
        WindowConstraints constraints, bool permitsOverlap, SlotKey slot, SizingPolicy policy = SizingPolicy.StrictFixture,
        HorizontalAnchor horizontal = HorizontalAnchor.Left, VerticalAnchor vertical = VerticalAnchor.Top)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(positionId);
        ArgumentNullException.ThrowIfNull(constraints);
        ArgumentNullException.ThrowIfNull(slot);
        if (!Enum.IsDefined(policy) || !Enum.IsDefined(horizontal) || !Enum.IsDefined(vertical))
            throw new ArgumentException("Invalid sizing policy or anchor side.");
        if (display != constraints.Display || bounds.Space != constraints.Space || bounds.Width <= 0 || bounds.Height <= 0)
            throw new ArgumentException("Target bounds do not match the constraint context.");

        (PositionId, Display, Bounds, Constraints, PermitsOverlap) =
            (positionId, display, bounds, constraints, permitsOverlap);
        (Slot, Policy, Horizontal, Vertical) = (slot, policy, horizontal, vertical);
    }

    public SlotKey Slot { get; }
    public SizingPolicy Policy { get; }
    public HorizontalAnchor Horizontal { get; }
    public VerticalAnchor Vertical { get; }
    public double AnchorX => Horizontal == HorizontalAnchor.Left ? Bounds.X : Bounds.X + Bounds.Width;
    public double AnchorY => Vertical == VerticalAnchor.Top ? Bounds.Y : Bounds.Y + Bounds.Height;
    public string PositionId { get; }
    public DisplayId Display { get; }
    public DesktopRect Bounds { get; }
    public WindowConstraints Constraints { get; }
    public bool PermitsOverlap { get; }
    public long SnapshotRevision => Constraints.Revision;

    public bool IsCurrent(DisplaySnapshot snapshot) => SnapshotRevision == snapshot.Revision &&
        snapshot.Displays.Any(display => display.Id == Display && display.IsAvailable && display.Space == Bounds.Space);

    internal bool HasUsableSize => Policy switch
    {
        SizingPolicy.StrictFixture => Constraints.Minimum is { } minimum && Bounds.Width >= minimum.Width && Bounds.Height >= minimum.Height,
        SizingPolicy.MoveOnly => Constraints.State == ConstraintState.MoveOnly,
        SizingPolicy.Resizable => Constraints.State is ConstraintState.Known or ConstraintState.Unknown &&
            (Bounds.Space != CoordinateSpace.WindowsPhysicalPixels || Bounds.Width >= 640 && Bounds.Height >= 480),
        _ => false
    };

    public bool Fits(DisplaySnapshot snapshot)
    {
        if (!IsCurrent(snapshot) || !HasUsableSize)
            return false;
        var work = snapshot.RequireDisplay(Display).WorkArea;
        return Policy == SizingPolicy.Resizable
            ? AnchorX >= work.X && AnchorX <= work.X + work.Width && AnchorY >= work.Y && AnchorY <= work.Y + work.Height
            : work.Contains(Bounds);
    }
}

public enum LayoutStatus { Ready, NeedsInformation, Invalid }
public enum FitFindingKind { Overlap, MissingMonitor, AmbiguousMonitor, UnknownConstraint, CannotFit, StaleRevision,
    UnavailableMonitor, NoEnabled, NoneConnected }
public sealed record FitFinding(FitFindingKind Kind, string? PositionId, string Reason, string? BindingId = null, int? SlotIndex = null);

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
            targets.DistinctBy(target => target.Slot).Count() != targets.Length ||
            (status == LayoutStatus.Ready && (targets.IsEmpty || targets.Any(target => !target.HasUsableSize || target.Policy != targets[0].Policy))))
            throw new ArgumentException("Layout resolution status, targets, and snapshot revision disagree.");

        (Status, SnapshotRevision, Targets, Findings) = (status, snapshotRevision, targets, findings);
    }

    public LayoutStatus Status { get; }
    public long SnapshotRevision { get; }
    public ImmutableArray<ResolvedTarget> Targets { get; }
    public ImmutableArray<FitFinding> Findings { get; }

    public static LayoutResolution ValidateProjection(MonitorSelection selection, ImmutableArray<ResolvedTarget> targets)
    {
        var snapshot = selection.Snapshot;
        if (selection.Status != SelectionStatus.Ready)
            return new(selection.Status == SelectionStatus.Invalid ? LayoutStatus.Invalid : LayoutStatus.NeedsInformation,
                snapshot.Revision, [], selection.Findings);

        LayoutResolution Reject(FitFindingKind kind, string reason, SlotKey? slot = null) =>
            new(kind is FitFindingKind.StaleRevision or FitFindingKind.UnknownConstraint ? LayoutStatus.NeedsInformation : LayoutStatus.Invalid,
                snapshot.Revision, [], [new(kind, null, reason, slot?.BindingId, slot?.Index)]);

        if (targets.IsDefault || targets.Any(target => target is null) ||
            targets.Length != selection.Monitors.Sum(item => item.Capacity) ||
            targets.DistinctBy(target => target.PositionId).Count() != targets.Length)
            return Reject(FitFindingKind.CannotFit, "Supply exactly one projected frame per selected slot.");

        var offset = 0;
        foreach (var monitor in selection.Monitors)
        {
            var constraints = targets[offset].Constraints;
            for (var index = 0; index < monitor.Capacity; index++)
            {
                var slot = new SlotKey(monitor.Binding.Id, index);
                var target = targets[offset++];
                if (target.Slot != slot || target.Policy != SizingPolicy.Resizable ||
                    (target.Horizontal, target.Vertical) != monitor.AnchorFor(index))
                    return Reject(FitFindingKind.CannotFit, "Incorrect slot order, anchor sides or sizing policy.", slot);
                if (target.Display != monitor.Display || !target.IsCurrent(snapshot))
                    return Reject(FitFindingKind.StaleRevision, "Frame does not belong to the selected surface and revision.", slot);
                if (target.Constraints != constraints)
                    return Reject(FitFindingKind.UnknownConstraint, "Conflicting sizing evidence for one surface.", slot);
                if (!target.Fits(snapshot))
                    return Reject(FitFindingKind.CannotFit, "Unsupported sizing, invalid dimensions or invisible anchor.", slot);
            }
        }
        return new(LayoutStatus.Ready, snapshot.Revision, targets, []);
    }
}

public interface ILayoutResolver
{
    LayoutResolution Resolve(LayoutRequest request);
}

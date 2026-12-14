using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Core.Layouts;

public sealed class AdaptiveLayoutResolver : ILayoutResolver
{
    public LayoutResolution Resolve(LayoutRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var matches = request.Matches.ToDictionary(match => match.BindingId, StringComparer.Ordinal);
        var sizing = request.Constraints.Distinct().ToLookup(constraint => constraint.Display);
        var targets = ImmutableArray.CreateBuilder<ResolvedTarget>();
        var findings = ImmutableArray.CreateBuilder<FitFinding>();
        var overlapReasons = new Dictionary<string, string>(StringComparer.Ordinal);
        var permitsOverlap = request.Definition.Overlap == OverlapPolicy.Allow;

        foreach (var position in request.Definition.Positions)
        {
            var match = matches[position.BindingId];
            if (match.ResolvedDisplay is not { } displayId)
            {
                findings.Add(match.Status switch
                {
                    MonitorMatchStatus.Unavailable => new(FitFindingKind.UnavailableMonitor, position.Id,
                        $"Surface unavailable: {match.UnavailableReason}."),
                    MonitorMatchStatus.Missing => new(FitFindingKind.MissingMonitor, position.Id, "The saved monitor is missing."),
                    _ => new(FitFindingKind.AmbiguousMonitor, position.Id, "The saved monitor matches multiple displays.")
                });
                continue;
            }

            var evidence = sizing[displayId];
            var constraint = evidence.FirstOrDefault();
            if (evidence.Skip(1).Any())
            {
                findings.Add(new(FitFindingKind.UnknownConstraint, position.Id,
                    "Multiple sizing records are available. Supply one record for this display."));
                continue;
            }

            if (constraint?.Minimum is not { } minimum)
            {
                var kind = constraint?.State == ConstraintState.Unsupported
                    ? FitFindingKind.CannotFit : FitFindingKind.UnknownConstraint;
                findings.Add(new(kind, position.Id, constraint?.Reason ?? "No sizing evidence was supplied for this display."));
                continue;
            }

            var workArea = request.Displays.RequireDisplay(displayId).WorkArea;
            var intent = position.Intent;
            var round = workArea.Space == CoordinateSpace.WindowsPhysicalPixels;
            var left = ProjectEdge(intent.X, workArea.Width, round);
            var right = ProjectEdge(intent.X + intent.Width, workArea.Width, round);
            var top = ProjectEdge(intent.Y, workArea.Height, round);
            var bottom = ProjectEdge(intent.Y + intent.Height, workArea.Height, round);
            if (minimum.Width > workArea.Width || minimum.Height > workArea.Height)
            {
                findings.Add(new(FitFindingKind.CannotFit, position.Id,
                    "The supplied minimum window size exceeds the work area."));
                continue;
            }

            if (left == right || top == bottom)
            {
                findings.Add(new(FitFindingKind.CannotFit, position.Id,
                    "The requested slot has no usable area in desktop coordinates."));
                continue;
            }

            var (x, width) = FitAxis(left, right, workArea.Width, minimum.Width);
            var (y, height) = FitAxis(top, bottom, workArea.Height, minimum.Height);
            if (width > right - left || height > bottom - top)
                overlapReasons[position.Id] = "Meeting the minimum window size extends beyond the requested slot.";

            var bounds = new DesktopRect(workArea.X + x, workArea.Y + y, width, height, workArea.Space);
            targets.Add(new(position.Id, displayId, bounds, constraint, permitsOverlap, request.SlotFor(position)));
        }

        for (var index = 0; index < targets.Count; index++)
        {
            var current = targets[index];
            for (var next = index + 1; next < targets.Count; next++)
            {
                var other = targets[next];
                if (current.Display != other.Display || !Intersects(current.Bounds, other.Bounds))
                    continue;

                overlapReasons.TryAdd(current.PositionId, "The target intersects another target on this display.");
                overlapReasons.TryAdd(other.PositionId, "The target intersects another target on this display.");
            }
        }

        var status = findings.Any(finding => finding.Kind == FitFindingKind.CannotFit) ||
            (!permitsOverlap && overlapReasons.Count > 0)
            ? LayoutStatus.Invalid
            : findings.Count > 0 ? LayoutStatus.NeedsInformation : LayoutStatus.Ready;

        foreach (var target in targets)
        {
            if (overlapReasons.TryGetValue(target.PositionId, out var reason))
                findings.Add(new(FitFindingKind.Overlap, target.PositionId, reason));
        }

        return new(status, request.Displays.Revision, targets.ToImmutable(), findings.ToImmutable());
    }

    private static double ProjectEdge(double fraction, double extent, bool round)
    {
        var offset = fraction * extent;
        return round ? Math.Round(offset, MidpointRounding.AwayFromZero) : offset;
    }

    private static (double Offset, double Length) FitAxis(double start, double end, double extent, double minimum)
    {
        var drawnLength = end - start;
        if (drawnLength >= minimum)
            return (start, drawnLength);

        // Grow inward from the trailing work-area edge. Interior slots keep their
        // leading edge whenever there is enough room to do so.
        return (Math.Min(start, extent - minimum), minimum);
    }

    private static bool Intersects(DesktopRect first, DesktopRect second) =>
        first.X < second.X + second.Width && second.X < first.X + first.Width &&
        first.Y < second.Y + second.Height && second.Y < first.Y + first.Height;
}

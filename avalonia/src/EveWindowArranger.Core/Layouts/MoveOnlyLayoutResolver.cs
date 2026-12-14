using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Core.Layouts;

/// <summary>Projects destination slots without claiming a minimum window size.</summary>
public sealed class MoveOnlyLayoutResolver : ILayoutResolver
{
    public LayoutResolution Resolve(LayoutRequest request)
    {
        var targets = ImmutableArray.CreateBuilder<ResolvedTarget>();
        var findings = ImmutableArray.CreateBuilder<FitFinding>();
        foreach (var position in request.Definition.Positions)
        {
            var match = request.Matches.Single(item => item.BindingId == position.BindingId);
            if (match.ResolvedDisplay is not { } id)
            {
                findings.Add(match.Status == MonitorMatchStatus.Unavailable
                    ? new(FitFindingKind.UnavailableMonitor, position.Id, $"Surface unavailable: {match.UnavailableReason}.")
                    : new(match.Status == MonitorMatchStatus.Missing ? FitFindingKind.MissingMonitor :
                        FitFindingKind.AmbiguousMonitor, position.Id, "Select a destination display."));
                continue;
            }
            var display = request.Displays.RequireDisplay(id);
            var work = display.WorkArea;
            var intent = position.Intent;
            double Edge(double value) => work.Space == CoordinateSpace.WindowsPhysicalPixels
                ? Math.Round(value, MidpointRounding.AwayFromZero) : value;
            var x = Edge(intent.X * work.Width);
            var y = Edge(intent.Y * work.Height);
            var right = Edge((intent.X + intent.Width) * work.Width);
            var bottom = Edge((intent.Y + intent.Height) * work.Height);
            if (right <= x || bottom <= y)
            {
                findings.Add(new(FitFindingKind.CannotFit, position.Id, "The destination slot has no usable area."));
                continue;
            }
            var evidence = new WindowConstraints(ConstraintState.MoveOnly, null, id, work.Space,
                request.Displays.Revision, ConstraintEvidenceSource.Unavailable,
                "Window size is checked when arranging; windows are not resized.");
            targets.Add(new(position.Id, id, new(work.X + x, work.Y + y, right - x, bottom - y, work.Space),
                evidence, request.Definition.Overlap == OverlapPolicy.Allow, request.SlotFor(position), SizingPolicy.MoveOnly));
        }
        for (var i = 0; i < targets.Count; i++)
        for (var j = i + 1; j < targets.Count; j++)
        {
            var a = targets[i];
            var b = targets[j];
            if (a.Display == b.Display && a.Bounds.X < b.Bounds.X + b.Bounds.Width &&
                b.Bounds.X < a.Bounds.X + a.Bounds.Width && a.Bounds.Y < b.Bounds.Y + b.Bounds.Height &&
                b.Bounds.Y < a.Bounds.Y + a.Bounds.Height)
                findings.Add(new(FitFindingKind.Overlap, a.PositionId, "Destination slots overlap."));
        }
        var status = findings.Any(f => f.Kind is FitFindingKind.CannotFit or FitFindingKind.Overlap) ? LayoutStatus.Invalid :
            findings.Any(f => f.Kind != FitFindingKind.Overlap) ? LayoutStatus.NeedsInformation :
            LayoutStatus.Ready;
        return new(status, request.Displays.Revision, targets.ToImmutable(), findings.ToImmutable());
    }
}

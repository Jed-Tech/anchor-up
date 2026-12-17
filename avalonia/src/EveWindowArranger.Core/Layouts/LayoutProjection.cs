using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Core.Layouts;

public static class LayoutProjection
{
    private enum Axis { Fixed, Split, Tile }

    private static (Axis X, Axis Y) Axes(MonitorPreset preset) => preset switch
    {
        MonitorPreset.Full => (Axis.Fixed, Axis.Fixed),
        MonitorPreset.HalvesLeftRight => (Axis.Split, Axis.Fixed),
        MonitorPreset.HalvesUpDown => (Axis.Fixed, Axis.Split),
        MonitorPreset.Corners => (Axis.Split, Axis.Split),
        MonitorPreset.HorizontalTiles => (Axis.Tile, Axis.Fixed),
        MonitorPreset.VerticalTiles => (Axis.Fixed, Axis.Tile),
        MonitorPreset.DiagonalTiles => (Axis.Tile, Axis.Tile),
        MonitorPreset.HalvesTiledLeftRight => (Axis.Split, Axis.Tile),
        _ => throw new ArgumentOutOfRangeException(nameof(preset))
    };

    public static (int Width, int Height) Size(MonitorPreset preset, int width, int height,
        int? requestedWidth = null, int? requestedHeight = null)
    {
        if (width <= 0 || height <= 0 || requestedWidth is <= 0 || requestedHeight is <= 0)
            throw new ArgumentException("Physical dimensions must be positive.");
        var (x, y) = Axes(preset);
        return (Extent(x, width, requestedWidth, 640, 1040), Extent(y, height, requestedHeight, 480, 739));
    }

    private static int Extent(Axis axis, int usable, int? requested, int floor, int preferred)
    {
        if (axis == Axis.Fixed)
            return Math.Max(floor, usable);
        // Both ratios have an exact denominator of 40. Round once, half up.
        var natural = (int)((usable * (axis == Axis.Split ? 21L : 32L) + 20) / 40);
        return Math.Clamp(requested ?? Math.Max(preferred, natural), floor, Math.Max(floor, usable - 10));
    }

    private static int Offset(Axis axis, int usable, int size, int index, int count)
    {
        if (axis != Axis.Tile || count == 1)
            return 0;
        var intervals = count - 1;
        long travel = Math.Max(usable - size, intervals * 10);
        return (int)((travel * index + intervals / 2) / intervals);
    }

    public static LayoutResolution Resolve(MonitorSelection selection) => Preview(selection).Resolution;

    public static (LayoutResolution Resolution, ImmutableArray<DesktopRect> Outlines) Preview(MonitorSelection selection)
    {
        var snapshot = selection.Snapshot;
        var targets = ImmutableArray.CreateBuilder<ResolvedTarget>();
        foreach (var monitor in selection.Monitors)
        {
            var work = snapshot.RequireDisplay(monitor.Display).WorkArea;
            if (work.Space != CoordinateSpace.WindowsPhysicalPixels ||
                work.Width > int.MaxValue || work.Height > int.MaxValue)
                return (new(LayoutStatus.Invalid, snapshot.Revision, [],
                    [new(FitFindingKind.CannotFit, null, "Expected Windows physical pixels.", monitor.Binding.Id)]), []);

            var width = (int)work.Width;
            var height = (int)work.Height;
            var (w, h) = Size(monitor.Preset, width, height, monitor.Saved?.WidthPx, monitor.Saved?.HeightPx);
            var (x, y) = Axes(monitor.Preset);
            var constraints = new WindowConstraints(ConstraintState.Unknown, null, monitor.Display, work.Space,
                snapshot.Revision, ConstraintEvidenceSource.Unavailable, "Client minimum is unknown.");
            for (var i = 0; i < monitor.Capacity; i++)
            {
                var (horizontal, vertical) = monitor.AnchorFor(i);
                var left = horizontal == HorizontalAnchor.Right ? width - w : Offset(x, width, w, i, monitor.Count);
                var top = vertical == VerticalAnchor.Bottom ? height - h : Offset(y, height, h, i % monitor.Count, monitor.Count);
                var bounds = new DesktopRect(work.X + left, work.Y + top, w, h, work.Space);
                targets.Add(new($"{monitor.Binding.Id}:{i}", monitor.Display, bounds, constraints, true,
                    new(monitor.Binding.Id, i), SizingPolicy.Resizable, horizontal, vertical));
            }
        }
        return (LayoutResolution.ValidateProjection(selection, targets.ToImmutable()), [.. targets.Select(t => t.Bounds)]);
    }

    public static DesktopRect AtAnchor(ResolvedTarget target, double width, double height) =>
        new(target.Horizontal == HorizontalAnchor.Right ? target.AnchorX - width : target.AnchorX,
            target.Vertical == VerticalAnchor.Bottom ? target.AnchorY - height : target.AnchorY,
            width, height, target.Bounds.Space);
}

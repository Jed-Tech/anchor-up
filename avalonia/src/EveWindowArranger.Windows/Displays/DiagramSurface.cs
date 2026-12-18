using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Windows.Displays;

// Native discovery already folds cloned outputs into one source. Never use a
// diagram ordinal as a binding key, or as evidence for adaptive priority.
public sealed record DiagramSurface(DisplayDescriptor Display, int Number, int Column, int Row)
{
    public static ImmutableArray<DiagramSurface> From(DisplaySnapshot snapshot)
    {
        var displays = snapshot.Displays.DistinctBy(d => d.Bounds).ToArray();
        var columns = Tracks(displays, b => (b.X, b.X + b.Width));
        var rows = Tracks(displays, b => (b.Y, b.Y + b.Height));
        return [.. displays.OrderBy(d => rows[d.Id]).ThenBy(d => columns[d.Id])
            .ThenBy(d => d.Bounds.Y).ThenBy(d => d.Bounds.X)
            .Select((d, i) => new DiagramSurface(d, i + 1, columns[d.Id], rows[d.Id]))];
    }

    // Compress physical distances into tracks while retaining every left/right
    // and above/below relationship, including negative desktop coordinates.
    private static Dictionary<DisplayId, int> Tracks(DisplayDescriptor[] displays,
        Func<DesktopRect, (double Start, double End)> axis)
    {
        var tracks = new Dictionary<DisplayId, int>();
        foreach (var current in displays.OrderBy(d => axis(d.Bounds).Start))
            tracks[current.Id] = displays.Where(d => axis(d.Bounds).End <= axis(current.Bounds).Start)
                .Select(d => tracks[d.Id] + 1).DefaultIfEmpty(0).Max();
        return tracks;
    }
}

using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Windows.Displays;

public readonly record struct WindowsPixelEdges(int Left, int Top, int Right, int Bottom)
{
    internal DesktopRect ToDesktopRect() => new(Left, Top, (double)Right - Left, (double)Bottom - Top,
        CoordinateSpace.WindowsPhysicalPixels);
}

// SourceKey joins observations of one active desktop surface within a read. The producer must
// supply the same key while that surface remains attached. Only DisplayId crosses into consumers.
public sealed record WindowsDisplayGeometry(string SourceKey, WindowsPixelEdges Bounds,
    WindowsPixelEdges WorkArea, PixelSize ActivePixels, double EffectiveDpi, bool IsPrimary,
    int? Number = null, SurfaceUnavailableReason? UnavailableReason = null);

public sealed record WindowsDisplayIdentity(string SourceKey, MonitorIdentityEvidence Evidence,
    string? FriendlyName = null);

public sealed record WindowsDisplayObservations(ImmutableArray<WindowsDisplayGeometry> Geometry,
    ImmutableArray<WindowsDisplayIdentity> Identities)
{
    internal Dictionary<string, DisplayDescriptor> Map(IReadOnlyDictionary<string, DisplayDescriptor> previous)
    {
        if (Geometry.IsDefault || Identities.IsDefault)
            throw new ArgumentException("Display observations must contain initialized arrays.");

        var identitiesByKey = Identities.ToDictionary(identity => identity.SourceKey, StringComparer.Ordinal);
        var displays = new Dictionary<string, DisplayDescriptor>(StringComparer.Ordinal);
        foreach (var geometry in Geometry)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(geometry.SourceKey);
            identitiesByKey.Remove(geometry.SourceKey, out var identity);
            var id = previous.TryGetValue(geometry.SourceKey, out var display)
                ? display.Id : new DisplayId(Guid.NewGuid().ToString("N"));
            displays.Add(geometry.SourceKey, new DisplayDescriptor(id, identity?.Evidence ?? new(),
                geometry.Bounds.ToDesktopRect(), geometry.WorkArea.ToDesktopRect(), geometry.ActivePixels,
                geometry.EffectiveDpi / 96d, geometry.IsPrimary, identity?.FriendlyName,
                geometry.Number, geometry.UnavailableReason));
        }

        if (identitiesByKey.Count != 0)
            throw new ArgumentException("Display identity evidence is missing its geometry for this read.");

        return displays;
    }
}

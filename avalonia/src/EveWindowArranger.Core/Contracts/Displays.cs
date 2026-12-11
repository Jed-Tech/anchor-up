using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace EveWindowArranger.Core.Contracts;

public enum CoordinateSpace { WindowsPhysicalPixels = 1, MacDesktopPoints }

public readonly record struct DesktopRect
{
    [JsonConstructor]
    public DesktopRect(double x, double y, double width, double height, CoordinateSpace space)
    {
        if (!Enum.IsDefined(space) || !double.IsFinite(x) || !double.IsFinite(y) ||
            !double.IsFinite(width) || !double.IsFinite(height) || width < 0 || height < 0 ||
            !double.IsFinite(x + width) || !double.IsFinite(y + height))
            throw new ArgumentException("Invalid desktop rectangle.");

        if (space == CoordinateSpace.WindowsPhysicalPixels &&
            (x != Math.Truncate(x) || y != Math.Truncate(y) ||
             width != Math.Truncate(width) || height != Math.Truncate(height)))
            throw new ArgumentException("Windows desktop coordinates must be integral.");

        (X, Y, Width, Height, Space) = (x, y, width, height, space);
    }

    public double X { get; }
    public double Y { get; }
    public double Width { get; }
    public double Height { get; }
    public CoordinateSpace Space { get; }

    public bool Contains(DesktopRect other) => Space == other.Space &&
        other.X >= X && other.Y >= Y && other.X + other.Width <= X + Width &&
        other.Y + other.Height <= Y + Height;
}

public readonly record struct PixelSize
{
    [JsonConstructor]
    public PixelSize(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        (Width, Height) = (width, height);
    }

    public int Width { get; }
    public int Height { get; }
}

public sealed record DisplayId
{
    [JsonConstructor]
    public DisplayId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }
}

public sealed record MonitorIdentityEvidence(
    string? DevicePath = null, string? Manufacturer = null, string? Product = null,
    string? Serial = null, string? Connector = null, string? LegacyDeviceName = null);

public sealed record DisplayDescriptor
{
    public DisplayDescriptor(DisplayId id, MonitorIdentityEvidence identity, DesktopRect bounds,
        DesktopRect workArea, PixelSize activePixels, double uiScale, bool isPrimary, string? friendlyName = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(identity);
        if (!Enum.IsDefined(bounds.Space) || !bounds.Contains(workArea) ||
            bounds.Width <= 0 || bounds.Height <= 0 || activePixels.Width <= 0 || activePixels.Height <= 0 ||
            !double.IsFinite(uiScale) || uiScale <= 0)
            throw new ArgumentException("Display bounds, work area, raster size, or scale is invalid.");

        (Id, Identity, Bounds, WorkArea, ActivePixels, UiScale, IsPrimary, FriendlyName) =
            (id, identity, bounds, workArea, activePixels, uiScale, isPrimary, friendlyName);
    }

    public DisplayId Id { get; }
    public MonitorIdentityEvidence Identity { get; }
    public DesktopRect Bounds { get; }
    public DesktopRect WorkArea { get; }
    public PixelSize ActivePixels { get; }
    public double UiScale { get; }
    public bool IsPrimary { get; }
    public string? FriendlyName { get; }
    public CoordinateSpace Space => Bounds.Space;
}

public sealed record DisplaySnapshot
{
    public DisplaySnapshot(long revision, ImmutableArray<DisplayDescriptor> displays)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(revision);
        if (displays.IsDefault || displays.Any(display => display is null) ||
            displays.Select(display => display.Id).Distinct().Count() != displays.Length ||
            displays.Select(display => display.Space).Distinct().Count() > 1)
            throw new ArgumentException("A display snapshot requires unique IDs in one coordinate space.", nameof(displays));

        (Revision, Displays) = (revision, displays);
    }

    public long Revision { get; }
    public ImmutableArray<DisplayDescriptor> Displays { get; }

    public DisplayDescriptor RequireDisplay(DisplayId id) =>
        Displays.FirstOrDefault(display => display.Id == id) ??
        throw new ArgumentException("Display is absent from the snapshot.", nameof(id));
}

public sealed record MonitorBinding(string Id, MonitorIdentityEvidence Evidence);
public enum MonitorMatchStatus { Resolved, Missing, Ambiguous }

public sealed record MonitorMatchResult
{
    public MonitorMatchResult(string bindingId, MonitorMatchStatus status, ImmutableArray<DisplayId> candidates)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bindingId);
        if (candidates.IsDefault || candidates.Any(id => id is null) ||
            candidates.Distinct().Count() != candidates.Length ||
            status switch
            {
                MonitorMatchStatus.Resolved => candidates.Length != 1,
                MonitorMatchStatus.Missing => candidates.Length != 0,
                MonitorMatchStatus.Ambiguous => candidates.Length < 2,
                _ => true
            })
            throw new ArgumentException("Monitor match status and candidates disagree.", nameof(candidates));

        (BindingId, Status, Candidates) = (bindingId, status, candidates);
    }

    public string BindingId { get; }
    public MonitorMatchStatus Status { get; }
    public ImmutableArray<DisplayId> Candidates { get; }
    public DisplayId? ResolvedDisplay => Status == MonitorMatchStatus.Resolved ? Candidates[0] : null;
}

public interface IDisplaySource
{
    Task<DisplaySnapshot> GetSnapshotAsync(CancellationToken cancellationToken);
    IDisposable Subscribe(Action<DisplaySnapshot> onChanged);
}

public interface IMonitorBindingResolver
{
    ImmutableArray<MonitorMatchResult> Resolve(ImmutableArray<MonitorBinding> bindings, DisplaySnapshot snapshot);
}

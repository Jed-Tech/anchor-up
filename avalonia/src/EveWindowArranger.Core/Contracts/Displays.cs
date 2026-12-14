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

public enum SurfaceUnavailableReason { UncertainMapping = 1, UnsupportedSurface }

public sealed record DisplayDescriptor
{
    public DisplayDescriptor(DisplayId id, MonitorIdentityEvidence identity, DesktopRect bounds,
        DesktopRect workArea, PixelSize activePixels, double uiScale, bool isPrimary, string? friendlyName = null,
        int? number = null, SurfaceUnavailableReason? unavailableReason = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(identity);
        if (!Enum.IsDefined(bounds.Space) || !bounds.Contains(workArea) ||
            bounds.Width <= 0 || bounds.Height <= 0 || activePixels.Width <= 0 || activePixels.Height <= 0 ||
            workArea.Width <= 0 || workArea.Height <= 0 || !double.IsFinite(uiScale) || uiScale <= 0)
            throw new ArgumentException("Display bounds, work area, raster size, or scale is invalid.");

        if (number is <= 0 || unavailableReason is { } reason && !Enum.IsDefined(reason))
            throw new ArgumentException("Invalid display number or unavailability reason.");
        Number = number;
        UnavailableReason = unavailableReason;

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
    public int? Number { get; }
    public SurfaceUnavailableReason? UnavailableReason { get; }
    public bool IsAvailable => UnavailableReason is null;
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

public sealed record EvidenceBinding(string Id, MonitorIdentityEvidence Evidence);
public sealed record MonitorBinding
{
    public MonitorBinding(string id, DesktopRect bounds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ValidateBounds(bounds);
        Id = id;
        Bounds = bounds;
    }

    internal static void ValidateBounds(DesktopRect bounds)
    {
        if (bounds.X + bounds.Width <= bounds.X || bounds.Y + bounds.Height <= bounds.Y)
            throw new ArgumentException("Saved desktop bounds must have positive extents.", nameof(bounds));
    }

    public string Id { get; }
    public DesktopRect Bounds { get; }

    public static void ValidateCollection(IEnumerable<MonitorBinding> bindings)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var rectangles = new HashSet<DesktopRect>();
        foreach (var binding in bindings)
            if (binding is null || !keys.Add(binding.Id) || !rectangles.Add(binding.Bounds))
                throw new ArgumentException("Monitor bindings require unique keys and desktop bounds.", nameof(bindings));
    }
}

public enum MonitorMatchStatus { Resolved, Missing, Ambiguous, Unavailable }

public sealed record MonitorMatchResult
{
    public MonitorMatchResult(string bindingId, MonitorMatchStatus status, ImmutableArray<DisplayId> candidates,
        SurfaceUnavailableReason? unavailableReason = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bindingId);
        if ((status == MonitorMatchStatus.Unavailable) != unavailableReason.HasValue ||
            unavailableReason is { } reason && !Enum.IsDefined(reason) ||
            candidates.IsDefault || candidates.Any(id => id is null) ||
            candidates.Distinct().Count() != candidates.Length ||
            status switch
            {
                MonitorMatchStatus.Resolved or MonitorMatchStatus.Unavailable => candidates.Length != 1,
                MonitorMatchStatus.Missing => candidates.Length != 0,
                MonitorMatchStatus.Ambiguous => candidates.Length < 2,
                _ => true
            })
            throw new ArgumentException("Monitor match status and candidates disagree.", nameof(candidates));

        (BindingId, Status, Candidates) = (bindingId, status, candidates);
        UnavailableReason = unavailableReason;
    }

    public string BindingId { get; }
    public MonitorMatchStatus Status { get; }
    public SurfaceUnavailableReason? UnavailableReason { get; }
    public ImmutableArray<DisplayId> Candidates { get; }
    public DisplayId? ResolvedDisplay => Status == MonitorMatchStatus.Resolved ? Candidates[0] : null;

    public void ValidateFor(MonitorBinding binding, DisplaySnapshot snapshot)
    {
        var exact = snapshot.Displays.Where(display => display.Bounds == binding.Bounds).ToArray();
        if (binding.Id != BindingId || exact.Length != Candidates.Length ||
            exact.Any(display => !Candidates.Contains(display.Id)) ||
            exact.Length == 1 && exact[0].UnavailableReason != UnavailableReason)
            throw new ArgumentException("Match does not describe the supplied binding and snapshot.");
    }
}

public interface IDisplaySource
{
    Task<DisplaySnapshot> GetSnapshotAsync(CancellationToken cancellationToken);
    IDisposable Subscribe(Action<DisplaySnapshot> onChanged);
}

public interface IMonitorBindingResolver
{
    ImmutableArray<MonitorMatchResult> Resolve(ImmutableArray<EvidenceBinding> bindings, DisplaySnapshot snapshot);
}

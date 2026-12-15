using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Windows.Displays;

namespace EveWindowArranger.Windows.Tests.Displays;

internal sealed record ExpectedDisplaySurface(
    int? Number,
    DesktopRect Bounds,
    DesktopRect WorkArea,
    PixelSize ActivePixels,
    double UiScale,
    bool IsPrimary,
    SurfaceUnavailableReason? UnavailableReason,
    string? FriendlyName,
    MonitorIdentityEvidence Identity);

internal static class DownstreamDisplayFixtures
{
    private const CoordinateSpace Pixels = CoordinateSpace.WindowsPhysicalPixels;

    internal static readonly MonitorBinding BindingA = new("A", new(-1080, 0, 1080, 1920, Pixels));
    internal static readonly MonitorBinding BindingB = new("B", new(0, 0, 1920, 1080, Pixels));
    internal static readonly MonitorBinding BindingC = new("C", new(1920, 0, 1920, 1080, Pixels));

    internal static readonly ImmutableArray<MonitorBinding> SavedBindings = [BindingA, BindingB, BindingC];

    internal static readonly ImmutableArray<MonitorSettings> SavedSettings =
    [
        new(BindingA, true, MonitorPreset.Full, 1040, 739),
        new(BindingB, true, MonitorPreset.Full, 1040, 739),
        new(BindingC, true, MonitorPreset.Full, 1040, 739)
    ];

    internal static readonly ExpectedDisplaySurface ExpectedA = new(2,
        new(-1080, 0, 1080, 1920, Pixels), new(-1080, 0, 1080, 1872, Pixels),
        new(1080, 1920), 1.5, false, null, "Left portrait",
        new(DevicePath: "panel-a", LegacyDeviceName: @"\\.\DISPLAY2"));

    internal static readonly ExpectedDisplaySurface ExpectedB = new(1,
        new(0, 0, 1920, 1080, Pixels), new(0, 0, 1920, 1080, Pixels),
        new(1920, 1080), 1.25, true, null, "Main",
        new(DevicePath: "panel-b", LegacyDeviceName: @"\\.\DISPLAY1"));

    internal static readonly ExpectedDisplaySurface ExpectedBWithTaskbar = new(1,
        new(0, 0, 1920, 1080, Pixels), new(0, 0, 1920, 1040, Pixels),
        new(1920, 1080), 1.25, true, null, "Main",
        new(DevicePath: "panel-b", LegacyDeviceName: @"\\.\DISPLAY1"));

    internal static readonly ExpectedDisplaySurface ExpectedC = new(3,
        new(1920, 0, 1920, 1080, Pixels), new(1920, 0, 1920, 1080, Pixels),
        new(1920, 1080), 1, false, null, "Right",
        new(DevicePath: "panel-c", LegacyDeviceName: @"\\.\DISPLAY3"));

    private static readonly WindowsDisplayGeometry GeometryA = new("replay-a",
        new(-1080, 0, 0, 1920), new(-1080, 0, 0, 1872), new(1080, 1920), 144, false, Number: 2);

    private static readonly WindowsDisplayGeometry GeometryB = new("replay-b",
        new(0, 0, 1920, 1080), new(0, 0, 1920, 1080), new(1920, 1080), 120, true, Number: 1);

    private static readonly WindowsDisplayGeometry GeometryBWithTaskbar = GeometryB with
    {
        WorkArea = new(0, 0, 1920, 1040)
    };

    private static readonly WindowsDisplayGeometry GeometryC = new("replay-c",
        new(1920, 0, 3840, 1080), new(1920, 0, 3840, 1080), new(1920, 1080), 96, false, Number: 3);

    private static readonly WindowsDisplayIdentity IdentityA = new("replay-a",
        new(DevicePath: "panel-a", LegacyDeviceName: @"\\.\DISPLAY2"), "Left portrait");

    private static readonly WindowsDisplayIdentity IdentityB = new("replay-b",
        new(DevicePath: "panel-b", LegacyDeviceName: @"\\.\DISPLAY1"), "Main");

    private static readonly WindowsDisplayIdentity IdentityC = new("replay-c",
        new(DevicePath: "panel-c", LegacyDeviceName: @"\\.\DISPLAY3"), "Right");

    internal static WindowsDisplayObservations InitialReplay() =>
        new([GeometryC, GeometryA, GeometryB], [IdentityC, IdentityA, IdentityB]);

    internal static WindowsDisplayObservations TaskbarOnlyReplay() =>
        new([GeometryBWithTaskbar, GeometryC, GeometryA], [IdentityB, IdentityC, IdentityA]);

    internal static WindowsDisplayObservations MissingBReplay() =>
        new([GeometryC, GeometryA], [IdentityC, IdentityA]);

    internal static WindowsDisplayObservations ReturnedBReplay() =>
        new([GeometryA, GeometryBWithTaskbar, GeometryC], [IdentityA, IdentityB, IdentityC]);

    internal static WindowsDisplayObservations AmbiguousReplay()
    {
        var clone = GeometryA with { SourceKey = "replay-a-clone", Number = 4 };
        return new([clone, GeometryC, GeometryA, GeometryB], [IdentityC, IdentityB]);
    }

    internal static WindowsDisplayObservations UnavailableReplay()
    {
        var unavailableC = GeometryC with { UnavailableReason = SurfaceUnavailableReason.UncertainMapping };
        return new([unavailableC, GeometryA, GeometryB], [IdentityA, IdentityB]);
    }
}

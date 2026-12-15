using System.ComponentModel;
using EveWindowArranger.Windows.Displays;
using Xunit;
using static EveWindowArranger.Windows.Displays.WindowsDisplayApi;
using static EveWindowArranger.Windows.Displays.WindowsNativeDisplayReader;

namespace EveWindowArranger.Windows.Tests.Displays;

public sealed class VirtualCloneDiagnosticTests
{
    [Fact]
    public void DesktopImageUsesLowTargetIndexAndRetainsSourceRegionAndClip()
    {
        var path = new PathInfo { Flags = VirtualMode, Target = new() { ModeIndex = 0x00020001, Id = 7 } };
        ModeInfo[] modes = [default, new()
        {
            InfoType = DesktopImageType, PathSourceWidth = 2560, PathSourceHeight = 1440,
            DesktopImageRegion = new() { Left = 320, Top = 180, Right = 2240, Bottom = 1260 },
            DesktopImageClip = new() { Right = 1920, Bottom = 1080 }
        }];
        Assert.Equal(new DesktopImage(2560, 1440, new(320, 180, 2240, 1260), new(0, 0, 1920, 1080), true, false),
            ReadDesktopImage(path, modes));
        modes[1].Id = 12;
        Assert.Null(ReadDesktopImage(path, modes));
        modes[1].Id = 7;
        Assert.True(ReadDesktopImage(path, modes)?.MatchesTarget);
        modes[1].Adapter = new(42, 0);
        Assert.Null(ReadDesktopImage(path, modes));
        modes[1].Adapter = default;
        Assert.Null(ReadDesktopImage(path, modes.AsSpan(0, 1)));
        path.Flags = 0;
        Assert.Null(ReadDesktopImage(path, modes));
        path.Flags = VirtualMode;
        path.Target.ModeIndex = uint.MaxValue;
        Assert.Null(ReadDesktopImage(path, modes));
        path.Target.ModeIndex = 1;
        modes[1].InfoType = SourceModeType;
        Assert.Null(ReadDesktopImage(path, modes));
    }

    [Fact]
    public void ImageEvidenceCannotChangeRouteStability()
    {
        var route = new ActivePath("view", "source", "target", null, true, null, null, true);
        var traced = route with { Image = new(1920, 1080, default, default, false, true) };
        Assert.True(SameRoutes([traced], [route]));
        Assert.True(SameRoutes([traced], [route with { Image = new(1280, 720, default, default, true, false) }]));
        Assert.False(SameRoutes([traced], [route with { TargetAvailable = false }]));
        Assert.False(SameRoutes([traced], []));
    }

    [Fact]
    public void VirtualComparisonReportsOnlyCountsMembershipAndNativeErrors()
    {
        var first = new ActivePath("view", "source", "first", null, true, null, null);
        var second = first with { TargetKey = "second" };
        Assert.Equal(new DatabaseComparison(2, 2, true, null),
            CompareVirtualDatabase([first, second], () => new(2, ["second", "first"])));
        Assert.Equal(new DatabaseComparison(2, 1, false, null),
            CompareVirtualDatabase([first, second], () => new(2, ["first"])));
        Assert.Equal(new DatabaseComparison(2, 2, false, null),
            CompareVirtualDatabase([first, second], () => new(2, ["first", "other"])));
        Assert.Equal(new DatabaseComparison(null, null, null, 87),
            CompareVirtualDatabase([first, second], () => throw new Win32Exception(87, "private")));
    }
}

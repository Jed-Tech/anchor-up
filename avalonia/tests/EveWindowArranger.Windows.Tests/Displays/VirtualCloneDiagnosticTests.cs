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
    public void StandardComparisonReportsOnlyCountsMembershipAndNativeErrors()
    {
        var first = new ActivePath("view", "source", "first", null, true, null, null);
        var second = first with { TargetKey = "second" };
        Assert.Equal(new DatabaseComparison(2, 2, true, null),
            CompareStandardDatabase([first, second], () => new(2, ["second", "first"])));
        Assert.Equal(new DatabaseComparison(2, 1, false, null),
            CompareStandardDatabase([first, second], () => new(2, ["first"])));
        Assert.Equal(new DatabaseComparison(2, 2, false, null),
            CompareStandardDatabase([first, second], () => new(2, ["first", "other"])));
        Assert.Equal(new DatabaseComparison(null, null, null, 87),
            CompareStandardDatabase([first, second], () => throw new Win32Exception(87, "private")));
    }

    private readonly List<uint> bufferSizesFlags = [];
    private readonly List<uint> databaseQueryFlags = [];

    [Fact]
    public void VirtualAwareDatabaseQueryUsesVirtualFlagsForSizingAndQueryAndMatchesTheActiveTargets()
    {
        var primary = new DesktopMonitor(@"\\.\DISPLAY1", new(0, 0, 1920, 1080),
            new(0, 0, 1920, 1040), 100, true);
        var visible = new ActivePath(primary.Name, "adapter:source-a", "0000000000000001:00000001",
            primary.Bounds, true, null, null, SupportsVirtualMode: true);
        var shadow = new ActivePath(@"\\.\DISPLAY2", "adapter:source-b", "0000000000000001:00000002",
            primary.Bounds, true, null, null, SupportsVirtualMode: true);

        var standard = ReadCurrentTopology(virtualAware: false, FakeBufferSizes, FakeDatabaseQuery);
        var virtualAware = ReadVirtualAwareDatabaseTopology(FakeBufferSizes, FakeDatabaseQuery);

        Assert.Equal(new uint[] { 4u, 4u | VirtualModeAware }, bufferSizesFlags.ToArray());
        Assert.Equal(new uint[] { 4u, 4u | VirtualModeAware }, databaseQueryFlags.ToArray());
        Assert.Equal(2u, standard.Id);
        Assert.Equal(["0000000000000001:00000001", "0000000000000001:00000003"],
            standard.TargetKeys.OrderBy(target => target, StringComparer.Ordinal).ToArray());
        Assert.Equal(2u, virtualAware.Id);
        Assert.Equal([visible.TargetKey, shadow.TargetKey],
            virtualAware.TargetKeys.OrderBy(target => target, StringComparer.Ordinal).ToArray());

        var rejection = Assert.Throws<Win32Exception>(() => JoinWithProof([primary], [visible, shadow], standard));
        var failure = Assert.IsType<ReadFailure>(rejection.Data[typeof(ReadFailure)]);
        Assert.Equal("UnmatchedView", failure.Operation);
        Assert.Equal(["TargetSetMismatch"], Assert.IsType<CloneRejection>(failure.Rejection).Reasons);

        var joined = JoinWithProof([primary], [visible, shadow], virtualAware);
        Assert.True(joined.CrossViewClone);
        var geometry = Assert.Single(joined.Observations.Geometry);
        Assert.Null(geometry.UnavailableReason);
        Assert.Equal(1, geometry.Number);
        var proof = Assert.Single(joined.Proof);
        Assert.Equal(2, proof.RouteCount);
        Assert.Equal(2, proof.DistinctSourceCount);
    }

    private int FakeBufferSizes(uint flags, out uint pathCount, out uint modeCount)
    {
        bufferSizesFlags.Add(flags);
        pathCount = 2;
        modeCount = 0;
        return 0;
    }

    private int FakeDatabaseQuery(uint flags, ref uint pathCount, PathInfo[] paths,
        ref uint modeCount, ModeInfo[] modes, out uint currentTopology)
    {
        databaseQueryFlags.Add(flags);
        currentTopology = 2;
        pathCount = 2;
        modeCount = 0;
        paths[0].Target = new() { Adapter = new(1, 0), Id = 1 };
        paths[1].Target = new()
        {
            Adapter = new(1, 0),
            Id = (flags & VirtualModeAware) != 0 ? 2u : 3u
        };
        return 0;
    }
}

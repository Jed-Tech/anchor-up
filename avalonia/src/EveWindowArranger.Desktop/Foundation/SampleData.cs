using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Desktop.Foundation;

internal static class SampleData
{
    internal const string SingleDisplay = "Single display";
    internal const string TwoDisplays = "Two displays";
    internal const string UnavailableDisplay = "Missing display";
    internal static readonly ImmutableArray<LayoutRequest> Requests = CreateRequests();

    private static ImmutableArray<LayoutRequest> CreateRequests()
    {
        const CoordinateSpace space = CoordinateSpace.WindowsPhysicalPixels;
        var left = new DisplayId("sample-left");
        var right = new DisplayId("sample-right");
        var displays = new DisplaySnapshot(1,
        [
            new(left, new(), new(0, 0, 1920, 1080, space), new(0, 0, 1920, 1040, space), new(1920, 1080), 1, true, "Sample monitor 1"),
            new(right, new(), new(1920, 0, 1920, 1080, space), new(1920, 0, 1920, 1040, space), new(1920, 1080), 1, false, "Sample monitor 2")
        ]);

        LayoutDefinition Layout(string id, params LayoutPosition[] positions) =>
            new(id, ImmutableDictionary<string, double>.Empty, [.. positions], OverflowPolicy.ReportCapacity, OverlapPolicy.Disallow);

        var first = new LayoutPosition("first", "left", new(0, 0, 1, 1));
        var second = new LayoutPosition("second", "right", new(0, 0, 1, 1));
        var leftMatch = new MonitorMatchResult("left", MonitorMatchStatus.Resolved, [left]);
        var rightMatch = new MonitorMatchResult("right", MonitorMatchStatus.Resolved, [right]);
        return
        [
            new(Layout(SingleDisplay, first), displays, [leftMatch], []),
            new(Layout(TwoDisplays, first, second), displays, [leftMatch, rightMatch], []),
            new(Layout(UnavailableDisplay, second), new(2, [displays.Displays[0]]),
                [new("right", MonitorMatchStatus.Missing, [])], [])
        ];
    }
}

using System.Runtime.InteropServices;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Windows.Displays;
using Xunit;

namespace EveWindowArranger.Windows.Tests.Displays;

public sealed class DisplayLabelsTests
{
    private static DisplayDescriptor Surface(string id, int x, int y, int number)
    {
        var bounds = new DesktopRect(x, y, 640, 480, CoordinateSpace.WindowsPhysicalPixels);
        return new(new(id), new(), bounds, bounds, new(640, 480), 1, false, number: number);
    }

    [Fact]
    public void ReadingOrderIgnoresNativeOrdinalsAndCollapsesMirrors()
    {
        var diagram = DiagramSurface.From(new(1, [
            Surface("bottom", -640, 480, 1), Surface("right", 0, 0, 8),
            Surface("left", -640, 0, 5), Surface("clone", -640, 0, 6)]));
        Assert.Equal(["left", "right", "bottom"], diagram.Select(s => s.Display.Id.Value));
        Assert.Equal([1, 2, 3], diagram.Select(s => s.Number));
        Assert.Equal([(0, 0), (1, 0), (0, 1)], diagram.Select(s => (s.Column, s.Row)));
    }

    [Fact]
    public void NativeLabelsAreNonActivatingClickThroughAndDestroyedTogether()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Win32 overlay styles.");
        // Synthetic off-screen bounds only. Inspect exclusively the handles we own.
        var result = DisplayLabels.Show(new(1, [
            Surface("a", -30000, -30000, 2), Surface("b", -29360, -30000, 1)]));
        using var lease = result.Value;
        Assert.True(result.Status == OperationStatus.Succeeded, result.Reason);
        var handles = Assert.IsType<DisplayLabels>(lease).Handles.ToArray();
        Assert.Equal(2, handles.Length);
        const int required = 0x08000000 | 0x80000 | 0x20 | 0x80 | 0x8; // noactivate, layered, transparent, tool, topmost
        foreach (var handle in handles)
        {
            Assert.True(IsWindowVisible(handle));
            Assert.Equal(required, GetWindowLongW(handle, -20) & required);
        }
        lease!.Dispose();
        Assert.All(handles, handle => Assert.False(IsWindow(handle)));
    }

    [DllImport("user32.dll")] private static extern int GetWindowLongW(nint window, int index);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] private static extern bool IsWindow(nint window);
}

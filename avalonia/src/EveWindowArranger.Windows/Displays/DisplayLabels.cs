using System.ComponentModel;
using System.Runtime.InteropServices;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Windows.Displays;

/// <summary>Owned and destroyed on the UI thread. No activation, task switcher entry or input.</summary>
public sealed class DisplayLabels : IDisposable
{
    private const uint Popup = 0x80000000, Center = 1, CenterImage = 0x200;
    private const uint NoActivate = 0x08000000, ToolWindow = 0x80, Layered = 0x80000, Transparent = 0x20;
    private const uint ShowNoActivate = 0x40 | 0x10;
    private readonly List<(nint Handle, nint Font)> _labels = [];
    internal IEnumerable<nint> Handles => _labels.Select(label => label.Handle);
    private DisplayLabels() { }

    public static OperationResult<IDisposable> Show(DisplaySnapshot snapshot)
    {
        if (!OperatingSystem.IsWindows() || snapshot.Displays.IsEmpty)
            return new(OperationStatus.Unavailable, EvidenceKind.Native, null, "No monitors to identify.");
        var labels = new DisplayLabels();
        try
        {
            foreach (var surface in DiagramSurface.From(snapshot))
                labels.Add(surface);
            return new(OperationStatus.Succeeded, EvidenceKind.Native, labels);
        }
        catch (Exception error) when (error is Win32Exception or OverflowException)
        {
            labels.Dispose();
            return new(OperationStatus.Failed, EvidenceKind.Native, null, $"Could not identify monitors. {error.Message}");
        }
    }

    private void Add(DiagramSurface surface)
    {
        var display = surface.Display;
        var bounds = display.Bounds;
        var size = checked((int)Math.Min(180 * display.UiScale, Math.Min(bounds.Width, bounds.Height)));
        var x = checked((int)(bounds.X + (bounds.Width - size) / 2));
        var y = checked((int)(bounds.Y + (bounds.Height - size) / 2));
        // WS_EX_TRANSPARENT on a layered window passes mouse input through
        // even to other processes. Create hidden until both flags are effective.
        var handle = CreateWindowExW(NoActivate | ToolWindow | Layered | Transparent, "STATIC",
            surface.Number.ToString(), Popup | Center | CenterImage, x, y, size, size, 0, 0, 0, 0);
        if (handle == 0) throw new Win32Exception();
        var font = CreateFontW(-size * 2 / 3, 0, 0, 0, 700, 0, 0, 0, 1, 0, 0, 4, 0, "Segoe UI");
        _labels.Add((handle, font));
        if (font == 0) throw new Win32Exception();
        SendMessageW(handle, 0x30, font, 0); // WM_SETFONT
        if (!SetLayeredWindowAttributes(handle, 0, 255, 2) ||
            !SetWindowPos(handle, -1, x, y, size, size, ShowNoActivate))
            throw new Win32Exception();
    }

    public void Dispose()
    {
        foreach (var (handle, font) in _labels)
        {
            DestroyWindow(handle);
            if (font != 0) DeleteObject(font);
        }
        _labels.Clear();
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern nint CreateWindowExW(uint ex, string type, string title, uint style, int x, int y,
        int width, int height, nint owner, nint menu, nint instance, nint data);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern nint CreateFontW(int height, int width, int angle, int orientation, int weight, uint italic,
        uint underline, uint strike, uint charset, uint output, uint clip, uint quality, uint pitch, string face);
    [DllImport("user32.dll")] private static extern nint SendMessageW(nint window, uint message, nint w, nint l);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetLayeredWindowAttributes(nint window, uint key, byte alpha, uint flags);
    [DllImport("user32.dll")] private static extern bool DestroyWindow(nint window);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint item);
}

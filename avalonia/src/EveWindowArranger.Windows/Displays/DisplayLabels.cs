using System.ComponentModel;
using System.Runtime.InteropServices;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Windows.Displays;

/// <summary>Owned and destroyed on the UI thread. No activation, task switcher entry or input.</summary>
public sealed class DisplayLabels : IDisposable
{
    private const uint Popup = 0x80000000, StaticBitmap = 0x0E;
    private const uint NoActivate = 0x08000000, ToolWindow = 0x80, Layered = 0x80000, Transparent = 0x20;
    private const uint ShowNoActivate = 0x40 | 0x10;
    private readonly List<(nint Handle, nint Bitmap)> _labels = [];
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
            surface.Number.ToString(), Popup | StaticBitmap, x, y, size, size, 0, 0, 0, 0);
        if (handle == 0) throw new Win32Exception();
        _labels.Add((handle, 0));
        var bitmap = DrawLabel(handle, surface.Number.ToString(), size);
        _labels[^1] = (handle, bitmap);
        SendMessageW(handle, 0x172, 0, bitmap); // STM_SETIMAGE, IMAGE_BITMAP
        if (!SetLayeredWindowAttributes(handle, 0, 255, 2) ||
            !SetWindowPos(handle, -1, x, y, size, size, ShowNoActivate))
            throw new Win32Exception();
    }

    // Render once into an owned bitmap. A top-level STATIC text control
    // otherwise uses the system dialog colors and has no parent to style it.
    private static nint DrawLabel(nint handle, string number, int size)
    {
        var screen = GetDC(handle);
        if (screen == 0) throw new Win32Exception();
        nint dc = 0, bitmap = 0, font = 0;
        try
        {
            dc = CreateCompatibleDC(screen);
            bitmap = CreateCompatibleBitmap(screen, size, size);
            font = CreateFontW(-size * 2 / 3, 0, 0, 0, 700, 0, 0, 0, 1, 0, 0, 4, 0, "Segoe UI");
            if (dc == 0 || bitmap == 0 || font == 0 || SelectObject(dc, bitmap) == 0 || SelectObject(dc, font) == 0)
                throw new Win32Exception();
            var bounds = new Rect { Right = size, Bottom = size };
            // Win32 COLORREF uses BGR, for #211d19 and #d4a15e respectively.
            SetDCBrushColor(dc, 0x191D21);
            SetTextColor(dc, 0x5EA1D4);
            SetBkMode(dc, 1); // TRANSPARENT
            if (FillRect(dc, ref bounds, GetStockObject(18)) == 0 ||
                DrawTextW(dc, number, -1, ref bounds, 0x25) == 0) // single line, centered on both axes
                throw new Win32Exception();
            var result = bitmap;
            bitmap = 0;
            return result;
        }
        finally
        {
            if (dc != 0) DeleteDC(dc);
            if (font != 0) DeleteObject(font);
            if (bitmap != 0) DeleteObject(bitmap);
            ReleaseDC(handle, screen);
        }
    }

    public void Dispose()
    {
        foreach (var (handle, bitmap) in _labels)
        {
            DestroyWindow(handle);
            if (bitmap != 0) DeleteObject(bitmap);
        }
        _labels.Clear();
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern nint CreateWindowExW(uint ex, string type, string title, uint style, int x, int y,
        int width, int height, nint owner, nint menu, nint instance, nint data);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern nint CreateFontW(int height, int width, int angle, int orientation, int weight, uint italic,
        uint underline, uint strike, uint charset, uint output, uint clip, uint quality, uint pitch, string face);
    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] private static extern nint GetDC(nint window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint window, nint dc);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint dc);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleBitmap(nint dc, int width, int height);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint dc, nint item);
    [DllImport("gdi32.dll")] private static extern uint SetTextColor(nint dc, uint color);
    [DllImport("gdi32.dll")] private static extern uint SetDCBrushColor(nint dc, uint color);
    [DllImport("gdi32.dll")] private static extern int SetBkMode(nint dc, int mode);
    [DllImport("gdi32.dll")] private static extern nint GetStockObject(int index);
    [DllImport("user32.dll")] private static extern int FillRect(nint dc, ref Rect rect, nint brush);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int DrawTextW(nint dc, string text, int length, ref Rect rect, uint format);
    [DllImport("user32.dll")] private static extern nint SendMessageW(nint window, uint message, nint w, nint l);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetLayeredWindowAttributes(nint window, uint key, byte alpha, uint flags);
    [DllImport("user32.dll")] private static extern bool DestroyWindow(nint window);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint item);
}

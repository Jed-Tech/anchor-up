using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using EveWindowArranger.Desktop.ViewModels;

namespace EveWindowArranger.Desktop.Views;

public interface IClientCounter { int Read(); }

internal sealed class WindowsClientCounter : IClientCounter
{
    public int Read()
    {
        var count = 0;
        if (!EnumWindows((window, _) =>
        {
            if (!IsWindowVisible(window) || GetWindow(window, 4) != IntPtr.Zero || (GetWindowLongPtr(window, -20).ToInt64() & 0x80) != 0)
                return true;
            var name = new StringBuilder(256);
            if (GetClassName(window, name, name.Capacity) == 0 || name.ToString() != "trinityWindow") return true;
            GetWindowThreadProcessId(window, out var pid);
            try { using var process = Process.GetProcessById((int)pid); if (string.Equals(process.ProcessName, "exefile", StringComparison.OrdinalIgnoreCase)) count++; }
            catch (ArgumentException) { }
            return true;
        }, IntPtr.Zero)) throw new Win32Exception(Marshal.GetLastWin32Error());
        return count;
    }
    private delegate bool EnumProc(IntPtr window, IntPtr arg);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool EnumWindows(EnumProc callback, IntPtr arg);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr window, uint command);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int max);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
}

public sealed partial class PrivateWindow : Window
{
    private readonly WorkflowViewModel _model = null!;
    private readonly IClientCounter _counter = null!;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Dictionary<string, object?> _palette = new();
    private int _page;
    public PrivateWindow() => InitializeComponent();
    public PrivateWindow(WorkflowViewModel model, IClientCounter counter) : this()
    {
        _model = model;
        _counter = counter;
        DataContext = model;
        foreach (var key in new[] { "Surface", "Sidebar", "Nav", "NavActive", "Primary", "PrimaryHover", "Secondary", "ShellText", "ShellSecondaryText", "ShellDisabledText", "ShellAccent", "ShellBorder", "ShellBrightBorder", "ShellDivider", "ShellFocus" })
            _palette[key] = Resources[key];
        UpdateContrast();
        _timer.Tick += (_, _) => RefreshCount();
        Opened += (_, _) => { RequestDarkCaption(); RefreshCount(); };
        Activated += (_, _) => { UpdateContrast(); if (_page == 0) { RefreshCount(); _timer.Start(); } };
        Deactivated += (_, _) => _timer.Stop();
        Closed += (_, _) => { _timer.Stop(); model.Dispose(); };
        model.CancelCommand.CanExecuteChanged += (_, _) => Cancel.IsVisible = model.CancelCommand.CanExecute(null);
        Cancel.IsVisible = model.CancelCommand.CanExecute(null);
        AddHandler(KeyDownEvent, OnWindowKeyDown, RoutingStrategies.Bubble);
    }
    private void RequestDarkCaption()
    {
        if (!OperatingSystem.IsWindows() || TryGetPlatformHandle() is not { Handle: var handle } || handle == IntPtr.Zero) return;
        var enabled = 1;
        if (DwmSetWindowAttribute(handle, 20, ref enabled, sizeof(int)) < 0)
            DwmSetWindowAttribute(handle, 19, ref enabled, sizeof(int));
    }
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    private void UpdateContrast()
    {
        if (!OperatingSystem.IsWindows()) return;
        var contrast = new HighContrast { Size = Marshal.SizeOf<HighContrast>() };
        var active = SystemParametersInfo(0x42, contrast.Size, ref contrast, 0) && (contrast.Flags & 1) != 0;
        Classes.Set("high-contrast", active);
        foreach (var (key, value) in _palette) Resources[key] = value;
        if (!active) return;
        var background = SystemBrush(5); // COLOR_WINDOW
        var text = SystemBrush(8); // COLOR_WINDOWTEXT
        var highlight = SystemBrush(13); // COLOR_HIGHLIGHT
        var gray = SystemBrush(17); // COLOR_GRAYTEXT
        foreach (var key in new[] { "Surface", "Sidebar", "Nav", "Primary", "PrimaryHover", "Secondary" }) Resources[key] = background;
        Resources["NavActive"] = background;
        foreach (var key in new[] { "ShellText", "ShellSecondaryText", "ShellBorder", "ShellBrightBorder", "ShellDivider", "ShellFocus" }) Resources[key] = text;
        Resources["ShellDisabledText"] = gray;
        Resources["ShellAccent"] = highlight;
    }
    private static SolidColorBrush SystemBrush(int index)
    {
        var color = GetSysColor(index);
        return new SolidColorBrush(Color.FromRgb((byte)color, (byte)(color >> 8), (byte)(color >> 16)));
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct HighContrast { public int Size; public int Flags; public IntPtr DefaultScheme; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool SystemParametersInfo(int action, int parameter, ref HighContrast value, int flags);
    [DllImport("user32.dll")] private static extern uint GetSysColor(int index);
    private void RefreshCount()
    {
        try { var count = _counter.Read(); CountText.Text = $"{count} EVE {(count == 1 ? "client" : "clients")} open."; }
        catch { CountText.Text = "Client count unavailable."; }
    }
    private void SelectClients(object? sender, RoutedEventArgs e) => SelectPage(0);
    private void SelectWindows(object? sender, RoutedEventArgs e) => SelectPage(1);
    private void SelectSettings(object? sender, RoutedEventArgs e) => SelectPage(2);
    private void SelectPage(int page)
    {
        _page = page;
        ClientsPane.IsVisible = page == 0; WindowsPane.IsVisible = page == 1; SettingsPane.IsVisible = page == 2;
        ClientsTab.IsChecked = page == 0; WindowsTab.IsChecked = page == 1; SettingsTab.IsChecked = page == 2;
        ClientsTab.Classes.Set("selected", page == 0); WindowsTab.Classes.Set("selected", page == 1); SettingsTab.Classes.Set("selected", page == 2);
        if (page == 0) { RefreshCount(); if (IsActive) _timer.Start(); } else _timer.Stop();
    }
    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.Key != Key.Enter || e.KeyModifiers != KeyModifiers.None || _page != 0) return;
        var focused = FocusManager?.GetFocusedElement();
        if (focused is not null && focused != this && focused is not TextBlock && focused != ClientsPane) return;
        if (_model.ArrangeAllCommand.CanExecute(null)) { _model.ArrangeAllCommand.Execute(null); e.Handled = true; }
    }
}

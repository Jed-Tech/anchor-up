using System.ComponentModel;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using EveWindowArranger.Desktop.ViewModels;
using EveWindowArranger.Desktop.Platform;

namespace EveWindowArranger.Desktop.Views;

public interface IClientCounter { int Read(); }

internal sealed class WindowsClientCounter : IClientCounter
{
    public int Read() => EveWindowArranger.Windows.WindowControl.WindowsWindowBackend.CountEligible();
}

public sealed partial class PrivateWindow : Window
{
    private readonly WorkflowViewModel _model = null!;
    private readonly IClientCounter _counter = null!;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Dictionary<string, object?> _palette = new();
    private int _page;
    private bool _countUnavailable;
    internal event Action<Failure>? Failed;
    public PrivateWindow()
    {
        InitializeComponent();
        VersionLabel.Text = $"Version {typeof(PrivateWindow).Assembly.GetName().Version!.ToString(3)}";
    }
    public PrivateWindow(WorkflowViewModel model, IClientCounter counter) : this()
    {
        _model = model;
        _counter = counter;
        DataContext = model;
        foreach (var key in Resources.Keys.OfType<string>())
            _palette[key] = Resources[key];
        UpdateContrast();
        InitializeSettings();
        InitializeOverview();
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
        // COLOR_WINDOW, COLOR_WINDOWTEXT, COLOR_HIGHLIGHT, COLOR_GRAYTEXT
        ApplyContrast(active, SystemBrush(5), SystemBrush(8), SystemBrush(13), SystemBrush(17));
    }

    internal void ApplyContrast(bool active, ISolidColorBrush background, IBrush text, IBrush highlight, IBrush gray)
    {
        var changed = Classes.Contains("high-contrast") != active;
        Classes.Set("high-contrast", active);
        var color = background.Color;
        RequestedThemeVariant = active && 299 * color.R + 587 * color.G + 114 * color.B >= 128000
            ? Avalonia.Styling.ThemeVariant.Light : Avalonia.Styling.ThemeVariant.Dark;
        foreach (var (key, value) in _palette)
        {
            // Let Fluent supply the system popup and selection colors in contrast themes.
            if (active && key.StartsWith("ComboBox", StringComparison.Ordinal)) Resources.Remove(key);
            else Resources[key] = value;
        }
        if (changed)
        {
            RenderOverview();
            _editor?.Preview.InvalidateVisual();
        }
        if (!active) return;
        foreach (var key in new[] { "ChipBackground", "InputBackground", "BannerBackground", "Surface", "Sidebar", "Nav", "Primary", "PrimaryHover", "Secondary" }) Resources[key] = background;
        Resources["NavActive"] = background;
        foreach (var key in new[] { "EditorError", "ShellText", "ShellSecondaryText", "ShellBorder", "ShellBrightBorder", "ShellDivider", "ShellFocus" }) Resources[key] = text;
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
        try
        {
            var count = _counter.Read();
            CountText.Text = $"{count} EVE {(count == 1 ? "client" : "clients")} open.";
            _countUnavailable = false;
        }
        catch
        {
            if (!_countUnavailable) Failed?.Invoke(Failure.ClientCount);
            _countUnavailable = true;
            CountText.Text = "Client count unavailable.";
        }
    }
    private void SelectClients(object? sender, RoutedEventArgs e) => SelectPage(0);
    private void SelectWindows(object? sender, RoutedEventArgs e) => SelectPage(1);
    private void SelectSettings(object? sender, RoutedEventArgs e) => SelectPage(2);
    private void SelectAbout(object? sender, RoutedEventArgs e) => SelectPage(3);
    private void SelectPage(int page)
    {
        StopRecording();
        _page = page;
        AboutTab.IsChecked = AboutPane.IsVisible = page == 3;
        AboutTab.Classes.Set("selected", page == 3);
        if (page == 1) RenderOverview();
        ClientsPane.IsVisible = page == 0; WindowsPane.IsVisible = page == 1; SettingsPane.IsVisible = page == 2;
        ClientsTab.IsChecked = page == 0; WindowsTab.IsChecked = page == 1; SettingsTab.IsChecked = page == 2;
        ClientsTab.Classes.Set("selected", page == 0); WindowsTab.Classes.Set("selected", page == 1); SettingsTab.Classes.Set("selected", page == 2);
        SizeForPage();
        if (page == 0) { RefreshCount(); if (IsActive) _timer.Start(); } else _timer.Stop();
    }
    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (Modal.IsVisible || e.Handled || e.Key != Key.Enter || e.KeyModifiers != KeyModifiers.None || _page != 0) return;
        var focused = FocusManager?.GetFocusedElement();
        if (focused is not null && focused != this && focused is not TextBlock && focused != ClientsPane) return;
        if (_model.ArrangeAllCommand.CanExecute(null)) { _model.ArrangeAllCommand.Execute(null); e.Handled = true; }
    }
}

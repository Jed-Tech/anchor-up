using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Desktop.ViewModels;

namespace EveWindowArranger.Desktop.Views;

public sealed partial class PrivateWindow
{
    private bool _sizing, _closed;
    private Size _preferredSize;
    private Size _lastApplied = new(584, 166);
    private Size _diagramSize;
    private readonly DispatcherTimer _reviewClock = new() { Interval = TimeSpan.FromMinutes(1) };

    private MonitorEditor? _editor;

    private void OpenEditor(MonitorTile tile)
    {
        _editor = new MonitorEditor(_model);
        _editor.LayoutChanged += SizeForPage;
        NavigationShell.IsVisible = false;
        EditorHost.Children.Add(_editor);
        EditorHost.IsVisible = true;
        SizeForPage();
        _editor.Preset.Focus();
    }

    private void CloseEditor()
    {
        if (_editor is null) return;
        _editor.LayoutChanged -= SizeForPage;
        _editor = null;
        EditorHost.Children.Clear();
        EditorHost.IsVisible = false;
        NavigationShell.IsVisible = true;
        RenderOverview();
        WindowsTab.Focus();
    }

    private void InitializeOverview()
    {
        _model.OverviewChanged += RenderOverview;
        _model.EditMonitorRequested += OpenEditor;
        _model.EditorClosed += CloseEditor;
        Retry.Click += async (_, _) => await _model.ReloadOverviewAsync();
        UnavailableToggle.IsCheckedChanged += (_, _) => ShowUnavailable();
        _reviewClock.Tick += async (_, _) =>
        {
            if (_page == 1 && UnavailableToggle.IsChecked == true && _model.CanEditOverview &&
                _model.Overview!.Missing.Length != 0 && _model.Overview.ReviewDate != Today) await _model.ReconcileAsync();
        };
        Opened += async (_, _) =>
        {
            Screens.Changed -= OnScreensChanged;
            Screens.Changed += OnScreensChanged;
            _reviewClock.Start();
            SizeForPage();
            await _model.StartOverviewAsync();
        };
        Closed += (_, _) =>
        {
            _closed = true;
            _reviewClock.Stop();
            Screens.Changed -= OnScreensChanged;
            _model.OverviewChanged -= RenderOverview;
            _model.EditMonitorRequested -= OpenEditor;
            _model.EditorClosed -= CloseEditor;
        };
        Resized += (_, e) =>
        {
            if (_sizing || e.Reason != WindowResizeReason.User || WindowState != Avalonia.Controls.WindowState.Normal) return;
            RememberUserSize(e.ClientSize);
            SizeForPage();
        };
        PropertyChanged += (_, e) =>
        {
            if (e.Property == WindowStateProperty && WindowState == Avalonia.Controls.WindowState.Normal)
                Dispatcher.UIThread.Post(SizeForPage);
        };
        ScalingChanged += (_, _) => Dispatcher.UIThread.Post(SizeForPage);
        PositionChanged += (_, _) => { if (!_sizing && IsVisible) Dispatcher.UIThread.Post(SizeForPage); };
    }

    private void OnScreensChanged(object? sender, EventArgs args) => SizeForPage();

    private void RenderOverview()
    {
        if (_closed || _page != 1 || _editor is not null) return;
        var focused = FocusManager?.GetFocusedElement() as Control;
        var restoreFocus = focused is ComboBox ? AutomationProperties.GetAutomationId(focused) : null;
        var overview = _model.Overview;
        var tiles = overview?.Tiles ?? [];
        Diagram.Children.Clear();
        Diagram.ColumnDefinitions.Clear();
        Diagram.RowDefinitions.Clear();
        // Only facing overhangs consume additional space. The 14px gutters
        // and 16px outer padding already cover the chip's 9px left extension.
        var columns = new double[tiles.Length];
        var rows = new double[tiles.Length];
        foreach (var tile in tiles)
        {
            var card = new MonitorCard(tile, _model, Classes.Contains("high-contrast"));
            var column = tile.Surface.Column;
            var row = tile.Surface.Row;
            columns[column] = Math.Max(columns[column], card.Width + card.RightReserve);
            rows[row] = Math.Max(rows[row], card.Height);
            Grid.SetColumn(card, column);
            Grid.SetRow(card, row);
            card.HorizontalAlignment = HorizontalAlignment.Center;
            card.VerticalAlignment = VerticalAlignment.Center;
            Diagram.Children.Add(card);
        }
        foreach (var width in columns.Where(w => w > 0)) Diagram.ColumnDefinitions.Add(new(width, GridUnitType.Pixel));
        foreach (var height in rows.Where(h => h > 0)) Diagram.RowDefinitions.Add(new(height, GridUnitType.Pixel));
        _diagramSize = new(columns.Sum() + 14 * Math.Max(0, Diagram.ColumnDefinitions.Count - 1),
            rows.Sum() + 14 * Math.Max(0, Diagram.RowDefinitions.Count - 1));

        var status = _model.OverviewMessage;
        if (status.Length == 0 && overview is not null)
        {
            if (tiles.IsEmpty) status = "No connected monitors.";
            else if (overview.EnabledCount == 0) status = overview.Missing.Any(m => m.Enabled)
                ? "No enabled monitor is connected." : "No monitors enabled.";
        }
        OverviewStatus.Text = status;
        ToolTip.SetTip(OverviewStatus, status.Length == 0 ? null : status);
        Retry.IsVisible = overview is null || overview.Problem is not null;
        ShowUnavailable();
        if (restoreFocus is not null)
            Diagram.Children.OfType<MonitorCard>().FirstOrDefault(card =>
                AutomationProperties.GetAutomationId(card.Order) == restoreFocus)?.Order.Focus();
    }

    private DateOnly Today => DateOnly.FromDateTime(_model.Clock.GetUtcNow().UtcDateTime);

    private void ShowUnavailable()
    {
        var overview = _model.Overview;
        UnavailableSection.IsVisible = overview?.Missing.Length > 0;
        if (!UnavailableSection.IsVisible && UnavailableToggle.IsChecked == true)
        {
            UnavailableToggle.IsChecked = false;
            return;
        }
        var expanded = UnavailableToggle.IsChecked == true;
        if (expanded && overview is not null && overview.ReviewDate != Today && _model.CanEditOverview)
        {
            _ = _model.ReconcileAsync();
            return;
        }
        UnavailableToggle.Content = $"{(expanded ? "⌄" : "›")}   Unavailable monitors ({overview?.Missing.Length ?? 0})";
        UnavailableToggle.IsEnabled = overview?.Missing.Length > 0 && _model.CanEditOverview;
        UnavailableScroll.IsVisible = expanded && UnavailableToggle.IsEnabled;
        UnavailableList.Children.Clear();
        if (UnavailableScroll.IsVisible && overview is not null)
        {
            foreach (var record in overview.Missing)
            {
                var row = new Grid { ColumnDefinitions = new("*,Auto") };
                var description = DescribeMissing(record);
                row.Children.Add(new TextBlock { Text = description, FontSize = 12, TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center });
                var button = ForgetButton("Forget", $"ForgetMonitor-{record.Binding.Id}", new([record], false));
                AutomationProperties.SetName(button, $"Forget {description}");
                Grid.SetColumn(button, 1);
                row.Children.Add(button);
                UnavailableList.Children.Add(row);
            }
            if (!overview.Old.IsEmpty)
                UnavailableList.Children.Add(ForgetButton($"Forget old monitors ({overview.Old.Length})",
                    "ForgetOldMonitors", new(overview.Old, true)));
        }
        SizeForPage();
    }

    private static string DescribeMissing(MonitorSettings record)
    {
        var b = record.Binding.Bounds;
        return $"{b.Width} × {b.Height} at ({b.X}, {b.Y}) · {record.Preset}\nMissing since {record.MissingSinceUtc:yyyy-MM-dd} UTC";
    }

    private Button ForgetButton(string label, string id, ForgetRequest request)
    {
        var button = new Button { Content = label, Classes = { "footer" }, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetAutomationId(button, id);
        button.Click += async (_, _) =>
        {
            var cancel = new Button { Content = "Cancel", IsCancel = true };
            var confirm = new Button { Content = "Forget" };
            AutomationProperties.SetAutomationId(confirm, "ConfirmForget");
            AutomationProperties.SetAutomationId(cancel, "CancelForget");
            var dialog = new Window
            {
                RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark,
                Title = request.Bulk ? "Forget old monitors?" : "Forget monitor?",
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Width = Math.Min(420, ClientSize.Width), SizeToContent = SizeToContent.Height,
                ShowInTaskbar = false, CanResize = false,
                Content = new StackPanel
                {
                    Margin = new Thickness(16), Spacing = 12,
                    Children =
                    {
                        new TextBlock { Text = "Remove these saved monitor layouts?" },
                        new ScrollViewer { MaxHeight = Math.Min(320, ClientSize.Height / 2), Content = new TextBlock
                            { Text = string.Join("\n\n", request.Records.Select(DescribeMissing)), TextWrapping = TextWrapping.Wrap } },
                        new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
                            Spacing = 8, Children = { confirm, cancel } }
                    }
                }
            };
            dialog.Opened += (_, _) => cancel.Focus();
            confirm.Click += (_, _) => dialog.Close(true);
            cancel.Click += (_, _) => dialog.Close(false);
            if (await dialog.ShowDialog<bool>(this) && !_closed) await _model.ConfirmForgetAsync(request);
        };
        return button;
    }

    // A width-only drag in a tall view must not make that height the user's preference.
    internal void RememberUserSize(Size size)
    {
        _preferredSize = new(
            Math.Abs(size.Width - _lastApplied.Width) > 0.5 ? size.Width : _preferredSize.Width,
            Math.Abs(size.Height - _lastApplied.Height) > 0.5 ? size.Height : _preferredSize.Height);
    }

    internal void ApplyViewSize(Size available)
    {
        // The editor inherits the overview width. Resolve it first so preview
        // height and wrapped unavailable rows use the actual content width.
        var width = _page == 1 ? Math.Max(584, _diagramSize.Width + 132) : 584;
        var minWidth = Math.Min(width, Math.Min(1120, available.Width));
        var actualWidth = Math.Clamp(_preferredSize.Width, minWidth, available.Width);
        var height = _editor is not null ? _editor.DesiredHeight(actualWidth) : _page switch
        {
            1 => OverviewHeight(actualWidth),
            2 => 433,
            _ => 166 // Clients and About
        };
        var minHeight = Math.Min(height, Math.Min(800, available.Height));
        var actualHeight = Math.Clamp(_preferredSize.Height, minHeight, available.Height);

        MinWidth = minWidth;
        MinHeight = minHeight;
        Width = actualWidth;
        Height = actualHeight;
        _lastApplied = new(actualWidth, actualHeight);
        UnavailableScroll.MaxHeight = Math.Max(0, actualHeight - 135);
    }

    private double OverviewHeight(double width)
    {
        var height = Math.Max(166, _diagramSize.Height + 155);
        if (!UnavailableScroll.IsVisible) return height;
        UnavailableList.Measure(new Size(Math.Max(1, width - 132), double.PositiveInfinity));
        return height + UnavailableList.DesiredSize.Height;
    }

    private void SizeForPage()
    {
        if (_closed || !IsVisible || _sizing || WindowState != Avalonia.Controls.WindowState.Normal) return;
        _sizing = true;
        try
        {
            var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
            var scale = RenderScaling;
            var frame = FrameSize ?? ClientSize;
            var frameW = Math.Max(0, frame.Width - ClientSize.Width);
            var frameH = Math.Max(0, frame.Height - ClientSize.Height);
            var maxW = screen is null ? 1120 : Math.Max(1, Math.Floor(screen.WorkingArea.Width / scale - frameW));
            var maxH = screen is null ? 800 : Math.Max(1, Math.Floor(screen.WorkingArea.Height / scale - frameH));
            ApplyViewSize(new Size(maxW, maxH));
            if (screen is null) return;
            var area = screen.WorkingArea;
            var x = Math.Clamp(Position.X, area.X, Math.Max(area.X, area.Right - (int)Math.Ceiling((Width + frameW) * scale)));
            var y = Math.Clamp(Position.Y, area.Y, Math.Max(area.Y, area.Bottom - (int)Math.Ceiling((Height + frameH) * scale)));
            if (Position.X != x || Position.Y != y) Position = new PixelPoint(x, y);
        }
        finally { _sizing = false; }
    }
}

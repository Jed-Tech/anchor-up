using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Desktop.ViewModels;

namespace EveWindowArranger.Desktop.Views;

public sealed partial class MonitorCard : Grid
{
    internal double RightReserve { get; private set; }

    public MonitorCard() => InitializeComponent();

    internal MonitorCard(MonitorTile tile, WorkflowViewModel model, bool contrast) : this()
    {
        var display = tile.Display;
        var number = tile.Surface.Number;
        var aspect = display.Bounds.Width / display.Bounds.Height;
        Width = aspect >= 1 ? Math.Clamp(Math.Round(123 * aspect), 150, 320) : 123;
        Height = aspect >= 1 ? 123 : Math.Clamp(Math.Round(123 / aspect), 150, 320);
        Ordinal.Text = number.ToString();
        TitleText.Text = tile.Name;
        ResolutionText.Text = $"{display.ActivePixels.Width} × {display.ActivePixels.Height}";
        if (Width < 180)
        {
            OrderLabel.IsVisible = false;
            Grid.SetColumn(ResolutionText, 0);
            Grid.SetRow(ResolutionText, 1);
            ResolutionText.Margin = default;
            TitleText.Measure(Size.Infinity);
            ResolutionText.Measure(Size.Infinity);
            RightReserve = Math.Max(0, Math.Ceiling(Math.Max(TitleText.DesiredSize.Width,
                ResolutionText.DesiredSize.Width)) + 22 - Width);
            CaptionBackground.Margin = new Thickness(2, 2, 2 - RightReserve, 2);
            Margin = new Thickness(0, 0, RightReserve, 0);
        }
        var name = $"Monitor {number}, {tile.Name}, {ResolutionText.Text}";
        AutomationProperties.SetAutomationId(Glass, $"EditMonitor{number}");
        AutomationProperties.SetName(Glass, $"Edit {name}, {tile.Record.Preset}");
        AutomationProperties.SetAutomationId(Order, $"MonitorOrder{number}");
        AutomationProperties.SetName(Order, $"{name} arrangement order");
        Glass.Click += (_, _) => model.EditMonitor(tile);
        Hint.IsVisible = tile.Rank != 0;
        var maximum = model.Overview!.EnabledCount + (tile.Rank == 0 ? 1 : 0);
        Order.ItemsSource = Enumerable.Range(0, maximum + 1).Select(RankLabel).ToArray();
        Order.SelectedIndex = tile.Rank;
        Order.SelectionChanged += async (_, _) =>
        {
            if (Order.SelectedIndex < 0 || Order.SelectedIndex == tile.Rank) return;
            if (model.CanEditOverview) await model.ChangeOrderAsync(tile, Order.SelectedIndex);
            else Order.SelectedIndex = tile.Rank;
        };
        IsEnabled = model.CanEditOverview && display.IsAvailable;
        DrawPanes(tile, aspect, contrast);
    }

    private static string RankLabel(int n) => n == 0 ? "Off" : n + ((n % 100) is 11 or 12 or 13 ? "th" :
        (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" });

    private void DrawPanes(MonitorTile tile, double aspect, bool contrast)
    {
        var width = Math.Min(Width - 4, (Height - 4) * aspect);
        var height = width / aspect;
        Panes.Width = width;
        Panes.Height = height;
        var work = tile.Display.WorkArea;
        var off = tile.Rank == 0;
        if (off && !contrast) Panes.Opacity = 0.5;
        var i = 0;
        foreach (var outline in tile.Outlines)
        {
            var left = (outline.X - work.X) / work.Width;
            var top = (outline.Y - work.Y) / work.Height;
            var w = outline.Width / work.Width;
            var h = outline.Height / work.Height;
            // Simplify the overlapping split presets into adjoining panes on the overview.
            if (tile.Record.Preset is MonitorPreset.HalvesLeftRight or MonitorPreset.Corners)
            {
                left = i % 2 == 1 ? 0.5 : 0;
                w = 0.5;
            }
            if (tile.Record.Preset is MonitorPreset.HalvesUpDown or MonitorPreset.Corners)
            {
                top = i >= tile.Outlines.Length / 2 ? 0.5 : 0;
                h = 0.5;
            }
            var even = i++ % 2 == 0;
            var pane = new Border
            {
                Width = Math.Max(1, width * w), Height = Math.Max(1, height * h),
                BorderThickness = new Thickness(1), BorderBrush = contrast ? Brushes.White : Brush.Parse("#1C1916"),
                Background = contrast ? Brushes.Black : off ? Brushes.DimGray : new LinearGradientBrush
                {
                    GradientStops = [new(Color.Parse(even ? "#6B5546" : "#5D4940"), 0),
                        new(Color.Parse(even ? "#46362C" : "#3C2F28"), 1)],
                    EndPoint = new RelativePoint(0.7, 1, RelativeUnit.Relative)
                },
                Child = new Border { Height = 9, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
                    Background = contrast ? Brushes.White : off ? Brushes.Gray : Brush.Parse("#3D352E") }
            };
            Canvas.SetLeft(pane, left * width);
            Canvas.SetTop(pane, top * height);
            Panes.Children.Add(pane);
        }
    }
}

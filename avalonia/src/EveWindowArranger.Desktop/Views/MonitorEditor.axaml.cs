using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Desktop.ViewModels;

namespace EveWindowArranger.Desktop.Views;

public sealed partial class MonitorEditor : UserControl
{
    private sealed record Choice(MonitorPreset Preset, string Name, string Fill)
    {
        public override string ToString() => Name;
    }

    private static readonly Choice[] Choices =
    [
        new(MonitorPreset.Full, "Full", "Fills the whole monitor."),
        new(MonitorPreset.HalvesUpDown, "Halves (up/down)", "Fills top, then bottom."),
        new(MonitorPreset.HalvesLeftRight, "Halves (Left/Right)", "Fills left, then right."),
        new(MonitorPreset.Corners, "Corners", "Fills top-left, top-right, bottom-left, then bottom-right."),
        new(MonitorPreset.HorizontalTiles, "Tiled horizontally", "Fills left to right."),
        new(MonitorPreset.VerticalTiles, "Tiled vertically", "Fills top to bottom."),
        new(MonitorPreset.DiagonalTiles, "Tiled diagonally", "Fills top-left to bottom-right."),
        new(MonitorPreset.HalvesTiledLeftRight, "Halves (tiled left then right)", "Fills the left column top to bottom, then the right column.")
    ];

    private readonly MonitorDraft _draft = null!;
    private readonly WorkflowViewModel _model = null!;
    private readonly double _initialWidth;
    internal event Action? LayoutChanged;

    public MonitorEditor() => InitializeComponent();

    internal MonitorEditor(WorkflowViewModel model, double width) : this()
    {
        _model = model;
        _draft = model.Editor!;
        _initialWidth = width;
        Preview.Draft = _draft;
        WidthAxis.Attach(_draft, true);
        HeightAxis.Attach(_draft, false);
        Preset.ItemTemplate = new FuncDataTemplate<Choice>((item, _) => Row(item!, true));
        Preset.SelectionBoxItemTemplate = new FuncDataTemplate<Choice>((item, _) => Row(item!, false));
        Preset.ItemsSource = Choices;
        Preset.SelectionChanged += (_, _) =>
        {
            if (Preset.SelectedItem is Choice item) _draft.SelectPreset(item.Preset);
        };
        Minus.Click += (_, _) => _draft.SetCount(_draft.Value.Count - 1);
        Plus.Click += (_, _) => _draft.SetCount(_draft.Value.Count + 1);
        Reset.Click += (_, _) => _draft.ResetSize();
        Cancel.Click += (_, _) => model.CancelEditor();
        Save.Click += async (_, _) =>
        {
            WidthAxis.Commit();
            HeightAxis.Commit();
            await model.SaveEditorAsync();
        };
        Middle.SizeChanged += (_, _) => FitStage();
        _draft.Changed += Sync;
        model.PropertyChanged += ModelChanged;
        DetachedFromVisualTree += (_, _) =>
        {
            _draft.Changed -= Sync;
            model.PropertyChanged -= ModelChanged;
        };
        Sync();
    }

    private static StackPanel Row(Choice item, bool expanded)
    {
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(new TextBlock { Text = item.Name, FontWeight = FontWeight.SemiBold, FontSize = 13.5 });
        if (expanded)
            text.Children.Add(new TextBlock { Text = item.Fill, FontSize = 11 });
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 10,
            Children = { new PresetIcon(item.Preset) { Width = 56, Height = 34 }, text }
        };
        AutomationProperties.SetName(row, $"{item.Name}. {item.Fill}");
        return row;
    }

    private void ModelChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(WorkflowViewModel.OverviewBusy)) Save.IsEnabled = _model.CanSaveEditor;
    }

    private void Sync()
    {
        var value = _draft.Value;
        var display = _draft.Display;
        var number = _draft.Number;
        Number.Text = number.ToString();
        MonitorName.Text = display.FriendlyName ?? $"Monitor {number}";
        Info.Text = $"Monitor {number} · {display.ActivePixels.Width} × {display.ActivePixels.Height}";
        Dirty.IsVisible = _draft.Dirty;
        var bannerChanged = Banner.IsVisible == _draft.Connected;
        Banner.IsVisible = !_draft.Connected;
        if (!_draft.Editable) Preset.IsDropDownOpen = false;
        Preset.IsEnabled = Controls.IsEnabled = _draft.Editable;
        Save.IsEnabled = _model.CanSaveEditor;
        Cancel.IsEnabled = !_draft.Saving;
        var choice = Choices.Single(c => c.Preset == value.Preset);
        Preset.SelectedItem = choice;
        AutomationProperties.SetHelpText(Preset, choice.Fill);
        AutomationProperties.SetName(Preview, $"{choice.Name}. {choice.Fill}");
        Preview.Opacity = _draft.Connected ? 1 : .55;
        Preview.InvalidateVisual();
        WidthAxis.Sync();
        HeightAxis.Sync();
        Reset.IsVisible = WidthAxis.Entry.IsVisible || HeightAxis.Entry.IsVisible;
        Stepper.IsVisible = _draft.Tiled;
        CountLabel.Text = value.Preset == MonitorPreset.HalvesTiledLeftRight ? "# of clients per column" : "# of clients";
        Count.Text = value.Count.ToString();
        Minus.IsEnabled = value.Count > 1;
        Plus.IsEnabled = value.Count < 16;
        Message.Text = _draft.Error;
        if (bannerChanged) LayoutChanged?.Invoke();
    }

    private double Aspect => _draft.Display.Bounds.Width / _draft.Display.Bounds.Height;
    private double PreferredHeight(double width) => Math.Min(width / Aspect, Aspect < 1 ? 452 : double.PositiveInfinity);
    internal Size AutomaticSize => new(_initialWidth,
        Math.Ceiling(64 + 63 + ControlsHeight + PreferredHeight(Math.Max(584, _initialWidth) - 32) + (_draft.Connected ? 0 : 50)));

    // Preset + stage margins + two axis rows + the reserved stepper row.
    private const double ControlsHeight = 68 + 34 + 104 + 44;

    private void FitStage()
    {
        var width = Math.Max(1, Middle.Bounds.Width - 32);
        var height = Math.Min(PreferredHeight(width), Math.Max(180, Middle.Bounds.Height - ControlsHeight));
        Stage.Width = Math.Min(width, height * Aspect);
        Stage.Height = height;
    }
}

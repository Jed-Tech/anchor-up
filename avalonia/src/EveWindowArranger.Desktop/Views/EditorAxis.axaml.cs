using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using EveWindowArranger.Core.Layouts;
using EveWindowArranger.Desktop.ViewModels;

namespace EveWindowArranger.Desktop.Views;

public sealed partial class EditorAxis : Grid
{
    private MonitorDraft _draft = null!;
    private bool _horizontal, _syncing;
    private int _value;

    public EditorAxis() => InitializeComponent();

    internal void Attach(MonitorDraft draft, bool horizontal)
    {
        _draft = draft;
        _horizontal = horizontal;
        var axis = horizontal ? "Width" : "Height";
        Label.Text = $"Window {axis.ToLowerInvariant()}";
        AutomationProperties.SetAutomationId(Scale, axis + "Slider");
        AutomationProperties.SetAutomationId(Pixels, axis + "Pixels");
        AutomationProperties.SetName(Scale, Label.Text + " slider");
        AutomationProperties.SetName(Pixels, Label.Text + " in pixels");
        Scale.ValueChanged += (_, e) =>
        {
            if (!_syncing) draft.SetPixels(horizontal, (int)Math.Round(e.NewValue));
        };
        Pixels.LostFocus += (_, _) => Commit();
        Pixels.KeyDown += (_, e) =>
        {
            if (e.Key is not (Key.Enter or Key.Up or Key.Down)) return;
            Commit(e.Key == Key.Up ? 1 : e.Key == Key.Down ? -1 : 0);
            e.Handled = true;
        };
    }

    internal void Commit(int step = 0)
    {
        if (!_draft.Editable || !Entry.IsVisible || _syncing) return;
        var value = int.TryParse(Pixels.Text, out var parsed) ? parsed : _value;
        var clamped = (int)Math.Clamp((long)value + step, 1, int.MaxValue);
        if (clamped != _value) _draft.SetPixels(_horizontal, clamped);
        Pixels.Text = _value.ToString();
    }

    internal void Sync()
    {
        var axes = LayoutProjection.Axes(_draft.Value.Preset);
        var kind = _horizontal ? axes.X : axes.Y;
        var fixedAxis = kind == LayoutProjection.Axis.Fixed;
        var current = _draft.Size(_draft.Value.WidthPx, _draft.Value.HeightPx);
        _value = _horizontal ? current.Width : current.Height;
        _syncing = true;
        try
        {
            Kind.IsVisible = !fixedAxis;
            Kind.Text = fixedAxis ? "" : kind == LayoutProjection.Axis.Split ? "split axis" : "tile axis";
            Readout.IsVisible = fixedAxis;
            Readout.Text = $"Full {(_horizontal ? "width" : "height")} · {_value}px (not adjustable)";
            Range.IsVisible = Entry.IsVisible = !fixedAxis;
            if (fixedAxis) return;
            var min = _draft.Size(1, 1);
            var max = _draft.Size(int.MaxValue, int.MaxValue);
            Scale.Maximum = _horizontal ? max.Width : max.Height;
            Scale.Minimum = _horizontal ? min.Width : min.Height;
            Scale.Value = _value;
            Limits.Text = $"{Scale.Minimum} – {Scale.Maximum}px";
            if (!Pixels.IsFocused) Pixels.Text = _value.ToString();
        }
        finally { _syncing = false; }
    }
}

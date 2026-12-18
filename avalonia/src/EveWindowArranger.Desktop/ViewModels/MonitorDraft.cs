using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;
using EveWindowArranger.Windows.Displays;

namespace EveWindowArranger.Desktop.ViewModels;

// The editor owns only one record. Neither the live selection nor the committed
// settings used by arrangement commands are edited in place.
internal sealed class MonitorDraft
{
    private readonly WindowsMonitorBindingResolver _resolver = new();
    private DisplaySnapshot _snapshot;
    public MonitorTile Entry { get; }
    public DisplayDescriptor Display { get; private set; }
    public int Number { get; private set; }
    public MonitorSettings Value { get; private set; }
    public bool Dirty => Value != Entry.Record;
    public bool Connected { get; private set; }
    public bool Saving { get; private set; }
    public bool Editable => Connected && !Saving;
    public string Error { get; private set; } = "";
    public ImmutableArray<DesktopRect> Outlines { get; private set; }
    public event Action? Changed;

    public MonitorDraft(MonitorTile tile, DisplaySnapshot snapshot)
    {
        Entry = tile;
        Display = tile.Display;
        Number = tile.Surface.Number;
        Value = tile.Record;
        _snapshot = snapshot;
        Outlines = tile.Outlines;
        Refresh(snapshot);
    }

    public void Refresh(DisplaySnapshot? snapshot)
    {
        var match = snapshot is null ? null : _resolver.ResolveSaved([Value.Binding], snapshot)[0];
        Connected = match?.Status == MonitorMatchStatus.Resolved;
        if (Connected)
        {
            _snapshot = snapshot!;
            Display = _snapshot.RequireDisplay(match!.ResolvedDisplay!);
            Number = DiagramSurface.From(_snapshot).Single(s => s.Display.Bounds == Display.Bounds).Number;
            Project();
        }
        Changed?.Invoke();
    }

    public (int Width, int Height) Size(int? width = null, int? height = null) =>
        LayoutProjection.Size(Value.Preset, (int)Display.WorkArea.Width, (int)Display.WorkArea.Height, width, height);

    public void SelectPreset(MonitorPreset preset)
    {
        if (!Editable || Value.Preset == preset) return;
        Value = Value with { Preset = preset };
        ResetSize();
    }

    public void ResetSize()
    {
        if (!Editable) return;
        var natural = Size();
        var axes = LayoutProjection.Axes(Value.Preset);
        Update(Value with
        {
            WidthPx = axes.X == LayoutProjection.Axis.Fixed ? Value.WidthPx : natural.Width,
            HeightPx = axes.Y == LayoutProjection.Axis.Fixed ? Value.HeightPx : natural.Height
        });
    }

    public void SetPixels(bool horizontal, int pixels)
    {
        if (!Editable) return;
        var axes = LayoutProjection.Axes(Value.Preset);
        if ((horizontal ? axes.X : axes.Y) == LayoutProjection.Axis.Fixed) return;
        var size = Size(Math.Max(1, pixels), Math.Max(1, pixels));
        Update(horizontal ? Value with { WidthPx = size.Width } : Value with { HeightPx = size.Height });
    }

    public bool Tiled => LayoutProjection.Axes(Value.Preset).Y == LayoutProjection.Axis.Tile ||
        LayoutProjection.Axes(Value.Preset).X == LayoutProjection.Axis.Tile;

    public void SetCount(int count)
    {
        if (Editable && Tiled) Update(Value with { Count = Math.Clamp(count, 1, 16) });
    }

    private void Update(MonitorSettings next)
    {
        Value = next;
        Error = "";
        Project();
        Changed?.Invoke();
    }

    private void Project()
    {
        // A disabled monitor can still be edited. Enable only this preview copy.
        var selection = MonitorSelection.Select(_snapshot, [Value with { Enabled = true }],
            _resolver.ResolveSaved([Value.Binding], _snapshot));
        Outlines = LayoutProjection.Preview(selection).Outlines;
    }

    public void SetSaving(bool saving, string error = "")
    {
        Saving = saving;
        Error = error;
        Changed?.Invoke();
    }
}

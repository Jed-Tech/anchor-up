using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Desktop.ViewModels;

namespace EveWindowArranger.Desktop.Views;

public sealed class EditorPreview : Control
{
    internal MonitorDraft? Draft { get; set; }

    public override void Render(DrawingContext context)
    {
        if (Draft is not { } draft || Bounds.Width <= 0 || Bounds.Height <= 0) return;
        var monitor = draft.Display.Bounds;
        var sx = Bounds.Width / monitor.Width;
        var sy = Bounds.Height / monitor.Height;
        var line = new Pen(draft.Connected ? Brush.Parse("#D9E6C6A0") : Brushes.LightGray, 1.5);
        var title = draft.Connected ? Brush.Parse("#3D352E") : Brushes.DarkGray;
        var a = draft.Connected ? Brush.Parse("#9E6B5546") : Brushes.DimGray;
        var b = draft.Connected ? Brush.Parse("#9E5D4940") : Brushes.Gray;
        using var clip = context.PushClip(new Rect(Bounds.Size));
        var i = 0;
        foreach (var outline in draft.Outlines)
        {
            var rect = new Rect((outline.X - monitor.X) * sx, (outline.Y - monitor.Y) * sy,
                outline.Width * sx, outline.Height * sy);
            context.DrawRectangle(i++ % 2 == 0 ? a : b, null, rect);
            context.DrawRectangle(title, null, new Rect(rect.X, rect.Y, rect.Width, Math.Min(11, rect.Height)));
            context.DrawRectangle(null, line, rect);
        }
    }
}

// Small schematic icons illustrate the preset independently of the live draft.
internal sealed class PresetIcon(MonitorPreset preset) : Control
{
    public override void Render(DrawingContext context)
    {
        var outline = new Pen(Brush.Parse("#C09A70"));
        void Pane(double x, double y, double w, double h)
        {
            var pane = new Rect(x * 55 + .5, y * 33 + .5, w * 55, h * 33);
            context.DrawRectangle(Brush.Parse("#685141"), null, pane);
            context.DrawRectangle(Brush.Parse("#3D352E"), null, new Rect(pane.X, pane.Y, pane.Width, Math.Min(5, pane.Height / 4)));
            context.DrawRectangle(null, outline, pane);
        }
        if (preset == MonitorPreset.DiagonalTiles)
        {
            for (var i = 0; i < 4; i++) Pane(i / 8d, i / 8d, .625, .625);
            return;
        }
        var (columns, rows) = preset switch
        {
            MonitorPreset.HalvesUpDown => (1, 2),
            MonitorPreset.HalvesLeftRight => (2, 1),
            MonitorPreset.Corners => (2, 2),
            MonitorPreset.HorizontalTiles => (4, 1),
            MonitorPreset.VerticalTiles => (1, 4),
            MonitorPreset.HalvesTiledLeftRight => (2, 4),
            _ => (1, 1)
        };
        for (var x = 0; x < columns; x++)
            for (var y = 0; y < rows; y++)
                Pane((double)x / columns, (double)y / rows, 1d / columns, 1d / rows);
    }
}

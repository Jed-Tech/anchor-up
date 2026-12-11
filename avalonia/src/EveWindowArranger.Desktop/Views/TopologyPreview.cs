using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Desktop.Views;

public sealed class TopologyPreview : Control
{
    public static readonly StyledProperty<DisplaySnapshot?> SnapshotProperty =
        AvaloniaProperty.Register<TopologyPreview, DisplaySnapshot?>(nameof(Snapshot));
    public static readonly StyledProperty<LayoutResolution?> ResolutionProperty =
        AvaloniaProperty.Register<TopologyPreview, LayoutResolution?>(nameof(Resolution));
    public static readonly StyledProperty<IBrush> OutlineProperty =
        AvaloniaProperty.Register<TopologyPreview, IBrush>(nameof(Outline), Brushes.Gray);

    static TopologyPreview() => AffectsRender<TopologyPreview>(SnapshotProperty, ResolutionProperty, OutlineProperty);

    public DisplaySnapshot? Snapshot
    {
        get => GetValue(SnapshotProperty);
        set => SetValue(SnapshotProperty, value);
    }

    public LayoutResolution? Resolution
    {
        get => GetValue(ResolutionProperty);
        set => SetValue(ResolutionProperty, value);
    }

    public IBrush Outline
    {
        get => GetValue(OutlineProperty);
        set => SetValue(OutlineProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        const double padding = 4;
        if (Snapshot is not { Displays.Length: > 0 } snapshot || Bounds.Width <= 2 * padding || Bounds.Height <= 2 * padding)
            return;

        var left = snapshot.Displays.Min(display => display.Bounds.X);
        var top = snapshot.Displays.Min(display => display.Bounds.Y);
        var width = snapshot.Displays.Max(display => display.Bounds.X + display.Bounds.Width) - left;
        var height = snapshot.Displays.Max(display => display.Bounds.Y + display.Bounds.Height) - top;
        var scale = Math.Min((Bounds.Width - 2 * padding) / width, (Bounds.Height - 2 * padding) / height);
        if (!double.IsFinite(scale) || scale <= 0)
            return;

        var offsetX = (Bounds.Width - width * scale) / 2;
        var offsetY = (Bounds.Height - height * scale) / 2;
        Rect Map(DesktopRect rectangle) => new(offsetX + (rectangle.X - left) * scale,
            offsetY + (rectangle.Y - top) * scale, rectangle.Width * scale, rectangle.Height * scale);

        using var clip = context.PushClip(new Rect(Bounds.Size));
        var displayOutline = new Pen(Outline);
        var targetOutline = new Pen(Outline, 2, DashStyle.Dash);
        foreach (var display in snapshot.Displays)
            context.DrawRectangle(null, displayOutline, Map(display.Bounds));

        if (Resolution is { } resolution && resolution.SnapshotRevision == snapshot.Revision)
        {
            foreach (var target in resolution.Targets)
                context.DrawRectangle(null, targetOutline, Map(target.Bounds));
        }
    }
}

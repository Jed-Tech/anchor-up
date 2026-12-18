using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;
using EveWindowArranger.Windows.Displays;

namespace EveWindowArranger.Desktop.ViewModels;

internal sealed record MonitorTile(DiagramSurface Surface, MonitorSettings Record, int Rank,
    ImmutableArray<DesktopRect> Outlines)
{
    public DisplayDescriptor Display => Surface.Display;
    public string Name => Display.FriendlyName ?? $"Monitor {Surface.Number}";
}

internal sealed record ForgetRequest(ImmutableArray<MonitorSettings> Records, bool Bulk);

internal sealed class MonitorOverview
{
    private readonly DisplaySnapshot _snapshot;
    private readonly ImmutableArray<MonitorSettings> _records;
    private readonly WindowsMonitorBindingResolver _resolver = new();
    public ImmutableArray<MonitorTile> Tiles { get; }
    public ImmutableArray<MonitorSettings> Missing { get; }
    public ImmutableArray<MonitorSettings> Old { get; }
    public DateOnly ReviewDate { get; }
    public bool DatesChanged { get; }
    public string? Problem { get; }
    public int EnabledCount => Tiles.Count(t => t.Rank > 0);

    public MonitorOverview(DisplaySnapshot snapshot, ImmutableArray<MonitorSettings>? saved, DateOnly today)
    {
        _snapshot = snapshot;
        ReviewDate = today;
        var matches = _resolver.ResolveSaved([.. (saved ?? []).Select(m => m.Binding)], snapshot);
        var selection = MonitorSelection.Select(snapshot, saved, matches);
        if (selection.Status is SelectionStatus.NeedsInformation or SelectionStatus.Invalid ||
            matches.Any(m => m.Status is MonitorMatchStatus.Ambiguous or MonitorMatchStatus.Unavailable))
            Problem = "Monitor information is ambiguous or unavailable. Refresh before editing.";

        _records = saved ?? [.. selection.Monitors.Select(m => Natural(snapshot.RequireDisplay(m.Display), true))];
        var missing = matches.Where(m => m.Status == MonitorMatchStatus.Missing).Select(m => m.BindingId).ToHashSet();
        if (Problem is null && saved.HasValue)
        {
            for (var i = 0; i < _records.Length; i++)
            {
                var item = _records[i];
                DateOnly? since = missing.Contains(item.Binding.Id) ? item.MissingSinceUtc ?? today : null;
                if (since == item.MissingSinceUtc) continue;
                _records = _records.SetItem(i, item with { MissingSinceUtc = since });
                DatesChanged = true;
            }
        }
        Missing = [.. _records.Where(m => missing.Contains(m.Binding.Id))];
        Old = [.. Missing.Where(m => m.MissingSinceUtc is { } since && today.DayNumber - since.DayNumber >= 180)];
        var ranks = selection.Monitors.Select((m, i) => (m.Display, Rank: i + 1)).ToDictionary(m => m.Display, m => m.Rank);
        Tiles = [.. DiagramSurface.From(snapshot).Select(surface =>
        {
            var display = surface.Display;
            var record = _records.FirstOrDefault(m => m.Binding.Bounds == display.Bounds) ?? Natural(display, false);
            var rank = ranks.GetValueOrDefault(display.Id);
            var preview = Select([record with { Enabled = true }]);
            return new MonitorTile(surface, record, rank, LayoutProjection.Preview(preview).Outlines);
        })];
    }

    private static MonitorSettings Natural(DisplayDescriptor display, bool enabled)
    {
        var size = LayoutProjection.Size(MonitorPreset.HalvesLeftRight,
            (int)display.WorkArea.Width, (int)display.WorkArea.Height);
        return new(new(Guid.NewGuid().ToString("N"), display.Bounds), enabled,
            MonitorPreset.HalvesLeftRight, size.Width, size.Height);
    }

    private MonitorSelection Select(ImmutableArray<MonitorSettings> records) =>
        MonitorSelection.Select(_snapshot, records, _resolver.ResolveSaved([.. records.Select(m => m.Binding)], _snapshot));

    public ImmutableArray<MonitorSettings> DatedRecords => _records;

    public ImmutableArray<MonitorSettings> ChangeOrder(MonitorTile tile, int rank)
    {
        if (Problem is not null || !Tiles.Contains(tile) || !tile.Display.IsAvailable ||
            rank < 0 || rank > EnabledCount + (tile.Rank == 0 ? 1 : 0))
            throw new InvalidOperationException("Monitor order is no longer available.");
        var record = tile.Record with { Enabled = rank != 0 };
        var index = _records.IndexOf(tile.Record);
        var records = index < 0 ? _records.Add(record) : _records.SetItem(index, record);
        if (rank == 0) return records;
        var selection = Select(records);
        var keys = selection.Monitors.Select(m => m.Binding.Id).ToList();
        keys.Remove(record.Binding.Id);
        keys.Insert(rank - 1, record.Binding.Id);
        return selection.ReorderConnected([.. keys]);
    }

    public ImmutableArray<MonitorSettings>? Forget(ForgetRequest request)
    {
        if (Problem is not null || request.Records.IsDefaultOrEmpty ||
            (request.Bulk ? !Old.SequenceEqual(request.Records) :
                request.Records.Length != 1 || !Missing.Contains(request.Records[0])))
            return null;
        return [.. _records.Where(m => !request.Records.Contains(m))];
    }
}

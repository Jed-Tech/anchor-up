using System.Collections.Immutable;

namespace EveWindowArranger.Core.Contracts;

public enum SelectionStatus { Ready, NoEnabled, NoneConnected, NeedsInformation, Invalid }

public sealed record EffectiveMonitor(MonitorBinding Binding, DisplayId Display, MonitorSettings? Saved)
{
    public MonitorPreset Preset => Saved?.Preset ?? MonitorPreset.HalvesLeftRight;
    public int Count => Saved?.Count ?? 4;
    public int Capacity => CapacityFor(Preset, Count);

    internal static int CapacityFor(MonitorPreset preset, int count) => preset switch
    {
        MonitorPreset.Full => 1,
        MonitorPreset.HalvesLeftRight or MonitorPreset.HalvesUpDown => 2,
        MonitorPreset.Corners => 4,
        MonitorPreset.HalvesTiledLeftRight => 2 * count,
        _ => count
    };

    internal (HorizontalAnchor, VerticalAnchor) AnchorFor(int index)
    {
        var right = Preset switch
        {
            MonitorPreset.HalvesLeftRight => index == 1,
            MonitorPreset.Corners => index is 1 or 3,
            MonitorPreset.HalvesTiledLeftRight => index >= Count,
            _ => false
        };
        var bottom = Preset == MonitorPreset.HalvesUpDown && index == 1 || Preset == MonitorPreset.Corners && index >= 2;
        return (right ? HorizontalAnchor.Right : HorizontalAnchor.Left, bottom ? VerticalAnchor.Bottom : VerticalAnchor.Top);
    }
}

public sealed class MonitorSelection
{
    private readonly ImmutableArray<MonitorSettings>? _saved;

    private MonitorSelection(DisplaySnapshot snapshot, ImmutableArray<MonitorSettings>? saved,
        SelectionStatus status, ImmutableArray<EffectiveMonitor> monitors, ImmutableArray<FitFinding> findings)
    {
        Snapshot = snapshot;
        _saved = saved;
        Status = status;
        Monitors = monitors;
        Findings = findings;
    }

    public DisplaySnapshot Snapshot { get; }
    public SelectionStatus Status { get; }
    public ImmutableArray<EffectiveMonitor> Monitors { get; }
    public ImmutableArray<FitFinding> Findings { get; }

    public static MonitorSelection Select(DisplaySnapshot snapshot, ImmutableArray<MonitorSettings>? saved,
        ImmutableArray<MonitorMatchResult> matches)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        MonitorSelection Block(SelectionStatus status, FitFindingKind kind, string reason, string? binding = null) =>
            new(snapshot, saved, status, [], [new(kind, null, reason, binding)]);

        if (matches.IsDefault || matches.Any(match => match is null) ||
            matches.DistinctBy(match => match.BindingId).Count() != matches.Length)
            return Block(SelectionStatus.NeedsInformation, FitFindingKind.StaleRevision, "Missing or conflicting match evidence.");

        if (saved is not { } records)
        {
            if (!matches.IsEmpty)
                return Block(SelectionStatus.NeedsInformation, FitFindingKind.StaleRevision, "Unexpected saved matches for defaults.");
            return Defaults(snapshot);
        }

        try
        {
            MonitorSettings.ValidateCollection(records);
        }
        catch (ArgumentException error)
        {
            return Block(SelectionStatus.Invalid, FitFindingKind.CannotFit, error.Message);
        }

        var enabled = records.Where(record => record.Enabled).ToArray();
        if (enabled.Length == 0)
            return Block(SelectionStatus.NoEnabled, FitFindingKind.NoEnabled, "No monitor is enabled.");

        var evidence = matches.ToDictionary(match => match.BindingId, StringComparer.Ordinal);
        var selected = ImmutableArray.CreateBuilder<EffectiveMonitor>();
        foreach (var record in enabled)
        {
            var key = record.Binding.Id;
            if (!evidence.TryGetValue(key, out var match))
                return Block(SelectionStatus.NeedsInformation, FitFindingKind.StaleRevision, "Match evidence is absent.", key);
            try
            {
                match.ValidateFor(record.Binding, snapshot);
            }
            catch (ArgumentException error)
            {
                return Block(SelectionStatus.NeedsInformation, FitFindingKind.StaleRevision, error.Message, key);
            }
            if (match.Status == MonitorMatchStatus.Missing)
                continue;
            if (match.Status == MonitorMatchStatus.Ambiguous)
                return Block(SelectionStatus.NeedsInformation, FitFindingKind.AmbiguousMonitor, "Several surfaces match this monitor.", key);
            if (match.Status == MonitorMatchStatus.Unavailable)
                return Block(SelectionStatus.NeedsInformation, FitFindingKind.UnavailableMonitor, $"Surface unavailable: {match.UnavailableReason}.", key);
            selected.Add(new(record.Binding, match.ResolvedDisplay!, record));
        }
        return selected.Count == 0
            ? Block(SelectionStatus.NoneConnected, FitFindingKind.NoneConnected, "No enabled monitor is connected.")
            : new(snapshot, saved, SelectionStatus.Ready, selected.ToImmutable(), []);
    }

    private static MonitorSelection Defaults(DisplaySnapshot snapshot)
    {
        var eligible = snapshot.Displays.Where(display => display.IsAvailable).ToArray();
        var primary = eligible.Where(display => display.IsPrimary).ToArray();
        var others = eligible.Where(display => !display.IsPrimary).OrderBy(display => display.Number).ToArray();
        if (primary.Length > 1 || others.Length > 1 && (others[0].Number is null || others[0].Number == others[1].Number))
            return new(snapshot, null, SelectionStatus.NeedsInformation, [],
                [new(FitFindingKind.AmbiguousMonitor, null, "Cannot determine the default display order.")]);
        var chosen = primary.Concat(others.Take(1)).ToArray();
        if (chosen.Length == 0)
            return new(snapshot, null, SelectionStatus.NoneConnected, [],
                [new(FitFindingKind.NoneConnected, null, "No eligible monitor is connected.")]);
        if (chosen.Any(candidate => snapshot.Displays.Count(display => display.Bounds == candidate.Bounds) != 1))
            return new(snapshot, null, SelectionStatus.NeedsInformation, [],
                [new(FitFindingKind.AmbiguousMonitor, null, "A default destination has ambiguous bounds.")]);
        return new(snapshot, null, SelectionStatus.Ready, [.. chosen.Select(display =>
        {
            var bounds = display.Bounds;
            var key = FormattableString.Invariant($"default:{bounds.Space}:{bounds.X + 0:R}:{bounds.Y + 0:R}:{bounds.Width:R}:{bounds.Height:R}");
            return new EffectiveMonitor(new(key, bounds), display.Id, null);
        })], []);
    }

    public ImmutableArray<MonitorSettings> ReorderConnected(ImmutableArray<string> orderedKeys)
    {
        if (Status != SelectionStatus.Ready || _saved is not { } records)
            throw new InvalidOperationException("Reordering requires a resolved, explicit selection.");
        var visible = Monitors.ToDictionary(item => item.Binding.Id, item => item.Saved!, StringComparer.Ordinal);
        if (orderedKeys.IsDefault || orderedKeys.Length != visible.Count ||
            orderedKeys.Distinct().Count() != visible.Count || orderedKeys.Any(key => key is null || !visible.ContainsKey(key)))
            throw new ArgumentException("Supply each connected enabled key exactly once.", nameof(orderedKeys));
        var index = 0;
        return [.. records.Select(record => visible.ContainsKey(record.Binding.Id) ? visible[orderedKeys[index++]] : record)];
    }
}

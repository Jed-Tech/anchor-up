using System.Collections.Immutable;

namespace EveWindowArranger.Core.Contracts;

public enum ResetScope { None, Local, Global }

public sealed record SessionReset
{
    private SessionReset(ResetScope scope, ImmutableArray<string> bindings) => (Scope, Bindings) = (scope, bindings);

    public ResetScope Scope { get; }
    public ImmutableArray<string> Bindings { get; }
    public static SessionReset None { get; } = new(ResetScope.None, []);
    public static SessionReset Global { get; } = new(ResetScope.Global, []);

    public bool Equals(SessionReset? other) => other is not null && Scope == other.Scope &&
        Bindings.SequenceEqual(other.Bindings, StringComparer.Ordinal);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Scope);
        foreach (var binding in Bindings)
            hash.Add(binding, StringComparer.Ordinal);
        return hash.ToHashCode();
    }

    public static SessionReset AfterCommit(AppSettingsV2 previous, AppSettingsV2 committed)
    {
        ArgumentNullException.ThrowIfNull(previous);
        ArgumentNullException.ThrowIfNull(committed);
        if (previous.Monitors is not { } before || committed.Monitors is not { } after)
            return previous.Monitors.HasValue == committed.Monitors.HasValue ? None : Global;

        MonitorSettings.ValidateCollection(before);
        MonitorSettings.ValidateCollection(after);
        var enabled = before.Where(item => item.Enabled).ToArray();
        var updated = after.Where(item => item.Enabled).ToArray();
        if (!enabled.Select(item => item.Binding).SequenceEqual(updated.Select(item => item.Binding)))
            return Global;

        var local = ImmutableArray.CreateBuilder<string>();
        foreach (var (prior, current) in enabled.Zip(updated))
        {
            if (EffectiveMonitor.CapacityFor(prior.Preset, prior.Count) != EffectiveMonitor.CapacityFor(current.Preset, current.Count))
                return Global;
            if (prior.Preset != current.Preset || prior.WidthPx != current.WidthPx || prior.HeightPx != current.HeightPx)
                local.Add(current.Binding.Id);
        }
        return local.Count == 0 ? None : new(ResetScope.Local, local.ToImmutable());
    }
}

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

    public static SessionReset AfterCommit(AppSettingsV2 previous, AppSettingsV2 committed)
    {
        if (previous.Monitors is not { } before || committed.Monitors is not { } after)
            return previous.Monitors.HasValue == committed.Monitors.HasValue ? None : Global;

        MonitorSettings.ValidateCollection(before);
        MonitorSettings.ValidateCollection(after);
        var enabled = before.Where(item => item.Enabled).ToArray();
        var updated = after.Where(item => item.Enabled).ToArray();
        if (!enabled.Select(item => item.Binding.Id).SequenceEqual(updated.Select(item => item.Binding.Id)))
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

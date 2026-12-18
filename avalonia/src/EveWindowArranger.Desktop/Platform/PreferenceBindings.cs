using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Desktop.Platform;

internal interface ISystemBindings
{
    bool Register(ShortcutChord chord);
    bool Release(ShortcutChord chord);
    bool SetStartup(bool enabled);
}

// Reserve new chords before writing. Keep the old set live until publication,
// including when a reset swaps the two shortcuts.
internal sealed class PreferenceBindings(ISystemBindings system)
{
    private readonly HashSet<ShortcutChord> _active = [];
    private AppPreferences? _current;

    public bool Unavailable(ShortcutChord? chord) => chord is not null && !_active.Contains(chord);

    private static IEnumerable<ShortcutChord> Keys(AppPreferences settings) =>
        new[] { settings.ArrangeAll, settings.ArrangeNew }.OfType<ShortcutChord>().Distinct();

    public string Load(AppPreferences settings)
    {
        var error = "";
        foreach (var key in Keys(settings))
            if (!_active.Contains(key) && system.Register(key)) _active.Add(key);
        if (Keys(settings).Any(Unavailable)) error = "Shortcut unavailable. Review Settings.";
        if ((_current?.StartWithWindows ?? false) != settings.StartWithWindows &&
            !system.SetStartup(settings.StartWithWindows))
            error += " Could not update Start with Windows.";
        _current = settings;
        return error + ReleaseExcept(Keys(settings));
    }

    private string ReleaseExcept(IEnumerable<ShortcutChord> keep)
    {
        var failed = false;
        foreach (var key in _active.Except(keep).ToArray())
            if (system.Release(key)) _active.Remove(key);
            else failed = true;
        return failed ? " Could not release a shortcut. Restart Anchor Up." : "";
    }

    public async Task<(bool Saved, string Message)> ChangeAsync(AppPreferences next, Func<Task<SettingsResult>> save)
    {
        var previous = _current ?? throw new InvalidOperationException("Load preferences first.");
        var retained = _active.ToArray();
        var startupChanged = previous.StartWithWindows != next.StartWithWindows;
        foreach (var key in Keys(next).Except(Keys(previous)))
        {
            if (_active.Contains(key)) continue;
            if (!system.Register(key))
                return (false, "Shortcut unavailable." + ReleaseExcept(retained));
            _active.Add(key);
        }
        if (startupChanged && !system.SetStartup(next.StartWithWindows))
            return (false, "Could not update Start with Windows." + ReleaseExcept(retained));

        var published = false;
        var message = "";
        try
        {
            var result = await save();
            published = result.Status == SettingsStatus.Valid;
            if (published) _current = next;
            else message = "Settings not saved. " + string.Join(" ", result.Issues);
        }
        finally
        {
            if (!published && startupChanged && !system.SetStartup(previous.StartWithWindows))
                message += " Could not restore Start with Windows.";
            message += ReleaseExcept(published ? Keys(next) : retained);
        }
        return (published, message.Trim());
    }
}

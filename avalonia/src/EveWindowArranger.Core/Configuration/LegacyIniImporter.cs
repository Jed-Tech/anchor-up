using System.Collections.Immutable;
using System.Globalization;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Core.Configuration;

public sealed class LegacyIniImporter(IMonitorBindingResolver resolver) : ILegacySettingsImporter
{
    public Task<LegacyImportResult> ProposeAsync(LegacyImportInput input, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var warnings = ImmutableArray.CreateBuilder<string>();
        var entries = ReadEntries(input.IniText, warnings);
        if (!entries.Keys.Any(key => key.StartsWith("Monitors/", StringComparison.OrdinalIgnoreCase) ||
            key.StartsWith("Game/", StringComparison.OrdinalIgnoreCase) ||
            key.StartsWith("Hotkeys/", StringComparison.OrdinalIgnoreCase) ||
            key.StartsWith("Preferences/", StringComparison.OrdinalIgnoreCase) ||
            key.StartsWith("Diagnostics/", StringComparison.OrdinalIgnoreCase)))
            return Task.FromResult(new LegacyImportResult(
                new(SettingsStatus.Invalid, null, ["Supply legacy settings in INI format."]), [], [], warnings.ToImmutable()));

        string Read(string key, string fallback = "") => entries.GetValueOrDefault(key, fallback);

        var first = Read("Monitors/First");
        var second = Read("Monitors/Second");
        ImmutableArray<EvidenceBinding> bindings =
            [Binding("m1", first, input.MappingEvidence), Binding("m2", second, input.MappingEvidence)];
        var named = bindings.Where(binding => binding.Evidence.LegacyDeviceName is not null).ToImmutableArray();
        var matches = named.IsEmpty ? [] : resolver.Resolve(named, input.Displays);
        cancellationToken.ThrowIfCancellationRequested();

        var unresolved = ImmutableArray.CreateBuilder<string>();
        var reviewedBindings = ImmutableArray.CreateBuilder<EvidenceBinding>();
        foreach (var binding in bindings)
        {
            var match = matches.SingleOrDefault(candidate => candidate.BindingId == binding.Id);
            var name = binding.Evidence.LegacyDeviceName;
            var label = binding.Id == "m1" ? "First monitor" : "Second monitor";
            if (match?.ResolvedDisplay is { } display &&
                matches.Count(candidate => candidate.ResolvedDisplay == display) == 1)
            {
                var identity = input.Displays.RequireDisplay(display).Identity;
                reviewedBindings.Add(binding with { Evidence = identity with { LegacyDeviceName = name } });
            }
            else
            {
                unresolved.Add(name is null ? $"{label} has no saved device name." :
                    $"{label} ({name}) needs reassignment. {MatchReason(match)}");
                reviewedBindings.Add(match?.Status == MonitorMatchStatus.Resolved
                    ? binding with { Evidence = new() }
                    : binding);
            }
        }

        var unresolvedShortcuts = ImmutableArray.CreateBuilder<string>();
        var shortcuts = new List<ShortcutBinding>();
        ReadShortcut("ArrangeNew", "^!F11", ShortcutAction.ArrangeNew);
        ReadShortcut("ArrangeAll", "^!F12", ShortcutAction.ArrangeAll);
        foreach (var duplicate in shortcuts.GroupBy(binding => (binding.Modifiers, binding.Key))
            .Where(group => group.Count() > 1).ToArray())
        {
            unresolvedShortcuts.Add($"{string.Join(" and ", duplicate.Select(binding => binding.Action))} share a shortcut.");
            shortcuts.RemoveAll(binding => (binding.Modifiers, binding.Key) == duplicate.Key);
        }

        var defaultAction = Read("Preferences/DefaultAction", "all").ToLowerInvariant();
        if (defaultAction is not ("new" or "all"))
            warnings.Add("Unknown default tray action. Review the proposed Arrange all preference.");
        var diagnostics = Read("Diagnostics/Enabled", "0");
        if (diagnostics is not ("0" or "1"))
            warnings.Add("Unknown diagnostics setting. Review the proposed normal diagnostics preference.");

        var layout = new LayoutDefinition("compatibility", ImmutableDictionary<string, double>.Empty,
            [new("m1-left", "m1", new(0, 0, .5, 1)), new("m1-right", "m1", new(.5, 0, .5, 1)),
             new("m2-left", "m2", new(0, 0, .5, 1)), new("m2-right", "m2", new(.5, 0, .5, 1))],
            OverflowPolicy.RepeatAndStack, OverlapPolicy.Allow);
        var settings = new AppSettingsV1(1, layout, reviewedBindings.ToImmutable(),
            new(Read("Game/Executable", "exefile.exe"), Optional(Read("Game/Class", "trinityWindow")),
                Optional(Read("Game/Path"))),
            [.. shortcuts], defaultAction == "new" ? TrayAction.ArrangeNew : TrayAction.ArrangeAll,
            diagnostics == "1" ? DiagnosticPreference.Verbose : DiagnosticPreference.Normal);
        var proposal = string.IsNullOrWhiteSpace(settings.Game.Executable)
            ? new ImportProposal(SettingsStatus.Invalid, null, ["The legacy game executable is blank."])
            : new ImportProposal(SettingsStatus.Valid, settings, []);

        return Task.FromResult(new LegacyImportResult(proposal, unresolved.ToImmutable(),
            unresolvedShortcuts.ToImmutable(), warnings.ToImmutable()));

        void ReadShortcut(string key, string fallback, ShortcutAction action)
        {
            var value = Read($"Hotkeys/{key}", fallback);
            if (value.Length == 0)
                return;
            if (ParseShortcut(value, action) is { } parsed)
                shortcuts.Add(parsed);
            else
                unresolvedShortcuts.Add($"{key} ({value}) needs a new shortcut.");
        }
    }

    private static string MatchReason(MonitorMatchResult? match) => match?.Status switch
    {
        MonitorMatchStatus.Resolved => "Both assignments resolve to the same display.",
        MonitorMatchStatus.Ambiguous => "Multiple displays match.",
        _ => "No display matches."
    };

    private static EvidenceBinding Binding(string id, string name, ImmutableArray<EvidenceBinding> evidence)
    {
        if (name.Length == 0)
            return new(id, new());

        var candidates = evidence.Where(binding =>
            string.Equals(binding.Evidence.LegacyDeviceName, name, StringComparison.OrdinalIgnoreCase))
            .Select(binding => binding.Evidence).Distinct().Take(2).ToArray();
        return new(id, candidates.Length == 1 ? candidates[0] : new(LegacyDeviceName: name));
    }

    private static string? Optional(string value) => value.Length == 0 ? null : value;

    private static ShortcutBinding? ParseShortcut(string value, ShortcutAction action)
    {
        var modifiers = ShortcutModifiers.None;
        var length = 0;
        foreach (var character in value)
        {
            var modifier = character switch
            {
                '^' => ShortcutModifiers.Control,
                '!' => ShortcutModifiers.Alt,
                '+' => ShortcutModifiers.Shift,
                '#' => ShortcutModifiers.Meta,
                _ => ShortcutModifiers.None
            };
            if (modifier == ShortcutModifiers.None)
                break;
            if (modifiers.HasFlag(modifier))
                return null;
            modifiers |= modifier;
            length++;
        }

        var key = value[length..].ToUpperInvariant();
        var alphanumeric = key.Length == 1 && (char.IsAsciiLetter(key[0]) || char.IsAsciiDigit(key[0]));
        var functionKey = key.StartsWith('F') &&
            int.TryParse(key.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var number) &&
            number is >= 1 and <= 24 && key == $"F{number}";
        return alphanumeric || functionKey ? new(action, modifiers, key) : null;
    }

    private static Dictionary<string, string> ReadEntries(string text, ImmutableArray<string>.Builder warnings)
    {
        var entries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var reader = new StringReader(text.TrimStart('\uFEFF'));
        var section = "";
        while (reader.ReadLine() is { } source)
        {
            var line = source.Trim();
            if (line.Length == 0 || line[0] is ';' or '#')
                continue;
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line[1..^1].Trim();
                continue;
            }

            var separator = line.IndexOf('=');
            if (section.Length == 0 || separator <= 0)
                continue;
            var key = $"{section}/{line[..separator].Trim()}";
            var value = line[(separator + 1)..].Trim();
            if (value.Length >= 2 && value[0] is '"' or '\'' && value[^1] == value[0])
                value = value[1..^1];
            if (!entries.TryAdd(key, value))
                warnings.Add($"Duplicate option {key}. Review the first value.");
        }
        return entries;
    }
}

using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EveWindowArranger.Core.Contracts;

public sealed record GameMatch(string Executable, string? WindowClass, string? OptionalPath);
[Flags]
public enum ShortcutModifiers { None = 0, Control = 1, Alt = 2, Shift = 4, Meta = 8 }
public enum ShortcutAction { ArrangeAll, ArrangeNew, Cancel, OpenPanel }
public sealed record ShortcutBinding(ShortcutAction Action, ShortcutModifiers Modifiers, string Key);
public enum TrayAction { OpenPanel, ArrangeAll, ArrangeNew }
public enum DiagnosticPreference { Normal, Verbose }

public sealed record AppSettingsV1(int SchemaVersion, LayoutDefinition Layout, ImmutableArray<MonitorBinding> MonitorBindings,
    GameMatch Game, ImmutableArray<ShortcutBinding> Shortcuts, TrayAction DefaultTrayAction, DiagnosticPreference Diagnostics);

public enum SettingsStatus { Valid, Invalid, UnsupportedSchema, Unavailable }
public sealed record SettingsResult(SettingsStatus Status, AppSettingsV1? Settings, ImmutableArray<string> Issues);
public sealed record LegacyImportInput(string IniText, DisplaySnapshot Displays, ImmutableArray<MonitorBinding> MappingEvidence);
public sealed record LegacyImportResult(SettingsResult Proposal, ImmutableArray<string> UnresolvedBindings,
    ImmutableArray<string> UnresolvedShortcuts, ImmutableArray<string> Warnings);

public static class SettingsJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    public static SettingsResult Read(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("schemaVersion", out var schema) ||
                schema.ValueKind != JsonValueKind.Number || !schema.TryGetInt32(out var version))
                return new(SettingsStatus.Invalid, null, ["A numeric schemaVersion is required."]);
            if (version != 1)
                return new(SettingsStatus.UnsupportedSchema, null, [$"Unsupported schema version {version}."]);

            return Validate(document.RootElement.Deserialize<AppSettingsV1>(Options));
        }
        catch (Exception error) when (error is ArgumentException or JsonException)
        {
            return new(SettingsStatus.Invalid, null, [error.Message]);
        }
    }

    public static string Write(AppSettingsV1 settings)
    {
        var result = Validate(settings);
        if (result.Status != SettingsStatus.Valid)
            throw new ArgumentException(string.Join(" ", result.Issues), nameof(settings));
        return JsonSerializer.Serialize(settings, Options);
    }

    private static SettingsResult Validate(AppSettingsV1? settings)
    {
        if (settings is null)
            return new(SettingsStatus.Invalid, null, ["Settings are required."]);
        if (settings.SchemaVersion != 1)
            return new(SettingsStatus.UnsupportedSchema, null, [$"Unsupported schema version {settings.SchemaVersion}."]);
        if (settings.Layout is null || settings.Game is null || string.IsNullOrWhiteSpace(settings.Game.Executable) ||
            !Enum.IsDefined(settings.DefaultTrayAction) || !Enum.IsDefined(settings.Diagnostics) ||
            settings.MonitorBindings.IsDefault || settings.Shortcuts.IsDefault)
            return new(SettingsStatus.Invalid, null, ["Invalid layout, game match, preference, or collection."]);

        var bindings = new HashSet<string>(StringComparer.Ordinal);
        if (settings.MonitorBindings.Any(binding => binding is null || string.IsNullOrWhiteSpace(binding.Id) ||
                binding.Evidence is null || !bindings.Add(binding.Id)))
            return new(SettingsStatus.Invalid, null, ["Monitor bindings must have unique IDs and evidence."]);

        var missing = settings.Layout.Positions.Select(position => position.BindingId)
            .Where(id => !bindings.Contains(id)).Distinct(StringComparer.Ordinal).ToImmutableArray();
        if (!missing.IsEmpty)
            return new(SettingsStatus.Invalid, null, [.. missing.Select(id => $"Unresolved monitor binding: {id}.")]);

        const ShortcutModifiers supportedModifiers = ShortcutModifiers.Control | ShortcutModifiers.Alt |
            ShortcutModifiers.Shift | ShortcutModifiers.Meta;
        if (settings.Shortcuts.Any(binding => binding is null || !Enum.IsDefined(binding.Action) ||
                (binding.Modifiers & ~supportedModifiers) != 0 || string.IsNullOrWhiteSpace(binding.Key)) ||
            settings.Shortcuts.Select(binding => binding.Action).Distinct().Count() != settings.Shortcuts.Length)
            return new(SettingsStatus.Invalid, null, ["Malformed or duplicate shortcut action."]);

        return new(SettingsStatus.Valid, settings, []);
    }
}

public interface ISettingsStore
{
    Task<SettingsResult> LoadAsync(string storageRoot, CancellationToken cancellationToken);
    Task<SettingsResult> SaveAsync(string storageRoot, AppSettingsV1 settings, CancellationToken cancellationToken);
}

public interface ILegacySettingsImporter
{
    Task<LegacyImportResult> ProposeAsync(LegacyImportInput input, CancellationToken cancellationToken);
}

public enum AppShellRequest { OpenPanel, ArrangeAll, ArrangeNew, Cancel }
public interface IAppShellAdapter : IDisposable
{
    Task<OperationResult<string>> IdentifyAsync(DisplaySnapshot snapshot, CancellationToken cancellationToken);
    Task<OperationResult<string>> ActivateAsync(AppSettingsV1 settings, CancellationToken cancellationToken);
    IDisposable Subscribe(Action<AppShellRequest> onRequest);
}

using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace EveWindowArranger.Core.Contracts;

public static class SettingsJson
{
    public static SettingsResult Read(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count(item => item.NameEquals("schemaVersion")) != 1)
                throw new JsonException("schemaVersion: expected one version.");
            var schema = Field(root, "schemaVersion");
            var version = schema.GetRawText();
            if (schema.ValueKind != JsonValueKind.Number || version.IndexOfAny(['.', 'e', 'E']) >= 0)
                throw new JsonException("schemaVersion: expected an integer.");
            if (version != "2")
                return new(SettingsStatus.UnsupportedSchema, null, [$"Unsupported schema version {version}."]);

            CheckObject(root, "settings", "schemaVersion", "preferences", "monitors");
            var preferences = ReadPreferences(Field(root, "preferences"));
            if (!root.TryGetProperty("monitors", out var entries))
                return new(SettingsStatus.Valid, new(null, preferences), []);
            if (entries.ValueKind != JsonValueKind.Array)
                throw new JsonException("monitors: expected an array or omission.");

            var monitors = ImmutableArray.CreateBuilder<MonitorSettings>();
            var issues = ImmutableArray.CreateBuilder<string>();
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var bounds = new HashSet<DesktopRect>();
            var index = 0;
            foreach (var item in entries.EnumerateArray())
            {
                RejectDuplicateFields(item, $"monitors[{index}]");
                if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("bounds", out var rectangle))
                    RejectDuplicateFields(rectangle, $"monitors[{index}].bounds");
                if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("id", out var id) &&
                    id.ValueKind == JsonValueKind.String && id.GetString() is { } key && !string.IsNullOrWhiteSpace(key) && !keys.Add(key))
                    return new(SettingsStatus.CollectionConflict, null, [$"monitors[{index}].id: duplicate key."]);
                try
                {
                    var savedBounds = ReadBounds(Field(item, "bounds"));
                    if (!bounds.Add(savedBounds))
                        return new(SettingsStatus.CollectionConflict, null, [$"monitors[{index}].bounds: duplicate bounds."]);
                    var binding = new MonitorBinding(Text(item, "id"), savedBounds);
                    CheckObject(item, "record", "id", "bounds", "enabled", "preset", "widthPx", "heightPx", "count", "missingSinceUtc");
                    DateOnly? missing = null;
                    if (item.TryGetProperty("missingSinceUtc", out _))
                    {
                        if (!DateOnly.TryParseExact(Text(item, "missingSinceUtc"), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                            DateTimeStyles.None, out var date))
                            throw new JsonException("missingSinceUtc: expected a calendar date.");
                        missing = date;
                    }
                    monitors.Add(new(binding, Boolean(item, "enabled"), Named<MonitorPreset>(item, "preset"),
                        Positive(item, "widthPx"), Positive(item, "heightPx"), Positive(item, "count", 16), missing));
                }
                catch (JsonException error)
                {
                    issues.Add($"monitors[{index}].{error.Message}");
                }
                index++;
            }
            return new(issues.Count == 0 ? SettingsStatus.Valid : SettingsStatus.RepairRequired,
                new(monitors.ToImmutable(), preferences), issues.ToImmutable());
        }
        catch (Exception error) when (error is JsonException or ArgumentException or InvalidOperationException)
        {
            return new(SettingsStatus.Invalid, null, [error.Message]);
        }
    }

    private static void RejectDuplicateFields(JsonElement item, string path)
    {
        if (item.ValueKind == JsonValueKind.Object && item.EnumerateObject().GroupBy(field => field.Name).Any(group => group.Count() > 1))
            throw new JsonException($"{path}: duplicate fields.");
    }

    private static DesktopRect ReadBounds(JsonElement bounds)
    {
        try
        {
            CheckObject(bounds, "rectangle", "x", "y", "width", "height", "space");
            var rectangle = new DesktopRect(Number(bounds, "x"), Number(bounds, "y"), Number(bounds, "width"),
                Number(bounds, "height"), Named<CoordinateSpace>(bounds, "space"));
            MonitorBinding.ValidateBounds(rectangle);
            return rectangle;
        }
        catch (Exception error) when (error is ArgumentException or JsonException)
        {
            throw new JsonException($"bounds.{error.Message}", error);
        }
    }

    private static AppPreferences ReadPreferences(JsonElement item)
    {
        CheckObject(item, "preferences", "arrangeAll", "arrangeNew", "trayAction", "startWithWindows",
            "detailedLogging", "checkForUpdatesOnStartup");
        var all = ReadChord(Field(item, "arrangeAll"));
        var next = ReadChord(Field(item, "arrangeNew"));
        if (all is not null && all == next)
            throw new JsonException("preferences: shortcuts must be distinct.");
        return new(all, next, Named<TrayAction>(item, "trayAction"), Boolean(item, "startWithWindows"), Boolean(item, "detailedLogging"))
        {
            CheckForUpdatesOnStartup = item.TryGetProperty("checkForUpdatesOnStartup", out _) &&
                Boolean(item, "checkForUpdatesOnStartup")
        };
    }

    private static ShortcutChord? ReadChord(JsonElement item)
    {
        if (item.ValueKind == JsonValueKind.Null)
            return null;
        CheckObject(item, "shortcut", "modifiers", "key");
        var modifiers = Field(item, "modifiers");
        if (modifiers.ValueKind != JsonValueKind.Array)
            throw new JsonException("modifiers: expected an array.");
        var flags = ShortcutModifiers.None;
        foreach (var value in modifiers.EnumerateArray())
        {
            var modifier = (value.ValueKind == JsonValueKind.String ? value.GetString() : null) switch
            {
                "Control" => ShortcutModifiers.Control,
                "Alt" => ShortcutModifiers.Alt,
                "Shift" => ShortcutModifiers.Shift,
                _ => throw new JsonException("modifiers: unsupported modifier.")
            };
            if (flags.HasFlag(modifier))
                throw new JsonException("modifiers: duplicate modifier.");
            flags |= modifier;
        }
        return new(flags, Text(item, "key"));
    }

    private static void CheckObject(JsonElement item, string name, params string[] allowed)
    {
        if (item.ValueKind != JsonValueKind.Object)
            throw new JsonException($"{name}: expected an object.");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in item.EnumerateObject())
            if (!allowed.Contains(field.Name) || !seen.Add(field.Name))
                throw new JsonException($"{name}.{field.Name}: unexpected or duplicate field.");
    }

    private static JsonElement Field(JsonElement item, string name) =>
        item.ValueKind == JsonValueKind.Object && item.TryGetProperty(name, out var value)
            ? value : throw new JsonException($"{name}: required.");

    private static string Text(JsonElement item, string name) =>
        Field(item, name) is { ValueKind: JsonValueKind.String } value && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()! : throw new JsonException($"{name}: expected nonblank text.");

    private static T Named<T>(JsonElement item, string name) where T : struct, Enum =>
        Text(item, name) is var text && Enum.TryParse<T>(text, out var result) && Enum.GetName(result) == text
            ? result : throw new JsonException($"{name}: unsupported value.");

    private static bool Boolean(JsonElement item, string name) => Field(item, name).ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => throw new JsonException($"{name}: expected a boolean.")
    };

    private static double Number(JsonElement item, string name) =>
        Field(item, name) is { ValueKind: JsonValueKind.Number } value && value.TryGetDouble(out var number) && double.IsFinite(number)
            ? number : throw new JsonException($"{name}: expected a finite number.");

    private static int Integer(JsonElement item, string name) =>
        Field(item, name) is { ValueKind: JsonValueKind.Number } value && value.TryGetInt32(out var number)
            ? number : throw new JsonException($"{name}: expected an integer.");

    private static int Positive(JsonElement item, string name, int maximum = int.MaxValue) =>
        Integer(item, name) is var value && value > 0 && value <= maximum
            ? value : throw new JsonException($"{name}: expected 1 to {maximum}.");

    public static string Write(AppSettingsV2 settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var preferences = settings.Preferences;
        ArgumentNullException.ThrowIfNull(preferences);
        if (!Enum.IsDefined(preferences.TrayAction) || preferences.ArrangeAll is not null && preferences.ArrangeAll == preferences.ArrangeNew)
            throw new ArgumentException("Invalid tray action or conflicting shortcuts.");

        var root = new JsonObject { ["schemaVersion"] = 2 };
        if (settings.Monitors is { } monitors)
        {
            MonitorSettings.ValidateCollection(monitors);
            var array = new JsonArray();
            foreach (var item in monitors)
            {
                var bounds = item.Binding.Bounds;
                var entry = new JsonObject
                {
                    ["id"] = item.Binding.Id, ["enabled"] = item.Enabled, ["preset"] = item.Preset.ToString(),
                    ["bounds"] = new JsonObject
                    {
                        ["x"] = bounds.X, ["y"] = bounds.Y, ["width"] = bounds.Width, ["height"] = bounds.Height,
                        ["space"] = bounds.Space.ToString()
                    },
                    ["widthPx"] = item.WidthPx, ["heightPx"] = item.HeightPx, ["count"] = item.Count
                };
                if (item.MissingSinceUtc is { } date)
                    entry["missingSinceUtc"] = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                array.Add(entry);
            }
            root["monitors"] = array;
        }
        root["preferences"] = new JsonObject
        {
            ["arrangeAll"] = WriteChord(preferences.ArrangeAll), ["arrangeNew"] = WriteChord(preferences.ArrangeNew),
            ["trayAction"] = preferences.TrayAction.ToString(), ["startWithWindows"] = preferences.StartWithWindows,
            ["detailedLogging"] = preferences.DetailedLogging
        };
        // Preserve the original schema-2 representation unless the user opts in.
        if (preferences.CheckForUpdatesOnStartup) root["preferences"]!["checkForUpdatesOnStartup"] = true;
        return root.ToJsonString();
    }

    private static JsonObject? WriteChord(ShortcutChord? chord)
    {
        if (chord is null)
            return null;
        var modifiers = new JsonArray();
        foreach (var modifier in new[] { ShortcutModifiers.Control, ShortcutModifiers.Alt, ShortcutModifiers.Shift })
            if (chord.Modifiers.HasFlag(modifier))
                modifiers.Add(modifier.ToString());
        return new JsonObject { ["modifiers"] = modifiers, ["key"] = chord.Key };
    }
}

using System.Collections.Immutable;
using System.Globalization;

namespace EveWindowArranger.Core.Contracts;

public sealed record GameMatch(string Executable, string? WindowClass, string? OptionalPath);
[Flags]
public enum ShortcutModifiers { None = 0, Control = 1, Alt = 2, Shift = 4, Meta = 8 }
public enum ShortcutAction { ArrangeAll, ArrangeNew, Cancel, OpenPanel }
public sealed record ShortcutBinding(ShortcutAction Action, ShortcutModifiers Modifiers, string Key);
public enum TrayAction { OpenPanel, ArrangeAll, ArrangeNew }
public enum DiagnosticPreference { Normal, Verbose }

public sealed record AppSettingsV1(int SchemaVersion, LayoutDefinition Layout, ImmutableArray<EvidenceBinding> MonitorBindings,
    GameMatch Game, ImmutableArray<ShortcutBinding> Shortcuts, TrayAction DefaultTrayAction, DiagnosticPreference Diagnostics);

public enum SettingsStatus { Valid, Absent, RepairRequired, Invalid, UnsupportedSchema, Unavailable }
public sealed record SettingsResult(SettingsStatus Status, AppSettingsV2? Settings, ImmutableArray<string> Issues);
public sealed record ImportProposal(SettingsStatus Status, AppSettingsV1? Settings, ImmutableArray<string> Issues);
public sealed record LegacyImportInput(string IniText, DisplaySnapshot Displays, ImmutableArray<EvidenceBinding> MappingEvidence);
public sealed record LegacyImportResult(ImportProposal Proposal, ImmutableArray<string> UnresolvedBindings,
    ImmutableArray<string> UnresolvedShortcuts, ImmutableArray<string> Warnings);

public enum MonitorPreset
{
    Full = 1, HalvesUpDown, HalvesLeftRight, Corners, HorizontalTiles, VerticalTiles, DiagonalTiles, HalvesTiledLeftRight
}

public sealed record MonitorSettings(MonitorBinding Binding, bool Enabled, MonitorPreset Preset,
    int WidthPx, int HeightPx, int Count = 4, DateOnly? MissingSinceUtc = null)
{
    internal static void ValidateCollection(ImmutableArray<MonitorSettings> monitors)
    {
        if (monitors.IsDefault || monitors.Any(item => item is null || !Enum.IsDefined(item.Preset) ||
            item.WidthPx <= 0 || item.HeightPx <= 0 || item.Count is < 1 or > 16))
            throw new ArgumentException("Invalid monitor settings.");
        MonitorBinding.ValidateCollection(monitors.Select(item => item.Binding));
    }
}

public sealed record ShortcutChord
{
    public ShortcutChord(ShortcutModifiers modifiers, string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        const ShortcutModifiers controlOrAlt = ShortcutModifiers.Control | ShortcutModifiers.Alt;
        if ((modifiers & ~(controlOrAlt | ShortcutModifiers.Shift)) != 0)
            throw new ArgumentException("Unsupported shortcut modifiers.", nameof(modifiers));
        Key = key.ToUpperInvariant();
        Modifiers = modifiers;
        var function = Key.StartsWith('F') && int.TryParse(Key.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var number) &&
            number is >= 1 and <= 24 && Key == "F" + number.ToString(CultureInfo.InvariantCulture);
        var navigation = Key is "LEFT" or "RIGHT" or "UP" or "DOWN" or "HOME" or "END" or
            "PAGEUP" or "PAGEDOWN" or "INSERT" or "DELETE" or "BACKSPACE" or "TAB" or "ENTER";
        var typing = Key == "SPACE" || Key.Length == 1 && Key[0] is >= '!' and <= '~';
        if (!function && !(navigation && modifiers != ShortcutModifiers.None) && !(typing && (modifiers & controlOrAlt) != 0))
            throw new ArgumentException("Invalid shortcut key or missing modifier.", nameof(key));
    }

    public ShortcutModifiers Modifiers { get; }
    public string Key { get; }
}

public sealed record AppPreferences(ShortcutChord? ArrangeAll, ShortcutChord? ArrangeNew,
    TrayAction TrayAction, bool StartWithWindows, bool DetailedLogging)
{
    private const ShortcutModifiers DefaultModifiers = ShortcutModifiers.Control | ShortcutModifiers.Alt;
    public static AppPreferences Default { get; } = new(new(DefaultModifiers, "A"), new(DefaultModifiers, "N"),
        TrayAction.ArrangeAll, false, false);
}

public sealed record AppSettingsV2(ImmutableArray<MonitorSettings>? Monitors, AppPreferences Preferences)
{
    public static AppSettingsV2 Default { get; } = new(null, AppPreferences.Default);
}

public interface ISettingsStore
{
    Task<SettingsResult> LoadAsync(string storageRoot, CancellationToken cancellationToken);
    Task<SettingsResult> SaveAsync(string storageRoot, AppSettingsV2 settings, CancellationToken cancellationToken);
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

using System.Text.Json.Nodes;
using EveWindowArranger.Core.Configuration;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.TestSupport;
using Xunit;

namespace EveWindowArranger.Core.Tests.Configuration;

public sealed class SettingsTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Environment.GetEnvironmentVariable("EVE_FOUNDATION_TEST_ROOT") ?? Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly JsonSettingsStore _store = new();

    [Fact]
    public void UserDataLivesOutsideTheInstallationDirectory()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        Assert.Equal(Path.Combine(local, "AnchorUp-EVE-Data"), JsonSettingsStore.DefaultRoot);
    }

    private const string Example = """
        {
          "schemaVersion":2,
          "monitors":[
            {"id":"A","enabled":true,"preset":"HalvesLeftRight",
             "bounds":{"x":-1920,"y":0,"width":1920,"height":1080,"space":"WindowsPhysicalPixels"},
             "widthPx":1040,"heightPx":1040,"count":4},
            {"id":"C","enabled":true,"preset":"DiagonalTiles",
             "bounds":{"x":0,"y":0,"width":1600,"height":900,"space":"WindowsPhysicalPixels"},
             "widthPx":1280,"heightPx":739,"count":4,"missingSinceUtc":"2026-01-01"}
          ],
          "preferences":{"arrangeAll":{"modifiers":["Control","Alt"],"key":"A"},"arrangeNew":null,
            "trayAction":"ArrangeAll","startWithWindows":false,"detailedLogging":false}
        }
        """;

    [Fact]
    public void StartupUpdateChecksRequireExplicitConsent()
    {
        var original = SettingsJson.Read(Example).Settings!;
        Assert.False(original.Preferences.CheckForUpdatesOnStartup);
        var enabled = original with { Preferences = original.Preferences with { CheckForUpdatesOnStartup = true } };
        var json = SettingsJson.Write(enabled);
        Assert.True(SettingsJson.Read(json).Settings!.Preferences.CheckForUpdatesOnStartup);
        Assert.Null(SettingsJson.Read(json.Replace("\"checkForUpdatesOnStartup\":true",
            "\"checkForUpdatesOnStartup\":1")).Settings);
        Assert.DoesNotContain("checkForUpdatesOnStartup", SettingsJson.Write(original));
    }

    [Fact]
    public void PreservesOrderedIntentAndExplicitlyClearedShortcuts()
    {
        var result = SettingsJson.Read(Example);
        Assert.Equal(SettingsStatus.Valid, result.Status);
        var settings = Assert.IsType<AppSettingsV2>(result.Settings);
        Assert.Equal(AppPreferences.Default with { ArrangeNew = null }, settings.Preferences);
        Assert.Equal(new DateOnly(2026, 1, 1), settings.Monitors!.Value[1].MissingSinceUtc);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(Example), JsonNode.Parse(SettingsJson.Write(settings))));
        var disabled = settings with { Monitors = [.. settings.Monitors.Value.Select(item => item with { Enabled = false })] };
        var entries = SettingsJson.Read(SettingsJson.Write(disabled)).Settings!.Monitors!.Value;
        Assert.Equal(["A", "C"], entries.Select(item => item.Binding.Id));
        Assert.All(entries, item => Assert.False(item.Enabled));
        var empty = settings with { Monitors = [] };
        Assert.Empty(SettingsJson.Read(SettingsJson.Write(empty)).Settings!.Monitors!.Value);
        var invalid = settings with { Monitors = [entries[0] with { Count = 17 }] };
        Assert.Throws<ArgumentException>(() => SettingsJson.Write(invalid));
    }

    [Theory]
    [InlineData("bounds")]
    [InlineData("bounds.x")]
    [InlineData("count")]
    [InlineData("enabled")]
    [InlineData("preset")]
    public void ReportsEntryPathWithoutDiscardingOtherData(string field)
    {
        var document = JsonNode.Parse(Example)!;
        var first = document["monitors"]![0]!;
        if (field == "bounds.x") first["bounds"]!.AsObject().Remove("x");
        else if (field == "count") first[field] = 17;
        else if (field == "preset") first[field] = "1";
        else first.AsObject().Remove(field);
        var result = SettingsJson.Read(document.ToJsonString());
        Assert.Equal(SettingsStatus.RepairRequired, result.Status);
        Assert.StartsWith($"monitors[0].{field}", Assert.Single(result.Issues));
        Assert.Equal("C", Assert.Single(result.Settings!.Monitors!.Value).Binding.Id);
        Assert.Equal(AppPreferences.Default with { ArrangeNew = null }, result.Settings.Preferences);
    }

    [Fact]
    public async Task ScriptedStoreRejectsInvalidDraftsWithoutPublishing()
    {
        var store = new ScriptedSettings(_root);
        var token = TestContext.Current.CancellationToken;
        Assert.Equal(SettingsStatus.Absent, (await store.LoadAsync(_root, token)).Status);
        Assert.Equal(SettingsStatus.Valid, (await store.SaveAsync(_root, AppSettingsV2.Default, token)).Status);
        var conflict = AppPreferences.Default with { ArrangeNew = AppPreferences.Default.ArrangeAll };
        Assert.Equal(SettingsStatus.Invalid, (await store.SaveAsync(_root, new([], conflict), token)).Status);
        Assert.Equal(AppSettingsV2.Default, (await store.LoadAsync(_root, token)).Settings);
    }

    [Theory]
    [InlineData("{", SettingsStatus.Invalid)]
    [InlineData("""{"schemaVersion":1}""", SettingsStatus.UnsupportedSchema)]
    [InlineData(Example, SettingsStatus.RepairRequired)]
    public async Task ScriptedStoreProtectsNoncommittablePayloads(string json, SettingsStatus status)
    {
        var store = new ScriptedSettings(_root, json.Replace("1040", "0"));
        var token = TestContext.Current.CancellationToken;
        Assert.Equal(status, (await store.SaveAsync(_root, AppSettingsV2.Default, token)).Status);
        var result = await store.LoadAsync(_root, token);
        Assert.Equal(status, result.Status);
        if (status == SettingsStatus.RepairRequired)
            Assert.Equal("C", Assert.Single(result.Settings!.Monitors!.Value).Binding.Id);
    }

    [Fact]
    public async Task RepairOfAllEntriesPersistsExplicitEmptyList()
    {
        var document = JsonNode.Parse(Example)!;
        foreach (var item in document["monitors"]!.AsArray())
            item!.AsObject().Remove("bounds");
        Directory.CreateDirectory(_root);
        var path = Path.Combine(_root, JsonSettingsStore.FileName);
        var json = document.ToJsonString();
        await File.WriteAllTextAsync(path, json, TestContext.Current.CancellationToken);
        var result = await Load();
        Assert.Equal(SettingsStatus.Valid, result.Status);
        Assert.Single(result.Issues);
        Assert.Empty(result.Settings!.Monitors!.Value);
        Assert.Empty((await Load()).Settings!.Monitors!.Value);
        Assert.Equal(json, File.ReadAllText(Assert.Single(Directory.GetFiles(Preserved))));
    }

    [Fact]
    public async Task InaccessibleFileIsNotAnAbsentConfiguration()
    {
        Directory.CreateDirectory(Path.Combine(_root, JsonSettingsStore.FileName));
        Assert.Equal(SettingsStatus.Unavailable, (await Load()).Status);
        Assert.Equal(SettingsStatus.Unavailable, (await Save(AppSettingsV2.Default)).Status);
    }

    [Theory]
    [InlineData("2147483648", SettingsStatus.UnsupportedSchema)]
    [InlineData("2.0", SettingsStatus.Invalid)]
    [InlineData("2e0", SettingsStatus.Invalid)]
    public void ClassifiesVersionBeforeReadingPayload(string version, SettingsStatus expected)
    {
        var result = SettingsJson.Read($$"""{"schemaVersion":{{version}},"monitors":false}""");
        Assert.Equal(expected, result.Status);
        Assert.Null(result.Settings);
    }

    [Fact]
    public void AmbiguousCoordinatesAndBrokenUnicodeCannotProduceRepairCandidates()
    {
        Assert.Equal(SettingsStatus.Invalid, SettingsJson.Read(Example.Replace("-1920", """0,"x":-1920""")).Status);
        Assert.Equal(SettingsStatus.Invalid, SettingsJson.Read(Example.Replace("DiagonalTiles", @"\uD800")).Status);
    }

    [Theory]
    [InlineData("id")]
    [InlineData("bounds")]
    public void CollectionConflictsDoNotChooseAWinner(string field)
    {
        var document = JsonNode.Parse(Example)!;
        var entries = document["monitors"]!;
        entries[1]![field] = entries[0]![field]!.DeepClone();
        Assert.Equal(SettingsStatus.CollectionConflict, SettingsJson.Read(document.ToJsonString()).Status);
        entries[0]!.AsObject().Remove(field == "id" ? "bounds" : "id");
        Assert.Equal(SettingsStatus.CollectionConflict, SettingsJson.Read(document.ToJsonString()).Status);
        document["monitors"] = null;
        Assert.Equal(SettingsStatus.Invalid, SettingsJson.Read(document.ToJsonString()).Status);
    }

    [Fact]
    public void RoundTripsEveryPresetWithBothShortcutsCleared()
    {
        var monitor = SettingsJson.Read(Example).Settings!.Monitors!.Value[0];
        var preferences = AppPreferences.Default with { ArrangeAll = null, ArrangeNew = null };
        foreach (var preset in Enum.GetValues<MonitorPreset>())
        {
            var expected = monitor with { Preset = preset };
            var result = SettingsJson.Read(SettingsJson.Write(new([expected], preferences)));
            Assert.Equal(SettingsStatus.Valid, result.Status);
            Assert.Equal(expected, Assert.Single(result.Settings!.Monitors!.Value));
            Assert.Equal(preferences, result.Settings.Preferences);
        }
        Assert.Throws<ArgumentException>(() => SettingsJson.Write(new(default(System.Collections.Immutable.ImmutableArray<MonitorSettings>), preferences)));
    }

    [Theory]
    [InlineData("widthPx", "0")]
    [InlineData("heightPx", "-1")]
    [InlineData("count", "0")]
    [InlineData("missingSinceUtc", "null")]
    [InlineData("missingSinceUtc", "\"2026-02-30\"")]
    [InlineData("unexpected", "true")]
    public void InvalidEntryDoesNotRemoveItsNeighbor(string field, string value)
    {
        var document = JsonNode.Parse(Example)!;
        document["monitors"]![0]![field] = JsonNode.Parse(value);
        var result = SettingsJson.Read(document.ToJsonString());
        Assert.Equal(SettingsStatus.RepairRequired, result.Status);
        Assert.Contains(field, Assert.Single(result.Issues));
        Assert.Equal("C", Assert.Single(result.Settings!.Monitors!.Value).Binding.Id);
    }

    [Fact]
    public void BoundsKeepFractionalMacPointsButRejectFractionalPixelsAndEmptyExtents()
    {
        var document = JsonNode.Parse(Example)!;
        var entries = document["monitors"]!.AsArray();
        var bounds = entries[0]!["bounds"]!;
        bounds["x"] = -0.5;
        Assert.Equal(SettingsStatus.RepairRequired, SettingsJson.Read(document.ToJsonString()).Status);
        bounds["space"] = "MacDesktopPoints";
        var settings = SettingsJson.Read(document.ToJsonString()).Settings!;
        Assert.Equal(-0.5, SettingsJson.Read(SettingsJson.Write(settings)).Settings!.Monitors!.Value[0].Binding.Bounds.X);
        bounds["width"] = 0;
        Assert.Equal(SettingsStatus.RepairRequired, SettingsJson.Read(document.ToJsonString()).Status);
        entries.Clear();
        entries.Add((JsonNode?)null);
        var result = SettingsJson.Read(document.ToJsonString());
        Assert.Equal(SettingsStatus.RepairRequired, result.Status);
        Assert.Empty(result.Settings!.Monitors!.Value);
    }

    [Fact]
    public void ModifiersAreStrictAndWrittenInCanonicalOrder()
    {
        var document = JsonNode.Parse(Example)!;
        var chord = document["preferences"]!["arrangeAll"]!;
        foreach (var invalid in new[] { "Control", "Meta", "control" })
        {
            chord["modifiers"] = new JsonArray("Control", invalid);
            Assert.Equal(SettingsStatus.Invalid, SettingsJson.Read(document.ToJsonString()).Status);
        }
        chord["modifiers"] = new JsonArray("Alt", "Control");
        var json = SettingsJson.Write(SettingsJson.Read(document.ToJsonString()).Settings!);
        Assert.Contains("""["Control","Alt"]""", json);
    }

    [Fact]
    public void ValidatesShortcutRulesBeforeRegistration()
    {
        var document = JsonNode.Parse(Example)!;
        var preferences = document["preferences"]!;
        preferences["arrangeNew"] = JsonNode.Parse("""{"modifiers":["Alt","Control"],"key":"a"}""");
        Assert.Equal(SettingsStatus.Invalid, SettingsJson.Read(document.ToJsonString()).Status);
        preferences.AsObject().Remove("arrangeNew");
        Assert.Equal(SettingsStatus.Invalid, SettingsJson.Read(document.ToJsonString()).Status);
        Assert.Equal("F13", new ShortcutChord(ShortcutModifiers.None, "f13").Key);
        Assert.Equal("LEFT", new ShortcutChord(ShortcutModifiers.Shift, "Left").Key);
        Assert.Equal("SPACE", new ShortcutChord(ShortcutModifiers.Control, "Space").Key);
        Assert.Throws<ArgumentException>(() => new ShortcutChord(ShortcutModifiers.None, "Left"));
        Assert.Throws<ArgumentException>(() => new ShortcutChord(ShortcutModifiers.Shift, "Space"));
        Assert.Equal("A", new ShortcutChord(ShortcutModifiers.Control | ShortcutModifiers.Shift, "a").Key);
        Assert.Throws<ArgumentException>(() => new ShortcutChord(ShortcutModifiers.None, "F25"));
        Assert.Throws<ArgumentException>(() => new ShortcutChord(ShortcutModifiers.None, "A"));
        Assert.Throws<ArgumentException>(() => new ShortcutChord(ShortcutModifiers.Shift, "A"));
    }

    [Fact]
    public async Task WritesAndReplacesOnlyInTheSuppliedDirectory()
    {
        Assert.Equal(SettingsStatus.Absent, (await Load()).Status);
        Assert.Equal(SettingsStatus.Valid, (await Save(AppSettingsV2.Default)).Status);
        Assert.Equal(AppSettingsV2.Default, (await Load()).Settings);

        var replacement = new AppSettingsV2([], AppPreferences.Default with { DetailedLogging = true });
        Assert.Equal(SettingsStatus.Valid, (await Save(replacement)).Status);
        Assert.True((await Load()).Settings!.Preferences.DetailedLogging);
        Assert.Equal(2, Directory.GetFiles(_root).Length);
    }

    [Fact]
    public async Task InvalidUtf8CannotBeOverwritten()
    {
        Directory.CreateDirectory(_root);
        var path = Path.Combine(_root, JsonSettingsStore.FileName);
        byte[] bytes = [0xc3, 0x28];
        await File.WriteAllBytesAsync(path, bytes, TestContext.Current.CancellationToken);
        Assert.Equal(SettingsStatus.Invalid, (await Load()).Status);
        Assert.Equal(SettingsStatus.Invalid, (await Save(AppSettingsV2.Default)).Status);
        Assert.Equal(bytes, await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("", SettingsStatus.Invalid)]
    [InlineData("{malformed", SettingsStatus.Invalid)]
    [InlineData("""{"schemaVersion":1,"monitors":false}""", SettingsStatus.UnsupportedSchema)]
    [InlineData("""{"schemaVersion":3,"monitors":null}""", SettingsStatus.UnsupportedSchema)]
    [InlineData("""{"schemaVersion":2}""", SettingsStatus.Invalid)]
    public async Task ReportsInvalidFilesWithoutChangingThem(string json, SettingsStatus expected)
    {
        Directory.CreateDirectory(_root);
        var path = Path.Combine(_root, JsonSettingsStore.FileName);
        await File.WriteAllTextAsync(path, json, TestContext.Current.CancellationToken);
        Assert.Equal(expected, (await Load()).Status);
        Assert.Equal(json, await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));

        Assert.Equal(expected, (await Save(AppSettingsV2.Default)).Status);
        Assert.Equal(json, await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task InvalidSaveLeavesThePreviousFileIntact()
    {
        await Save(AppSettingsV2.Default);
        var invalid = new AppSettingsV2(null, AppPreferences.Default with { ArrangeNew = AppPreferences.Default.ArrangeAll });
        Assert.Equal(SettingsStatus.Invalid, (await Save(invalid)).Status);
        Assert.Equal(AppSettingsV2.Default, (await Load()).Settings);
    }

    [Fact]
    public async Task ReplacementFailureLeavesThePreviousFileIntactAndCleansUp()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Exercises Windows sharing rules for replacement.");
        await Save(AppSettingsV2.Default);
        var path = Path.Combine(_root, JsonSettingsStore.FileName);
        using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var replacement = new AppSettingsV2([], AppPreferences.Default with { DetailedLogging = true });
            Assert.Equal(SettingsStatus.Unavailable, (await Save(replacement)).Status);
        }

        Assert.Equal(AppSettingsV2.Default, (await Load()).Settings);
        Assert.Equal(2, Directory.GetFiles(_root).Length);
    }

    private string Primary => Path.Combine(_root, JsonSettingsStore.FileName);
    private string Backup => Primary + ".bak";
    private string Preserved => Path.Combine(_root, "preserved");
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RotationKeepsOnlyTheOutgoingValidDocument()
    {
        var original = SettingsJson.Read(Example).Settings!;
        Assert.Equal(SettingsStatus.Valid, (await Save(original)).Status);
        Assert.Equal(File.ReadAllBytes(Primary), File.ReadAllBytes(Backup));
        Assert.Equal(SettingsJson.Write(original), SettingsJson.Write((await Load()).Settings!));

        var disabled = original with { Monitors = [.. original.Monitors!.Value.Select(m => m with { Enabled = false })] };
        await Save(disabled);
        Assert.Equal(SettingsJson.Write(original), File.ReadAllText(Backup));
        Assert.All((await Load()).Settings!.Monitors!.Value, m => Assert.False(m.Enabled));
        await Save(disabled with { Monitors = [] });
        Assert.Equal(SettingsJson.Write(disabled), File.ReadAllText(Backup));
        Assert.Empty((await Load()).Settings!.Monitors!.Value);
        Assert.Equal(2, Directory.GetFiles(_root).Length);
    }

    [Fact]
    public async Task ResetsPersistOnlyTheirOwnScope()
    {
        var original = SettingsJson.Read(Example).Settings!;
        await Save(original);
        await Save(original.ResetApplicationSettings());
        var appReset = (await Load()).Settings!;
        Assert.Equal(AppPreferences.Default, appReset.Preferences);
        Assert.Equal(original.Monitors!.Value.ToArray(), appReset.Monitors!.Value.ToArray());

        await Save(original.ResetMonitorLayouts());
        var layoutReset = (await Load()).Settings!;
        Assert.Null(layoutReset.Monitors);
        Assert.Equal(original.Preferences, layoutReset.Preferences);
        Assert.DoesNotContain("monitors", File.ReadAllText(Primary));
    }

    [Fact]
    public async Task RepairKeepsDisconnectedDisabledRecordAndPreferencesInsteadOfBackup()
    {
        await Save(AppSettingsV2.Default);
        var document = JsonNode.Parse(Example)!;
        document["monitors"]![0]!["count"] = 17;
        document["monitors"]![1]!["enabled"] = false;
        var original = document.ToJsonString();
        File.WriteAllText(Primary, original);
        Assert.Equal(SettingsStatus.RepairRequired, (await Save(AppSettingsV2.Default)).Status);
        Assert.Equal(original, File.ReadAllText(Primary));
        var result = await Load();
        Assert.Equal(SettingsStatus.Valid, result.Status);
        Assert.Single(result.Issues);
        var retained = Assert.Single(result.Settings!.Monitors!.Value);
        Assert.False(retained.Enabled);
        Assert.Equal(new DateOnly(2026, 1, 1), retained.MissingSinceUtc);
        Assert.Null(result.Settings.Preferences.ArrangeNew);
        Assert.Equal(original, File.ReadAllText(Assert.Single(Directory.GetFiles(Preserved))));
        Assert.Equal(SettingsJson.Write(AppSettingsV2.Default), File.ReadAllText(Backup));
        var reloaded = await Load();
        Assert.Empty(reloaded.Issues);
        Assert.Equal(retained, Assert.Single(reloaded.Settings!.Monitors!.Value));
    }

    [Fact]
    public async Task CorruptionRestoresExactBackupOnce()
    {
        await Save(AppSettingsV2.Default);
        File.WriteAllText(Backup, Example);
        File.WriteAllBytes(Primary, [0xc3, 0x28]);
        var recovered = await Load();
        Assert.Equal(SettingsStatus.Valid, recovered.Status);
        Assert.Single(recovered.Issues);
        Assert.Equal(Example, File.ReadAllText(Primary));
        Assert.Equal(Example, File.ReadAllText(Backup));
        Assert.Empty((await Load()).Issues);
    }

    [Theory]
    [InlineData("{", SettingsStatus.Invalid)]
    [InlineData("""{"schemaVersion":9,"monitors":false}""", SettingsStatus.UnsupportedSchema)]
    public async Task ConfirmedResetPreservesOriginalAndRejectsStaleConfirmation(string bad, SettingsStatus status)
    {
        await Save(AppSettingsV2.Default);
        if (status == SettingsStatus.Invalid) File.WriteAllText(Backup, "{");
        File.WriteAllText(Primary, bad);
        var prompt = await Load();
        Assert.Equal(status, prompt.Status);
        Assert.True(prompt.CanConfirmReset);
        Assert.Equal(bad, File.ReadAllText(Primary));
        Assert.False(Directory.Exists(Preserved));

        File.WriteAllText(Primary, bad + " ");
        var stale = await _store.ConfirmResetAsync(_root, prompt, Token);
        Assert.Equal(SettingsStatus.Unavailable, stale.Status);
        Assert.Equal(bad + " ", File.ReadAllText(Primary));

        var reset = await _store.ConfirmResetAsync(_root, await Load(), Token);
        Assert.Equal(SettingsStatus.Valid, reset.Status);
        Assert.Equal(bad + " ", File.ReadAllText(Assert.Single(Directory.GetFiles(Preserved))));
        Assert.Equal(AppSettingsV2.Default, (await Load()).Settings);
        Assert.Equal(File.ReadAllBytes(Primary), File.ReadAllBytes(Backup));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PreservationFailureBlocksRepairAndConfirmedReset(bool repair)
    {
        await Save(AppSettingsV2.Default);
        var bad = repair ? Example.Replace("1040", "0") : """{"schemaVersion":1}""";
        File.WriteAllText(Primary, bad);
        File.WriteAllText(Preserved, "block directory creation");
        var result = await Load();
        if (!repair) result = await _store.ConfirmResetAsync(_root, result, Token);
        Assert.Equal(SettingsStatus.Unavailable, result.Status);
        Assert.Equal(bad, File.ReadAllText(Primary));
        Assert.Equal(SettingsJson.Write(AppSettingsV2.Default), File.ReadAllText(Backup));
    }

    [Fact]
    public async Task ConflictDoesNotRestoreBackupOrOfferDestructiveReset()
    {
        await Save(AppSettingsV2.Default);
        var conflict = Example.Replace("\"C\"", "\"A\"");
        File.WriteAllText(Primary, conflict);
        var result = await Load();
        Assert.Equal(SettingsStatus.CollectionConflict, result.Status);
        Assert.False(result.CanConfirmReset);
        Assert.Equal(SettingsStatus.CollectionConflict, (await Save(AppSettingsV2.Default)).Status);
        Assert.Equal(conflict, File.ReadAllText(Primary));
    }

    [Fact]
    public async Task UnreadableBackupBlocksRecoveryWithoutReset()
    {
        Directory.CreateDirectory(Backup);
        File.WriteAllText(Primary, "{");
        var result = await Load();
        Assert.Equal(SettingsStatus.Unavailable, result.Status);
        Assert.False(result.CanConfirmReset);
        Assert.Equal("{", File.ReadAllText(Primary));
    }

    [Fact]
    public async Task FailedBackupCreationDoesNotPublishOrLeaveTemporaryFiles()
    {
        Directory.CreateDirectory(Backup);
        Assert.Equal(SettingsStatus.Unavailable, (await Save(AppSettingsV2.Default)).Status);
        Assert.Empty(Directory.GetFiles(_root));
    }

    private Task<SettingsResult> Load() => _store.LoadAsync(_root, TestContext.Current.CancellationToken);
    private Task<SettingsResult> Save(AppSettingsV2 settings) =>
        _store.SaveAsync(_root, settings, TestContext.Current.CancellationToken);

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }
}

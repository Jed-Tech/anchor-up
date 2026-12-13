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
    public async Task DamagedLastEntryStaysExplicitAndCannotBeAutoSaved()
    {
        var document = JsonNode.Parse(Example)!;
        foreach (var item in document["monitors"]!.AsArray())
            item!.AsObject().Remove("bounds");
        Directory.CreateDirectory(_root);
        var path = Path.Combine(_root, JsonSettingsStore.FileName);
        var json = document.ToJsonString();
        await File.WriteAllTextAsync(path, json, TestContext.Current.CancellationToken);
        var result = await Load();
        Assert.Equal(SettingsStatus.RepairRequired, result.Status);
        Assert.Equal(2, result.Issues.Length);
        Assert.Empty(result.Settings!.Monitors!.Value);
        Assert.Equal(SettingsStatus.RepairRequired, (await Save(result.Settings)).Status);
        Assert.Equal(json, await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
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
        Assert.Equal(SettingsStatus.Invalid, SettingsJson.Read(document.ToJsonString()).Status);
        entries[0]!.AsObject().Remove(field == "id" ? "bounds" : "id");
        Assert.Equal(SettingsStatus.Invalid, SettingsJson.Read(document.ToJsonString()).Status);
        document["monitors"] = null;
        Assert.Equal(SettingsStatus.Invalid, SettingsJson.Read(document.ToJsonString()).Status);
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
        Assert.Single(Directory.GetFiles(_root));
    }

    [Theory]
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
        Assert.Single(Directory.GetFiles(_root));
    }

    [Fact]
    public async Task ImportRetainsFiltersAndPreferencesAndRequiresAnExplicitWrite()
    {
        const string ini = """
            ; Legacy settings
            [Monitors]
            FIRST=\\.\DISPLAY8
            Second=\\.\DISPLAY9
            [Game]
            Executable=exefile.exe
            Class=trinityWindow
            Path="C:\Fixture Client\exefile.exe"
            [Hotkeys]
            ArrangeNew=
            ArrangeAll=+^F9
            [Preferences]
            DefaultAction=new
            [Diagnostics]
            Enabled=1
            """;
        var displays = new ScriptedDisplays(Scenarios.S01,
            [new("m1", MonitorMatchStatus.Resolved, [Scenarios.Left]), new("m2", MonitorMatchStatus.Resolved, [Scenarios.Right])]);
        var result = await new LegacyIniImporter(displays).ProposeAsync(new(ini, Scenarios.S01, []),
            TestContext.Current.CancellationToken);
        var proposal = Assert.IsType<AppSettingsV1>(result.Proposal.Settings);

        Assert.Equal(1, displays.Resolutions);
        Assert.Empty(result.UnresolvedBindings);
        Assert.Empty(result.UnresolvedShortcuts);
        Assert.Empty(result.Warnings);
        Assert.Equal(@"\\.\DISPLAY8", proposal.MonitorBindings[0].Evidence.LegacyDeviceName);
        Assert.Equal(new GameMatch("exefile.exe", "trinityWindow", @"C:\Fixture Client\exefile.exe"), proposal.Game);
        Assert.Equal(new(ShortcutAction.ArrangeAll, ShortcutModifiers.Control | ShortcutModifiers.Shift, "F9"),
            Assert.Single(proposal.Shortcuts));
        Assert.Equal(TrayAction.ArrangeNew, proposal.DefaultTrayAction);
        Assert.Equal(DiagnosticPreference.Verbose, proposal.Diagnostics);
        Assert.Equal(["m1-left", "m1-right", "m2-left", "m2-right"], proposal.Layout.Positions.Select(item => item.Id));
        Assert.False(Directory.Exists(_root));
    }

    [Fact]
    public async Task ImportSurfacesMissingAmbiguousAndUnsupportedEntries()
    {
        const string ini = """
            [Monitors]
            First=\\.\DISPLAY3
            Second=\\.\DISPLAY4
            [Hotkeys]
            ArrangeNew=~^!F11 up
            ArrangeAll=
            [Game]
            Path=
            """;
        var displays = new ScriptedDisplays(Scenarios.S01,
            [new("m1", MonitorMatchStatus.Ambiguous, [Scenarios.Left, Scenarios.Right]), Scenarios.S06Missing]);
        var result = await new LegacyIniImporter(displays).ProposeAsync(new(ini, Scenarios.S01,
            [new("old-slot", new(Serial: "retained", LegacyDeviceName: @"\\.\display3"))]),
            TestContext.Current.CancellationToken);

        Assert.Collection(result.UnresolvedBindings, issue => Assert.Contains("Multiple", issue),
            issue => Assert.Contains("No display", issue));
        Assert.Contains("~^!F11 up", Assert.Single(result.UnresolvedShortcuts));
        Assert.Empty(result.Proposal.Settings!.Shortcuts);
        Assert.Null(result.Proposal.Settings.Game.OptionalPath);
        Assert.Equal("retained", result.Proposal.Settings.MonitorBindings[0].Evidence.Serial);
        Assert.Equal(@"\\.\DISPLAY4", result.Proposal.Settings.MonitorBindings[1].Evidence.LegacyDeviceName);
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

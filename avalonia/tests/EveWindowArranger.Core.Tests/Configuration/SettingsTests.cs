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
    public async Task WritesAndReplacesOnlyInTheSuppliedDirectory()
    {
        Assert.Equal(SettingsStatus.Unavailable, (await Load()).Status);
        Assert.Equal(SettingsStatus.Valid, (await Save(Scenarios.S09)).Status);
        Assert.Equal(SettingsJson.Write(Scenarios.S09), SettingsJson.Write((await Load()).Settings!));

        var replacement = Scenarios.S09 with { Diagnostics = DiagnosticPreference.Verbose };
        Assert.Equal(SettingsStatus.Valid, (await Save(replacement)).Status);
        Assert.Equal(DiagnosticPreference.Verbose, (await Load()).Settings!.Diagnostics);
        Assert.Single(Directory.GetFiles(_root));
    }

    [Theory]
    [InlineData("{malformed", SettingsStatus.Invalid)]
    [InlineData("""{"schemaVersion":2}""", SettingsStatus.UnsupportedSchema)]
    public async Task ReportsInvalidFilesWithoutChangingThem(string json, SettingsStatus expected)
    {
        Directory.CreateDirectory(_root);
        var path = Path.Combine(_root, JsonSettingsStore.FileName);
        await File.WriteAllTextAsync(path, json, TestContext.Current.CancellationToken);
        Assert.Equal(expected, (await Load()).Status);
        Assert.Equal(json, await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));

        Assert.Equal(SettingsStatus.Valid, (await Save(Scenarios.S09)).Status);
        Assert.Equal(SettingsStatus.Valid, (await Load()).Status);
    }

    [Fact]
    public async Task InvalidSaveLeavesThePreviousFileIntact()
    {
        await Save(Scenarios.S09);
        var invalid = Scenarios.S09 with { MonitorBindings = [] };
        Assert.Equal(SettingsStatus.Invalid, (await Save(invalid)).Status);
        Assert.Equal(SettingsJson.Write(Scenarios.S09), SettingsJson.Write((await Load()).Settings!));
    }

    [Fact]
    public async Task ReplacementFailureLeavesThePreviousFileIntactAndCleansUp()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Exercises Windows sharing rules for replacement.");
        await Save(Scenarios.S09);
        var path = Path.Combine(_root, JsonSettingsStore.FileName);
        using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var replacement = Scenarios.S09 with { Diagnostics = DiagnosticPreference.Verbose };
            Assert.Equal(SettingsStatus.Unavailable, (await Save(replacement)).Status);
        }

        Assert.Equal(SettingsJson.Write(Scenarios.S09), SettingsJson.Write((await Load()).Settings!));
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
        Assert.Equal(SettingsStatus.Valid, (await Save(proposal)).Status);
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
    private Task<SettingsResult> Save(AppSettingsV1 settings) =>
        _store.SaveAsync(_root, settings, TestContext.Current.CancellationToken);

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }
}

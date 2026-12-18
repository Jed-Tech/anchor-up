using Avalonia.Headless.XUnit;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Desktop.ViewModels;
using EveWindowArranger.TestSupport;
using EveWindowArranger.Windows.Displays;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Desktop.Tests.Workflows;

public sealed class MonitorOverviewTests
{
    private static readonly DateOnly Today = new(2026, 12, 18);
    private static readonly MonitorSettings A = new(new("A", S01.Displays[0].Bounds), true, MonitorPreset.Full, 1200, 900);
    private static readonly MonitorSettings B = new(new("B", new(-1920, 0, 1920, 1080, Pixels)), true, MonitorPreset.Corners, 1200, 900);
    private static readonly MonitorSettings C = new(new("C", S01.Displays[1].Bounds), true, MonitorPreset.DiagonalTiles, 1100, 750, 7);

    [Fact]
    public void ConnectedRanksIgnoreMissingSlotsAndKeepDisabledValues()
    {
        var overview = new MonitorOverview(S01, [A, B, C], Today);
        Assert.Equal([1, 2], overview.Tiles.Select(t => t.Rank));
        Assert.Equal(7, overview.Tiles[1].Outlines.Length);
        var reordered = overview.ChangeOrder(overview.Tiles[1], 1);
        Assert.Equal(["C", "B", "A"], reordered.Select(m => m.Binding.Id));
        var after = new MonitorOverview(S01, reordered, Today);
        var disabled = after.ChangeOrder(after.Tiles[1], 0);
        Assert.Equal(C with { Enabled = false }, disabled[0]);
        var enable = new MonitorOverview(S01, disabled, Today);
        Assert.Equal(C, enable.ChangeOrder(enable.Tiles[1], 1)[0]);
    }

    [Fact]
    public void UnknownDisplaysAreOffAndExplicitEmptyStaysEmpty()
    {
        var empty = new MonitorOverview(S01, [], Today);
        Assert.Empty(empty.DatedRecords);
        Assert.All(empty.Tiles, t => Assert.Equal(0, t.Rank));
        var first = Assert.Single(empty.ChangeOrder(empty.Tiles[1], 1));
        Assert.Equal(C.Binding.Bounds, first.Binding.Bounds);
        Assert.Equal(MonitorPreset.HalvesLeftRight, first.Preset);
        Assert.NotEqual(Right.Value, first.Binding.Id);
        var customized = new MonitorOverview(S01, [first], Today);
        Assert.Equal(0, customized.Tiles[0].Rank);
        Assert.Single(customized.DatedRecords);
    }

    [Fact]
    public void AmbiguousOrUnavailableSurfacesCannotTriggerDateWrites()
    {
        var b = A.Binding.Bounds;
        var clone = new DisplayDescriptor(new("clone"), new(), b, b, new(1920, 1080), 1, false);
        var unavailable = new DisplayDescriptor(Left, new(), b, b, new(1920, 1080), 1, true,
            unavailableReason: SurfaceUnavailableReason.UncertainMapping);
        foreach (var snapshot in new[] { new DisplaySnapshot(2, [S01.Displays[0], clone]), new DisplaySnapshot(3, [unavailable]) })
        {
            var model = new MonitorOverview(snapshot, [A with { Enabled = false }, B], Today);
            Assert.NotNull(model.Problem);
            Assert.False(model.DatesChanged);
            Assert.Null(model.Forget(new([B], false)));
        }
    }

    [AvaloniaFact]
    public async Task MissingDatesAreTransitionOnlyAndConfirmationRechecksTheClock()
    {
        var clock = new Clock();
        var displays = new ScriptedDisplays(S06, []);
        var store = new ScriptedSettings(Root, SettingsJson.Write(new([C with { Enabled = false }], AppPreferences.Default)));
        var engine = new ScriptedEngine(S08Completed);
        using var model = Create(displays, store, engine, clock);
        await model.StartOverviewAsync();
        Assert.Equal(Today, Assert.Single(model.Overview!.Missing).MissingSinceUtc);
        Assert.Equal(1, store.Saves);
        clock.Day = Today.AddDays(179);
        await model.ReconcileAsync();
        Assert.Empty(model.Overview.Old);
        clock.Day = Today.AddDays(180);
        await model.ReconcileAsync();
        var request = new ForgetRequest(model.Overview.Old, true);
        Assert.Single(request.Records);
        clock.Day = Today.AddDays(179);
        await model.ConfirmForgetAsync(request);
        Assert.Equal(1, store.Saves);
        Assert.Single(model.Draft.Monitors!.Value);
        displays.Publish(new(3, S01.Displays));
        Assert.Null(Assert.Single(model.Draft.Monitors!.Value).MissingSinceUtc);
        Assert.Equal(2, store.Saves);
        await model.ConfirmForgetAsync(request);
        Assert.Equal(2, store.Saves);
        displays.Publish(new(4, S06.Displays));
        await model.ConfirmForgetAsync(new(model.Overview.Missing, false));
        Assert.Empty(model.Draft.Monitors!.Value);
        Assert.Equal(4, store.Saves);
        Assert.Equal(0, engine.Starts);
    }

    [AvaloniaFact]
    public async Task BulkCleanupOnlyRemovesConfirmedEligibleRecords()
    {
        var store = new ScriptedSettings(Root, SettingsJson.Write(new([A,
            B with { MissingSinceUtc = Today.AddDays(-180) },
            C with { MissingSinceUtc = Today.AddDays(-179) }], S09.Preferences)));
        var engine = new ScriptedEngine(S08Completed);
        using var model = Create(new(S06, []), store, engine, new());
        await model.StartOverviewAsync();
        await model.ConfirmForgetAsync(new(model.Overview!.Old, true));
        Assert.Equal(["A", "C"], model.Draft.Monitors!.Value.Select(m => m.Binding.Id));
        Assert.Equal(S09.Preferences, model.Draft.Preferences);
        Assert.Equal(1, store.Saves);
        Assert.Equal(0, engine.Starts);
    }

    [AvaloniaFact]
    public async Task OrderIsDurableBeforePublishingAndReadFailureNeverDatesRecords()
    {
        var displays = new ScriptedDisplays(S01, []);
        var engine = new ScriptedEngine(S08Completed);
        var store = new ScriptedSettings(Root);
        using var model = Create(displays, store, engine, new());
        await model.StartOverviewAsync();
        Assert.Equal(0, store.Saves);
        Assert.Null(model.Draft.Monitors);
        await model.ChangeOrderAsync(model.Overview!.Tiles[0], 0);
        Assert.Equal(1, store.Saves);
        Assert.Equal([0, 1], model.Overview.Tiles.Select(t => t.Rank));
        await model.ChangeOrderAsync(model.Overview.Tiles[1], 0);
        Assert.Equal(0, model.Overview.EnabledCount);
        Assert.False(model.ArrangeAllCommand.CanExecute(null));
        displays.ReadLimit = displays.Reads;
        await model.ChangeOrderAsync(model.Overview.Tiles[0], 1);
        Assert.Null(model.Overview);
        Assert.Equal(2, store.Saves);
        Assert.Equal(0, engine.Starts);
    }

    [AvaloniaFact]
    public async Task FailedWriteRestoresRankAndDoesNotPublishDefaults()
    {
        var engine = new ScriptedEngine(S08Completed);
        using var model = Create(new(S01, []), new RejectWrites(), engine, new());
        await model.StartOverviewAsync();
        await model.ChangeOrderAsync(model.Overview!.Tiles[1], 1);
        Assert.Equal([1, 2], model.Overview.Tiles.Select(t => t.Rank));
        Assert.Null(model.Draft.Monitors);
        Assert.Contains("denied", model.OverviewMessage);
        Assert.Equal(0, engine.Starts);
    }

    [AvaloniaFact]
    public async Task ChangedSavedRecordsInvalidateAnOpenForgetPrompt()
    {
        var store = new ScriptedSettings(Root, SettingsJson.Write(new([A, B], AppPreferences.Default)));
        var engine = new ScriptedEngine(S08Completed);
        using var model = Create(new(S01, []), store, engine, new());
        await model.StartOverviewAsync();
        var prompt = new ForgetRequest(model.Overview!.Missing, false);
        var different = B with { Count = 9, MissingSinceUtc = Today };
        await store.SaveAsync(Root, new([A, different], AppPreferences.Default), TestContext.Current.CancellationToken);
        await model.ConfirmForgetAsync(prompt);
        Assert.Equal(different, Assert.Single(model.Overview.Missing));
        Assert.Contains("changed", model.OverviewMessage);
        Assert.Equal(2, store.Saves);
        Assert.Equal(0, engine.Starts);
    }

    [AvaloniaFact]
    public async Task StorageFailuresNeverFallBackToAdaptiveOrder()
    {
        var store = new ScriptedSettings(Root, """{"schemaVersion":3}""");
        using var model = Create(new(S01, []), store, new(S08Completed), new());
        await model.StartOverviewAsync();
        Assert.Null(model.Overview);
        Assert.False(model.ArrangeAllCommand.CanExecute(null));
        Assert.False(model.CanEditOverview);
        Assert.Equal(0, store.Saves);
    }

    private static readonly string Root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private static WorkflowViewModel Create(ScriptedDisplays source, ISettingsStore store, ScriptedEngine engine, Clock clock) =>
        new(AppSettingsV2.Default, new(Compatibility, []), source.Current, [], source, new WindowsMonitorBindingResolver(),
            null, _ => [], engine, store, Root, new ScriptedShell()) { Clock = clock };

    private sealed class Clock : TimeProvider
    {
        public DateOnly Day { get; set; } = Today;
        public override DateTimeOffset GetUtcNow() => new(Day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
    }

    private sealed class RejectWrites : ISettingsStore
    {
        public Task<SettingsResult> LoadAsync(string root, CancellationToken token) =>
            Task.FromResult(new SettingsResult(SettingsStatus.Absent, null, []));
        public Task<SettingsResult> SaveAsync(string root, AppSettingsV2 settings, CancellationToken token) =>
            Task.FromResult(new SettingsResult(SettingsStatus.Unavailable, null, ["denied"]));
    }
}

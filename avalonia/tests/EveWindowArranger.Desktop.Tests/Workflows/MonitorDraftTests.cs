using Avalonia.Headless.XUnit;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;
using EveWindowArranger.Desktop.ViewModels;
using EveWindowArranger.TestSupport;
using EveWindowArranger.Windows.Displays;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Desktop.Tests.Workflows;

public sealed class MonitorDraftTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private static readonly MonitorSettings LeftRecord = new(new("left", S01.Displays[0].Bounds), true,
        MonitorPreset.HalvesLeftRight, 1210, 915, 7);
    private static readonly MonitorSettings RightRecord = new(new("right", S01.Displays[1].Bounds), false,
        MonitorPreset.DiagonalTiles, 1220, 818, 5);

    private static WorkflowViewModel Create(ScriptedDisplays displays, ISettingsStore store, ScriptedEngine engine) =>
        new(AppSettingsV2.Default, new(Compatibility, []), displays.Current, [], displays, new WindowsMonitorBindingResolver(),
            null, _ => [], engine, store, Root, new ScriptedShell());

    [Theory]
    [InlineData(MonitorPreset.Full, 1)]
    [InlineData(MonitorPreset.HalvesLeftRight, 2)]
    [InlineData(MonitorPreset.HalvesUpDown, 2)]
    [InlineData(MonitorPreset.Corners, 4)]
    [InlineData(MonitorPreset.HorizontalTiles, 16)]
    [InlineData(MonitorPreset.VerticalTiles, 16)]
    [InlineData(MonitorPreset.DiagonalTiles, 16)]
    [InlineData(MonitorPreset.HalvesTiledLeftRight, 32)]
    public void AllPresetsPreviewProjectedPhysicalFramesEvenOnDisabledDisplays(MonitorPreset preset, int total)
    {
        var overview = new MonitorOverview(S01, [RightRecord], new(2026, 12, 18));
        var draft = new MonitorDraft(overview.Tiles[1], S01);
        draft.SelectPreset(preset);
        draft.ResetSize();
        var before = draft.Value;
        draft.SetCount(100);
        Assert.Equal(before.WidthPx, draft.Value.WidthPx);
        Assert.Equal(before.HeightPx, draft.Value.HeightPx);
        Assert.Equal(total, draft.Outlines.Length);
        Assert.False(draft.Value.Enabled);
        var matches = new WindowsMonitorBindingResolver().ResolveSaved([RightRecord.Binding], S01);
        var selected = MonitorSelection.Select(S01, [draft.Value with { Enabled = true }], matches);
        Assert.Equal(LayoutProjection.Preview(selected).Outlines.ToArray(), draft.Outlines.ToArray());
        draft.SetCount(0);
        Assert.Equal(draft.Tiled ? 1 : RightRecord.Count, draft.Value.Count);
    }

    [AvaloniaFact]
    public async Task AdaptiveDraftNeverLeaksIntoCommandsAndCancelDoesNotMaterializeDefaults()
    {
        var store = new ScriptedSettings(Root);
        var engine = new ScriptedEngine(S08Completed);
        using var model = Create(new(S01, []), store, engine);
        await model.StartOverviewAsync();
        var entry = model.Draft;
        model.EditMonitor(model.Overview!.Tiles[0]);
        var editor = model.Editor!;
        Assert.False(editor.Dirty);
        editor.SelectPreset(MonitorPreset.HalvesTiledLeftRight);
        editor.SetCount(16);
        editor.SetPixels(false, 500);
        editor.SelectPreset(MonitorPreset.HorizontalTiles);
        Assert.Equal(500, editor.Value.HeightPx);
        Assert.Equal(1536, editor.Value.WidthPx);
        editor.SetPixels(true, 1501);
        editor.SelectPreset(MonitorPreset.HorizontalTiles);
        Assert.Equal(1501, editor.Value.WidthPx);
        editor.SelectPreset(MonitorPreset.Full);
        editor.ResetSize();
        Assert.Equal(1501, editor.Value.WidthPx);
        Assert.Equal(500, editor.Value.HeightPx);
        Assert.Equal(16, editor.Value.Count);
        editor.SelectPreset(MonitorPreset.Corners);
        Assert.Equal(1040, editor.Value.WidthPx);
        Assert.Equal(739, editor.Value.HeightPx);
        Assert.True(editor.Dirty);
        Assert.Equal(0, engine.Starts);
        await model.ArrangeAllCommand.ExecuteAsync(null);
        Assert.Null(Assert.IsType<MonitorIntent>(engine.LastRequest!.Intent).Monitors);
        model.CancelEditor();
        Assert.Same(entry, model.Draft);
        Assert.Null(model.Editor);
        Assert.Equal(0, store.Saves);
        Assert.Empty(engine.Resets);
    }

    [AvaloniaFact]
    public async Task FailedAndPendingWritesDoNotChangePlacementOrResetSession()
    {
        var settings = new AppSettingsV2([RightRecord, LeftRecord], S09.Preferences);
        var store = new DelayedStore(settings);
        var engine = new ScriptedEngine(S08Completed);
        using var model = Create(new(S01, []), store, engine);
        await model.StartOverviewAsync();
        model.EditMonitor(model.Overview!.Tiles[0]);
        var draft = model.Editor!;
        draft.SetPixels(true, 1223);
        var failed = model.SaveEditorAsync();
        Assert.False(failed.IsCompleted);
        Assert.False(model.CanSaveEditor);
        Assert.Same(settings, model.Draft);
        Assert.Empty(engine.Resets);
        store.Complete(false);
        Assert.False(await failed);
        Assert.Same(draft, model.Editor);
        Assert.Equal(1223, draft.Value.WidthPx);
        Assert.Contains("disk full", draft.Error);
        Assert.True(model.CanSaveEditor);
        Assert.Empty(engine.Resets);
        var retry = model.SaveEditorAsync();
        Assert.Same(settings, model.Draft);
        Assert.Empty(engine.Resets);
        store.Complete(true);
        Assert.True(await retry);
        Assert.Null(model.Editor);
        Assert.Equal(RightRecord, model.Draft.Monitors!.Value[0]);
        Assert.Equal(LeftRecord with { WidthPx = 1223 }, model.Draft.Monitors.Value[1]);
        Assert.Equal(S09.Preferences, model.Draft.Preferences);
        var reset = Assert.Single(engine.Resets);
        Assert.Equal(ResetScope.Local, reset.Scope);
        Assert.Equal("left", Assert.Single(reset.Bindings));
        Assert.Equal(0, engine.Starts);
    }

    [AvaloniaFact]
    public async Task SavingAnOffMonitorKeepsItsSlotAndLeavesAssignmentsAlone()
    {
        var store = new DelayedStore(new([RightRecord, LeftRecord], S09.Preferences));
        var engine = new ScriptedEngine(S08Completed);
        using var model = Create(new(S01, []), store, engine);
        await model.StartOverviewAsync();
        model.EditMonitor(model.Overview!.Tiles[1]);
        model.Editor!.SetCount(12);
        var save = model.SaveEditorAsync();
        store.Complete(true);
        Assert.True(await save);
        Assert.Equal(RightRecord with { Count = 12 }, model.Draft.Monitors!.Value[0]);
        Assert.Equal(LeftRecord, model.Draft.Monitors.Value[1]);
        Assert.Equal(ResetScope.None, Assert.Single(engine.Resets).Scope);
    }

    [AvaloniaFact]
    public async Task AdaptiveSavePreservesOtherDefaultsAndCapacityChangesResetGlobally()
    {
        var store = new ScriptedSettings(Root);
        var engine = new ScriptedEngine(S08Completed);
        using var model = Create(new(S01, []), store, engine);
        await model.StartOverviewAsync();
        model.EditMonitor(model.Overview!.Tiles[1]);
        model.Editor!.SelectPreset(MonitorPreset.VerticalTiles);
        Assert.True(await model.SaveEditorAsync());
        Assert.Equal(2, model.Draft.Monitors!.Value.Length);
        Assert.Equal(MonitorPreset.HalvesLeftRight, model.Draft.Monitors.Value[0].Preset);
        Assert.Equal(MonitorPreset.VerticalTiles, model.Draft.Monitors.Value[1].Preset);
        model.EditMonitor(model.Overview.Tiles[1]);
        model.Editor!.SetCount(8);
        Assert.True(await model.SaveEditorAsync());
        Assert.Equal(2, engine.Resets.Count);
        Assert.All(engine.Resets, reset => Assert.Equal(ResetScope.Global, reset.Scope));
        Assert.Equal(8, (await store.LoadAsync(Root, TestContext.Current.CancellationToken)).Settings!.Monitors!.Value[1].Count);
    }

    [AvaloniaFact]
    public async Task DisconnectFreezesDraftAndOnlyUniqueExactReturnUnlocks()
    {
        var store = new ScriptedSettings(Root);
        var displays = new ScriptedDisplays(S01, []);
        var engine = new ScriptedEngine(S08Completed);
        using var model = Create(displays, store, engine);
        await model.StartOverviewAsync();
        model.EditMonitor(model.Overview!.Tiles[1]);
        var editor = model.Editor!;
        editor.SelectPreset(MonitorPreset.DiagonalTiles);
        var frozen = editor.Outlines;
        var edited = editor.Value;
        displays.Publish(S06);
        Assert.False(editor.Connected);
        editor.SetCount(16);
        editor.SetPixels(true, 700);
        editor.SelectPreset(MonitorPreset.Corners);
        editor.ResetSize();
        Assert.Same(edited, editor.Value);
        Assert.Equal(frozen, editor.Outlines);
        Assert.False(await model.SaveEditorAsync());
        var original = S01.Displays[1];
        DisplayDescriptor Replacement(DesktopRect b) => new(new("replacement"), new(), b, b, original.ActivePixels, 1, false, number: 2);
        displays.Publish(new(3, [S01.Displays[0], Replacement(new(1921, 0, 1920, 1080, Pixels))]));
        Assert.False(model.CanSaveEditor);
        displays.Publish(new(4, [Replacement(new(1920, 0, 1920, 1080, CoordinateSpace.MacDesktopPoints))]));
        Assert.False(model.CanSaveEditor);
        displays.Publish(new(5, [original, Replacement(original.Bounds)]));
        Assert.False(model.CanSaveEditor);
        Assert.Equal(2, editor.Number);
        displays.Publish(new(6, [Replacement(original.Bounds)]));
        Assert.Equal(1, editor.Number);
        Assert.True(model.CanSaveEditor);
        Assert.Same(edited, editor.Value);
        Assert.Equal(0, store.Saves);
        Assert.Equal(0, engine.Starts);
        displays.Publish(new(7, S06.Displays));
        model.CancelEditor();
        Assert.Null(model.Editor);
        Assert.Null(model.Draft.Monitors);
    }

    [AvaloniaFact]
    public async Task DisconnectDuringSaveCancelsPendingPublication()
    {
        var store = new DelayedStore(AppSettingsV2.Default);
        var displays = new ScriptedDisplays(S01, []);
        var engine = new ScriptedEngine(S08Completed);
        using var model = Create(displays, store, engine);
        await model.StartOverviewAsync();
        model.EditMonitor(model.Overview!.Tiles[1]);
        model.Editor!.SelectPreset(MonitorPreset.Full);
        var save = model.SaveEditorAsync();
        displays.Publish(S06);
        Assert.False(await save);
        Assert.False(model.CanSaveEditor);
        Assert.True(model.Editor.Dirty);
        Assert.Null(model.Draft.Monitors);
        Assert.Empty(engine.Resets);
    }

    private sealed class DelayedStore(AppSettingsV2 initial) : ISettingsStore
    {
        private TaskCompletionSource<bool> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task<SettingsResult> LoadAsync(string root, CancellationToken token) =>
            Task.FromResult(new SettingsResult(SettingsStatus.Valid, initial, []));

        public void Complete(bool success)
        {
            var pending = _result;
            _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
            pending.SetResult(success);
        }

        public async Task<SettingsResult> SaveAsync(string root, AppSettingsV2 settings, CancellationToken token) =>
            await _result.Task.WaitAsync(token) ? new(SettingsStatus.Valid, settings, []) :
                new(SettingsStatus.Unavailable, null, ["disk full"]);
    }
}

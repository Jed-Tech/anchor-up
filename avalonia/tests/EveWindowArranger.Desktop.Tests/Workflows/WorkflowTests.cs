using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EveWindowArranger.Core.Arrangement;
using EveWindowArranger.Core.Configuration;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;
using EveWindowArranger.Desktop.Platform;
using EveWindowArranger.Desktop.ViewModels;
using EveWindowArranger.Desktop.Views;
using EveWindowArranger.TestSupport;
using EveWindowArranger.Windows.Displays;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Desktop.Tests.Workflows;

public sealed class WorkflowTests
{
    [AvaloniaFact]
    public async Task LoggingOnlySaveDoesNotResetUnloadedTrayOrShortcutPreferences()
    {
        using var fixture = new Fixture(S08Completed);
        var store = new JsonSettingsStore();
        var token = TestContext.Current.CancellationToken;
        var preferences = AppPreferences.Default with { ArrangeAll = null, ArrangeNew = null };
        Assert.Equal(SettingsStatus.Valid, (await store.SaveAsync(fixture.Root, new([], preferences), token)).Status);
        fixture.Model.DetailedLogging = true;
        await fixture.Model.SaveSettingsCommand.ExecuteAsync(null);
        var saved = (await store.LoadAsync(fixture.Root, token)).Settings!;
        Assert.Empty(saved.Monitors!.Value);
        Assert.Equal(preferences with { DetailedLogging = true }, saved.Preferences);
    }

    [AvaloniaFact]
    public async Task PanelSavePreservesMonitorIntentAndUneditedPreferences()
    {
        using var fixture = new Fixture(S08Completed);
        var token = TestContext.Current.CancellationToken;
        var store = new JsonSettingsStore();
        var monitor = new MonitorSettings(new("saved", S01.Displays[0].Bounds), false, MonitorPreset.Corners, 1040, 739);
        var preferences = AppPreferences.Default with { ArrangeNew = null, StartWithWindows = true };
        Assert.Equal(SettingsStatus.Valid, (await store.SaveAsync(fixture.Root, new([monitor], preferences), token)).Status);
        fixture.Model.DefaultTrayAction = TrayAction.ArrangeNew;
        fixture.Model.DetailedLogging = true;
        await fixture.Model.SaveSettingsCommand.ExecuteAsync(null);
        Assert.Equal("Settings saved.", fixture.Model.SettingsFeedback);
        var saved = (await store.LoadAsync(fixture.Root, token)).Settings!;
        Assert.Equal(monitor, Assert.Single(saved.Monitors!.Value));
        Assert.Equal(preferences with { TrayAction = TrayAction.ArrangeNew, DetailedLogging = true }, saved.Preferences);
        Assert.Equal(0, fixture.Engine.Starts);
    }

    [AvaloniaFact]
    public async Task SaveAfterExternalDeletePreservesLoadedExplicitMonitorsAndMergedBaseline()
    {
        using var fixture = new Fixture(S08Completed);
        var token = TestContext.Current.CancellationToken;
        var store = new JsonSettingsStore();
        var path = Path.Combine(fixture.Root, JsonSettingsStore.FileName);
        var monitor = new MonitorSettings(new("saved", S01.Displays[0].Bounds), true, MonitorPreset.Corners, 1040, 739);
        var preferences = AppPreferences.Default with { ArrangeNew = null, TrayAction = TrayAction.ArrangeAll, StartWithWindows = true };
        Assert.Equal(SettingsStatus.Valid, (await store.SaveAsync(fixture.Root, new([monitor], preferences), token)).Status);

        fixture.Model.DetailedLogging = true;
        await fixture.Model.SaveSettingsCommand.ExecuteAsync(null);
        await fixture.Model.SaveSettingsCommand.ExecuteAsync(null);
        var merged = (await store.LoadAsync(fixture.Root, token)).Settings!;
        Assert.Equal(monitor, Assert.Single(merged.Monitors!.Value));
        Assert.Equal(preferences with { DetailedLogging = true }, merged.Preferences);

        File.Delete(path);
        await fixture.Model.SaveSettingsCommand.ExecuteAsync(null);
        Assert.Equal("Settings saved.", fixture.Model.SettingsFeedback);
        var recreated = (await store.LoadAsync(fixture.Root, token)).Settings!;
        Assert.Equal(monitor, Assert.Single(recreated.Monitors!.Value));
        Assert.Equal(preferences with { DetailedLogging = true }, recreated.Preferences);

        Assert.Equal(SettingsStatus.Valid, (await store.SaveAsync(fixture.Root, new([], preferences), token)).Status);
        await fixture.Model.LoadSettingsCommand.ExecuteAsync(null);
        File.Delete(path);
        await fixture.Model.SaveSettingsCommand.ExecuteAsync(null);
        var explicitEmpty = (await store.LoadAsync(fixture.Root, token)).Settings!;
        Assert.NotNull(explicitEmpty.Monitors);
        Assert.Empty(explicitEmpty.Monitors.Value);
    }

    [AvaloniaFact]
    public async Task RepairReportsOnceAndLeavesArrangementIdle()
    {
        using var fixture = new Fixture(S08Completed);
        Directory.CreateDirectory(fixture.Root);
        var json = """{"monitors":[null],""" + SettingsJson.Write(AppSettingsV2.Default)[1..];
        await File.WriteAllTextAsync(Path.Combine(fixture.Root, JsonSettingsStore.FileName), json,
            TestContext.Current.CancellationToken);
        await fixture.Model.LoadSettingsCommand.ExecuteAsync(null);
        Assert.Contains("Removed 1", fixture.Model.SettingsFeedback);
        Assert.Empty(fixture.Model.Draft.Monitors!.Value);
        await fixture.Model.LoadSettingsCommand.ExecuteAsync(null);
        Assert.Equal("Settings loaded.", fixture.Model.SettingsFeedback);
        Assert.Equal(0, fixture.Engine.Starts);
    }

    [AvaloniaTheory]
    [InlineData(SettingsStatus.Invalid)]
    [InlineData(SettingsStatus.UnsupportedSchema)]
    [InlineData(SettingsStatus.Unavailable)]
    public async Task ProtectedSettingsLeaveFileAndDraftUntouched(SettingsStatus expected)
    {
        using var fixture = new Fixture(S08Completed);
        var token = TestContext.Current.CancellationToken;
        var path = Path.Combine(fixture.Root, JsonSettingsStore.FileName);
        Directory.CreateDirectory(fixture.Root);
        var json = expected switch
        {
            SettingsStatus.UnsupportedSchema => """{"schemaVersion":1}""",
            SettingsStatus.Invalid => "{",
            _ => null
        };
        if (json is null) Directory.CreateDirectory(path);
        else await File.WriteAllTextAsync(path, json, token);
        fixture.Model.DefaultTrayAction = TrayAction.ArrangeNew;
        var draft = fixture.Model.Draft;
        await fixture.Model.LoadSettingsCommand.ExecuteAsync(null);
        Assert.StartsWith(expected.ToString(), fixture.Model.SettingsFeedback);
        Assert.Same(draft, fixture.Model.Draft);
        await fixture.Model.SaveSettingsCommand.ExecuteAsync(null);
        Assert.StartsWith(expected.ToString(), fixture.Model.SettingsFeedback);
        Assert.Same(draft, fixture.Model.Draft);
        Assert.Equal(0, fixture.Engine.Starts);
        if (json is null) Assert.True(Directory.Exists(path));
        else Assert.Equal(json, await File.ReadAllTextAsync(path, token));
    }

    [AvaloniaFact]
    public void SelectionOrderingKeyboardIdentifyAndSettingsEditsLeaveArrangementIdle()
    {
        using var fixture = new Fixture(S08Completed);
        var window = fixture.Window;
        var display = Find<ComboBox>(window, "DisplaySelection");
        Assert.Equal("Display", AutomationProperties.GetName(display));
        display.SelectedIndex = 1;
        Assert.Equal(Right, fixture.Model.SelectedDisplay!.Display.Id);

        var presets = Find<ComboBox>(window, "PresetSelection");
        presets.SelectedIndex = 1;
        Assert.Equal("fixture-order", fixture.Model.Recipe.Layout.PresetId);
        Click(window, Find<Button>(window, "MoveLater"));
        Assert.Equal("m1-left", fixture.Model.Recipe.Layout.Positions[1].Id);
        var summary = Find<SelectableTextBlock>(window, "PreviewSummary");
        Assert.Contains("Overlap", summary.Text);
        Assert.Contains("1. second-position", summary.Text);
        Assert.Contains("1040 × 739 px", summary.Text);
        Assert.Contains("work area", summary.Text);
        Assert.True(summary.Focus());
        Assert.Same(summary, window.FocusManager!.GetFocusedElement());

        var identify = Find<Button>(window, "IdentifyDisplays");
        Assert.True(identify.Focus());
        window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, fixture.Host.OverlaysShown);
        Assert.Same(S01, fixture.Host.Identified);

        OpenSettings(window);
        var tray = Find<ComboBox>(window, "DefaultTrayAction");
        tray.SelectedItem = TrayAction.ArrangeNew;
        Assert.Equal(TrayAction.ArrangeNew, fixture.Model.Draft.Preferences.TrayAction);
        Assert.Equal(0, fixture.Engine.Starts);
        Assert.Equal(0, fixture.Host.Registrations);
        Assert.False(Directory.Exists(fixture.Root));
    }

    [AvaloniaFact]
    public async Task R2_01_SettingsAreIndependentOfExplicitExecutionAndShellActivation()
    {
        using var fixture = new Fixture(S08Completed);
        var model = fixture.Model;
        model.SelectedPreset = model.Presets[1];
        model.LaterCommand.Execute(null);
        var recipe = model.Recipe;
        Assert.Same(S09, model.Draft);
        OpenSettings(fixture.Window);
        Assert.DoesNotContain(fixture.Window.GetVisualDescendants().OfType<TextBox>(), box => box.TemplatedParent is null);
        var logging = Find<CheckBox>(fixture.Window, "Diagnostics");
        logging.IsChecked = true;
        Assert.True(model.DetailedLogging);
        Assert.False(Directory.Exists(fixture.Root));
        await model.SaveSettingsCommand.ExecuteAsync(null);
        var stored = await new JsonSettingsStore().LoadAsync(fixture.Root, TestContext.Current.CancellationToken);
        Assert.Equal(SettingsStatus.Valid, stored.Status);
        Assert.Null(stored.Settings!.Monitors);
        Assert.Equal(S09.Preferences with { DetailedLogging = true }, stored.Settings.Preferences);
        model.DetailedLogging = false;
        await model.LoadSettingsCommand.ExecuteAsync(null);
        Assert.True(logging.IsChecked);
        Assert.Same(recipe, model.Recipe);
        Assert.Equal(0, fixture.Engine.Starts);
        Assert.Equal(0, fixture.Host.Registrations);
        Assert.Equal(0, fixture.Host.OverlaysShown);
    }

    [AvaloniaFact]
    public async Task R2_05_MonitorPreferencesCannotReplaceAnExplicitCommandRecipe()
    {
        using var fixture = new Fixture(S08Completed);
        var model = fixture.Model;
        var preview = model.Preview;
        model.Draft = new([new(new("unused", S01.Displays[0].Bounds), true, MonitorPreset.Full, 800, 600)],
            AppPreferences.Default);
        Assert.Same(preview, model.Preview);
        await model.ArrangeAllCommand.ExecuteAsync(null);
        var intent = Assert.IsType<ExplicitLayoutIntent>(fixture.Engine.LastRequest!.Intent);
        Assert.Same(Compatibility, intent.Definition);
        Assert.DoesNotContain(intent.Matches, match => match.BindingId == "unused");
    }

    [AvaloniaTheory]
    [InlineData(FitFindingKind.MissingMonitor)]
    [InlineData(FitFindingKind.AmbiguousMonitor)]
    [InlineData(FitFindingKind.UnknownConstraint)]
    [InlineData(FitFindingKind.CannotFit)]
    public void ReviewFindingsPreventArrangement(FitFindingKind kind)
    {
        using var fixture = new Fixture(S08Completed, finding: kind);
        var summary = Find<SelectableTextBlock>(fixture.Window, "PreviewSummary");
        Assert.Contains(kind.ToString(), summary.Text);
        Assert.False(Find<Button>(fixture.Window, "ArrangeAll").IsEffectivelyEnabled);
        Assert.False(Find<Button>(fixture.Window, "ArrangeNew").IsEffectivelyEnabled);
        Assert.Equal(0, fixture.Engine.Starts);
    }

    [AvaloniaFact]
    public void TopologyChangeInvalidatesThePreviewAndPreventsMovement()
    {
        using var fixture = new Fixture(S08Completed);
        Assert.True(Find<Button>(fixture.Window, "ArrangeAll").IsEffectivelyEnabled);
        var draft = fixture.Model.Draft;
        fixture.Displays.Publish(S06);
        Assert.Equal(S06.Revision, fixture.Model.Snapshot.Revision);
        Assert.Contains("MissingMonitor", fixture.Model.PreviewSummary);
        Assert.False(Find<Button>(fixture.Window, "ArrangeAll").IsEffectivelyEnabled);
        Assert.Same(draft, fixture.Model.Draft);
        Assert.False(Directory.Exists(fixture.Root));
        Assert.Equal(0, fixture.Engine.Starts);
    }

    [AvaloniaFact]
    public async Task RefreshRechecksSizingEvidenceWithoutATopologyChange()
    {
        using var fixture = new Fixture(S08Completed, finding: FitFindingKind.UnknownConstraint);
        var arrange = Find<Button>(fixture.Window, "ArrangeAll");
        Assert.False(arrange.IsEffectivelyEnabled);

        fixture.FitFinding = null;
        var draft = fixture.Model.Draft;
        await fixture.Model.RefreshCommand.ExecuteAsync(null);
        Assert.Equal(S01.Revision, fixture.Model.Snapshot.Revision);
        Assert.True(arrange.IsEffectivelyEnabled);
        Assert.Same(draft, fixture.Model.Draft);
        Assert.False(Directory.Exists(fixture.Root));
        Assert.Equal(0, fixture.Engine.Starts);
    }

    [AvaloniaFact]
    public async Task ExplicitMonitorChoiceDrivesAdaptivePlacementWithoutRestoringRuntimeIds()
    {
        using var fixture = new IntegratedFixture();
        var arrange = Find<Button>(fixture.Window, "ArrangeAll");
        Assert.False(arrange.IsEffectivelyEnabled);
        Assert.Contains("Ambiguous (synthetic-left, synthetic-right)", fixture.Model.PreviewSummary);

        Click(fixture.Window, Find<Button>(fixture.Window, "AssignDisplay"));
        Assert.Equal(2, fixture.Model.Preview!.Targets.Length);
        var target = fixture.Model.Preview.Targets[0];
        Assert.Equal(new DesktopRect(0, 0, 1040, 1040, Pixels), target.Bounds);
        Assert.True(arrange.IsEffectivelyEnabled);
        Assert.Equal(0, fixture.Windows.Reads);
        Assert.Equal(0, fixture.Windows.Operations);
        Assert.Equal(0, fixture.Displays.Topology.Reads);
        fixture.Displays.Topology.ReadLimit = 1;

        Click(fixture.Window, arrange);
        await fixture.Model.ArrangeAllCommand.ExecutionTask!.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(1, fixture.Displays.Topology.Reads);
        Assert.Same(S01, Assert.Single(fixture.Windows.Effects).Context.Snapshot);
        Assert.StartsWith("Simulated: Released.", fixture.Model.Status);
        Assert.Equal(1, fixture.Windows.Operations);
        Assert.True(Assert.Single(fixture.Engine.ReadState().Assignments).Released);

        await fixture.Model.SaveSettingsCommand.ExecuteAsync(null);
        var json = await File.ReadAllTextAsync(Path.Combine(fixture.Root, JsonSettingsStore.FileName),
            TestContext.Current.CancellationToken);
        Assert.DoesNotContain(Left.Value, json);
        var reads = fixture.Windows.Reads;
        await fixture.Model.LoadSettingsCommand.ExecuteAsync(null);
        Assert.Equal(reads, fixture.Windows.Reads);
        Assert.Equal(1, fixture.Windows.Operations);
        Assert.False(arrange.IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void RevisedTopologyRequiresCurrentSizing()
    {
        using var fixture = new IntegratedFixture();
        var arrange = Find<Button>(fixture.Window, "ArrangeAll");
        Click(fixture.Window, Find<Button>(fixture.Window, "AssignDisplay"));
        Assert.True(arrange.IsEffectivelyEnabled);
        var draft = fixture.Model.Draft;

        fixture.Displays.Topology.Publish(new(S01.Revision + 1, S01.Displays));
        Assert.Contains("Ambiguous", fixture.Model.PreviewSummary);
        Assert.False(arrange.IsEffectivelyEnabled);
        Assert.Same(draft, fixture.Model.Draft);
        Assert.False(Directory.Exists(fixture.Root));
        Assert.Equal(0, fixture.Windows.Reads);
        Assert.Equal(0, fixture.Windows.Operations);
        Click(fixture.Window, Find<Button>(fixture.Window, "AssignDisplay"));
        Assert.True(arrange.IsEffectivelyEnabled);
        Assert.All(fixture.Model.Preview!.Targets, t => Assert.Equal(ConstraintState.Unknown, t.Constraints.State));
        Assert.Same(draft, fixture.Model.Draft);
        Assert.False(Directory.Exists(fixture.Root));
        Assert.Equal(0, fixture.Windows.Reads);
        Assert.Equal(0, fixture.Windows.Operations);
    }

    [AvaloniaFact]
    public async Task R2_05_PreviewUpdateDuringCaptureDoesNotReplaceActiveIntent()
    {
        using var fixture = new IntegratedFixture();
        Click(fixture.Window, Find<Button>(fixture.Window, "AssignDisplay"));
        fixture.Displays.Topology.ReadLimit = 1;
        fixture.Displays.AfterCapture = () => fixture.Displays.Topology.Publish(S06);
        await fixture.Model.ArrangeNewCommand.ExecuteAsync(null);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, fixture.Displays.Topology.Reads);
        Assert.Same(S01, Assert.Single(fixture.Windows.Effects).Context.Snapshot);
        Assert.Same(S06, fixture.Model.Snapshot);
        Assert.False(fixture.Model.ArrangeAllCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public async Task DisplayReadFailureBlocksDispatchAndRequiresReviewOnRecovery()
    {
        using var fixture = new IntegratedFixture();
        var assign = Find<Button>(fixture.Window, "AssignDisplay");
        var arrange = Find<Button>(fixture.Window, "ArrangeAll");
        Click(fixture.Window, assign);
        Assert.True(arrange.IsEffectivelyEnabled);
        var draft = fixture.Model.Draft;

        fixture.Displays.Fails = true;
        Click(fixture.Window, arrange);
        await fixture.Model.ArrangeAllCommand.ExecutionTask!.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Contains("Display information is unavailable", fixture.Model.Status);
        Assert.False(arrange.IsEffectivelyEnabled);
        Assert.False(assign.IsEffectivelyEnabled);
        Assert.Same(draft, fixture.Model.Draft);
        Assert.False(Directory.Exists(fixture.Root));
        Assert.Equal(0, fixture.Windows.Reads);
        Assert.Equal(0, fixture.Windows.Operations);

        var reads = fixture.Windows.Reads;
        var operations = fixture.Windows.Operations;
        fixture.Displays.Fails = false;
        await fixture.Model.RefreshCommand.ExecuteAsync(null);
        Assert.Equal(reads, fixture.Windows.Reads);
        Assert.Equal(operations, fixture.Windows.Operations);
        Assert.True(assign.IsEffectivelyEnabled);
        Assert.False(arrange.IsEffectivelyEnabled);
        Click(fixture.Window, assign);
        Assert.True(arrange.IsEffectivelyEnabled);
        Assert.Same(draft, fixture.Model.Draft);
        Assert.False(Directory.Exists(fixture.Root));
        Assert.Equal(reads, fixture.Windows.Reads);
        Assert.Equal(operations, fixture.Windows.Operations);
    }

    [AvaloniaFact]
    public async Task PrivateWorkflowFailureClearsAssignmentsAndRecoveryRequiresExplicitReassignment()
    {
        var token = TestContext.Current.CancellationToken;
        var observations = ObservationsFrom(S01);
        var fails = false;
        var source = new WindowsDisplaySource(_ =>
        {
            if (fails)
                throw new Win32Exception("Synthetic topology read error.");
            return observations;
        });
        var initial = await source.GetSnapshotAsync(token);
        var engine = new ScriptedEngine(S08Completed);
        var layouts = new ScriptedLayout(request =>
        {
            if (request.Matches.Any(match => match.Status != MonitorMatchStatus.Resolved))
                return new LayoutResolution(LayoutStatus.Invalid, request.Displays.Revision, [],
                    [new(FitFindingKind.MissingMonitor, null, "A display is missing.")]);
            var match = request.Matches[0];
            var display = request.Displays.RequireDisplay(match.Candidates[0]);
            var constraints = new WindowConstraints(ConstraintState.Known, new(800, 600, Pixels), display.Id,
                Pixels, request.Displays.Revision, ConstraintEvidenceSource.Simulated, "Synthetic private workflow.");
            return new LayoutResolution(LayoutStatus.Ready, request.Displays.Revision,
                [new(request.Definition.Positions[0].Id, display.Id, display.WorkArea, constraints, true,
                    new(match.BindingId, 0))], []);
        });
        var root = Path.Combine(
            Environment.GetEnvironmentVariable("EVE_FOUNDATION_TEST_ROOT") ?? Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var model = new WorkflowViewModel(S09, new(S02.Definition, [new("m1", new())]), initial,
            [new("Single position", S02.Definition)], source, new WindowsMonitorBindingResolver(), layouts,
            _ => [], engine, new JsonSettingsStore(), root, new ScriptedShell(), requireExplicitAssignment: true);
        var window = new WorkflowWindow(model);
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var assign = Find<Button>(window, "AssignDisplay");
            var arrange = Find<Button>(window, "ArrangeAll");
            Assert.False(arrange.IsEffectivelyEnabled);

            Click(window, assign);
            Assert.True(arrange.IsEffectivelyEnabled);
            Assert.Equal(0, engine.Starts);
            var draft = model.Draft;

            fails = true;
            await model.RefreshCommand.ExecuteAsync(null);
            Dispatcher.UIThread.RunJobs();
            Assert.Null(model.Preview);
            Assert.Contains("Display information is unavailable", model.PreviewSummary);
            Assert.Contains("Display information is unavailable", model.Status);
            Assert.Same(initial, model.Snapshot);
            Assert.False(arrange.IsEffectivelyEnabled);
            Assert.False(assign.IsEffectivelyEnabled);
            Assert.Same(draft, model.Draft);
            Assert.False(Directory.Exists(root));
            Assert.Equal(0, engine.Starts);

            fails = false;
            var recovered = await source.GetSnapshotAsync(token);
            Dispatcher.UIThread.RunJobs();
            Assert.Same(initial, recovered);
            Assert.Same(initial, model.Snapshot);
            Assert.Equal(initial.Revision, model.Snapshot.Revision);
            Assert.NotNull(model.Preview);
            Assert.Contains("Needs assignment", model.PreviewSummary);
            Assert.False(arrange.IsEffectivelyEnabled);
            Assert.True(assign.IsEffectivelyEnabled);
            Assert.Equal(0, engine.Starts);

            Click(window, assign);
            Assert.True(arrange.IsEffectivelyEnabled);
            Assert.Equal(0, engine.Starts);

            fails = true;
            Exception? backgroundFailure = null;
            var background = new Thread(() =>
            {
                try { _ = source.GetSnapshotAsync(token); }
                catch (Exception error) { backgroundFailure = error; }
            });
            background.Start();
            Assert.True(background.Join(TimeSpan.FromSeconds(5)));
            Assert.IsType<Win32Exception>(backgroundFailure);
            fails = false;
            await model.RefreshCommand.ExecuteAsync(null);
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("Needs assignment", model.PreviewSummary);
            Assert.True(assign.IsEffectivelyEnabled);
            Assert.False(arrange.IsEffectivelyEnabled);
            Assert.Same(draft, model.Draft);
            Assert.False(Directory.Exists(root));
            Assert.Equal(0, engine.Starts);
        }
        finally
        {
            window.Close();
            model.Dispose();
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    [AvaloniaFact]
    public async Task ArrangeAllDisablesBothEntryPointsUntilTheActiveBatchIsCancelled()
    {
        using var fixture = new Fixture(S08Completed, waitForCancel: true);
        var window = fixture.Window;
        var all = Find<Button>(window, "ArrangeAll");
        var next = Find<Button>(window, "ArrangeNew");
        var cancel = Find<Button>(window, "CancelArrangement");
        Assert.False(cancel.IsEffectivelyEnabled);

        Click(window, all);
        Assert.Equal(ArrangeMode.All, fixture.Engine.LastRequest!.Mode);
        Assert.StartsWith("Simulated: Busy.", fixture.Model.Status);
        Assert.False(all.IsEffectivelyEnabled);
        Assert.False(next.IsEffectivelyEnabled);
        Assert.True(cancel.IsEffectivelyEnabled);

        Click(window, cancel);
        await fixture.Model.ArrangeAllCommand.ExecutionTask!.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.StartsWith("Simulated: Cancelled.", fixture.Model.Status);
        Assert.Equal(1, fixture.Engine.Starts);
        Assert.Equal(1, fixture.Engine.Cancels);
        Assert.True(all.IsEffectivelyEnabled);
        Assert.False(cancel.IsEffectivelyEnabled);
    }

    [AvaloniaTheory]
    [InlineData(BatchStatus.Failed)]
    [InlineData(BatchStatus.Released)]
    [InlineData(BatchStatus.Completed)]
    public async Task ArrangeNewPresentsTheEngineResultWithItsProvenance(BatchStatus status)
    {
        var outcome = status switch
        {
            BatchStatus.Failed => S08Failed,
            BatchStatus.Released => S08Released,
            _ => S08Completed
        };
        using var fixture = new Fixture(outcome);
        Click(fixture.Window, Find<Button>(fixture.Window, "ArrangeNew"));
        await fixture.Model.ArrangeNewCommand.ExecutionTask!.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(ArrangeMode.New, fixture.Engine.LastRequest!.Mode);
        var report = Find<TextBlock>(fixture.Window, "ArrangeStatus");
        Assert.StartsWith($"Simulated: {status}.", report.Text);
        Assert.Contains($"{status.ToString().ToLowerInvariant()}.", report.Text);
        if (outcome.Reason is { } reason)
            Assert.Contains(reason, report.Text);
    }

    [AvaloniaTheory]
    [InlineData("Check window positions and focus.", "Check window positions and focus.")]
    [InlineData(null, "Wrong final anchor.")]
    public async Task R2_10_PartialFailureProducesOneSummaryAndRetainsIndividualEvidence(string? reason, string expected)
    {
        var outcome = S08Failed with
        {
            Counts = new(0, 10, 2, 0, 0),
            Reason = reason,
            Windows = [.. Enumerable.Range(1, 12).Select(index => (index <= 10 ? S08Completed : S08Failed).Windows[0] with
            {
                Identity = new($"client-{index}"),
                Reason = index switch { 11 => "Wrong final anchor.", 12 => "Focus denied.", _ => null }
            })]
        };
        using var fixture = new Fixture(outcome);
        await fixture.Model.ArrangeNewCommand.ExecuteAsync(null);
        Assert.Equal($"Simulated: Failed. 10 completed, 2 failed. {expected}", fixture.Model.Status);
        Assert.Equal(1, fixture.Engine.Starts);
    }

    [AvaloniaFact]
    public async Task IdentifyExpiresWithoutAnotherClickOrClosingTheWindow()
    {
        using var fixture = new Fixture(S08Completed);
        await fixture.Model.IdentifyCommand.ExecuteAsync(null);
        Assert.Equal(1, fixture.Host.OverlaysShown);
        Assert.Equal(0, fixture.Host.OverlaysClosed);
        await Task.Delay(TimeSpan.FromSeconds(3.3), TestContext.Current.CancellationToken);
        Assert.Equal(1, fixture.Host.OverlaysClosed);
        Assert.Equal(0, fixture.Engine.Starts);
    }

    [AvaloniaFact]
    public async Task ShellRequiresActivationShowsConflictAndCleansUpOwnedLeases()
    {
        using var fixture = new Fixture(S08Completed);
        var host = fixture.Host;
        var hide = Find<Button>(fixture.Window, "HideToTray");
        Assert.False(hide.IsEffectivelyEnabled);
        Assert.Equal(0, host.Registrations);

        host.Conflict = true;
        await fixture.Model.ActivateShellCommand.ExecuteAsync(null);
        Assert.Contains("shortcut is already in use", fixture.Model.ShellStatus);
        Assert.False(hide.IsEffectivelyEnabled);
        Assert.Equal(0, fixture.Engine.Starts);

        host.Conflict = false;
        fixture.Model.DefaultTrayAction = TrayAction.ArrangeNew;
        await fixture.Model.ActivateShellCommand.ExecuteAsync(null);
        Assert.True(hide.IsEffectivelyEnabled);
        Assert.Equal(2, host.Registrations);
        Assert.Equal(TrayAction.ArrangeNew, host.Settings!.TrayAction);
        Assert.Equal(0, fixture.Engine.Starts);
        await fixture.Model.IdentifyCommand.ExecuteAsync(null);
        await fixture.Model.IdentifyCommand.ExecuteAsync(null);
        Assert.Equal(2, host.OverlaysShown);
        Assert.Equal(1, host.OverlaysClosed);

        Click(fixture.Window, hide);
        Assert.False(fixture.Window.IsVisible);
        host.TriggerRequest!(AppShellRequest.OpenPanel);
        Assert.True(fixture.Window.IsVisible);
        Assert.Equal(0, fixture.Engine.Starts);
        host.TriggerTray!();
        await fixture.Model.ArrangeNewCommand.ExecutionTask!.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(ArrangeMode.New, fixture.Engine.LastRequest!.Mode);
        host.TriggerRequest!(AppShellRequest.ArrangeAll);
        await fixture.Model.ArrangeAllCommand.ExecutionTask!.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(ArrangeMode.All, fixture.Engine.LastRequest!.Mode);

        var callback = host.TriggerTray;
        fixture.Window.Close();
        Assert.Equal(2, host.OverlaysClosed);
        Assert.Equal(1, host.Unregistrations);
        callback!();
        Assert.Equal(2, fixture.Engine.Starts);
    }

    private static WindowsDisplayObservations ObservationsFrom(DisplaySnapshot snapshot) =>
        new(
            [.. snapshot.Displays.Select(display => new WindowsDisplayGeometry(
                display.Id.Value,
                new((int)display.Bounds.X, (int)display.Bounds.Y,
                    (int)(display.Bounds.X + display.Bounds.Width), (int)(display.Bounds.Y + display.Bounds.Height)),
                new((int)display.WorkArea.X, (int)display.WorkArea.Y,
                    (int)(display.WorkArea.X + display.WorkArea.Width), (int)(display.WorkArea.Y + display.WorkArea.Height)),
                display.ActivePixels, display.UiScale * 96, display.IsPrimary, display.Number,
                display.UnavailableReason))],
            [.. snapshot.Displays.Select(display =>
                new WindowsDisplayIdentity(display.Id.Value, display.Identity, display.FriendlyName))]);

    private static T Find<T>(WorkflowWindow window, string id) where T : Control =>
        window.GetVisualDescendants().OfType<T>().Single(control => AutomationProperties.GetAutomationId(control) == id);

    private static void OpenSettings(WorkflowWindow window)
    {
        Find<TabControl>(window, "WorkflowNavigation").SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();
    }

    private static void Click(WorkflowWindow window, Control control)
    {
        var center = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private sealed class Fixture : IDisposable
    {
        public string Root { get; } = Path.Combine(
            Environment.GetEnvironmentVariable("EVE_FOUNDATION_TEST_ROOT") ?? Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        public ScriptedEngine Engine { get; }
        public ScriptedDisplays Displays { get; } = new(S01, []);
        public ShellHost Host { get; } = new();
        public WorkflowViewModel Model { get; }
        public WorkflowWindow Window { get; }
        public FitFindingKind? FitFinding { get; set; }

        public Fixture(BatchOutcome outcome, bool waitForCancel = false, FitFindingKind? finding = null)
        {
            FitFinding = finding;
            var alternative = new LayoutDefinition("fixture-order", S02.Definition.Parameters,
                [S02.Definition.Positions[0], new("second-position", "m1", new(.5, 0, .5, 1))],
                S02.Definition.Overflow, S02.Definition.Overlap);
            Engine = new(outcome, waitForCancel);
            var bindings = new FixtureBindings(finding);
            Model = new(S09, new(Compatibility, [new("m1", new()), new("m2", new())]), S01,
                [new("Compatibility", Compatibility), new("Fixture order", alternative)],
                Displays, bindings, new ScriptedLayout(request =>
                {
                    if (request.Matches.Any(match => match.Status == MonitorMatchStatus.Missing))
                        return new(LayoutStatus.Invalid, request.Displays.Revision, [],
                            [new(FitFindingKind.MissingMonitor, null, "A display is missing.")]);
                    if (request.Matches.Any(match => match.Status == MonitorMatchStatus.Ambiguous))
                        return new(LayoutStatus.Invalid, request.Displays.Revision, [],
                            [new(FitFindingKind.AmbiguousMonitor, null, "Two displays match this assignment.")]);
                    return FitFinding switch
                    {
                        FitFindingKind.UnknownConstraint => S07NeedsInformation,
                        FitFindingKind.CannotFit => S07CannotFit,
                        _ => S02Expected
                    };
                }), snapshot => snapshot.Revision == 1 ? [InstallationMinimum] : [], Engine,
                new JsonSettingsStore(), Root, new WorkflowShellAdapter(Host));
            Window = new(Model);
            Window.Show();
            Dispatcher.UIThread.RunJobs();
        }

        public void Dispose()
        {
            Window.Close();
            if (Directory.Exists(Root))
                Directory.Delete(Root, recursive: true);
        }
    }

    private sealed class FixtureBindings(FitFindingKind? finding) : IMonitorBindingResolver
    {
        public System.Collections.Immutable.ImmutableArray<MonitorMatchResult> Resolve(
            System.Collections.Immutable.ImmutableArray<EvidenceBinding> bindings, DisplaySnapshot snapshot) =>
            [.. bindings.Select(binding => Match(binding, snapshot))];

        private MonitorMatchResult Match(EvidenceBinding binding, DisplaySnapshot snapshot)
        {
            if (binding.Id == "m1")
                return new(binding.Id, MonitorMatchStatus.Resolved, [Left]);
            if (finding == FitFindingKind.AmbiguousMonitor)
                return new(binding.Id, MonitorMatchStatus.Ambiguous, [Left, Right]);
            if (finding == FitFindingKind.MissingMonitor || snapshot.Revision > 1)
                return new(binding.Id, MonitorMatchStatus.Missing, []);

            return new(binding.Id, MonitorMatchStatus.Resolved, [Right]);
        }
    }

    private sealed class IntegratedFixture : IDisposable
    {
        public string Root { get; } = Path.Combine(
            Environment.GetEnvironmentVariable("EVE_FOUNDATION_TEST_ROOT") ?? Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        public DisplayFixture Displays { get; } = new();
        public ScriptedWindows Windows { get; } = new(S01, S08Window, InstallationMinimum)
        {
            EffectStatus = OperationStatus.Released
        };
        public ArrangementEngine Engine { get; }
        public WorkflowViewModel Model { get; }
        public WorkflowWindow Window { get; }

        public IntegratedFixture()
        {
            var bindings = new WindowsMonitorBindingResolver();
            Engine = new ArrangementEngine(Displays, Windows, bindings.ResolveSaved);
            Model = new(S09, new(S02.Definition, [new("m1", S01.Displays[0].Identity)]), S01,
                [new("Single position", S02.Definition)],
                Displays, bindings, null, _ => [InstallationMinimum], Engine,
                new JsonSettingsStore(), Root,
                new WorkflowShellAdapter(new ShellHost()));
            Window = new(Model);
            Window.Show();
            Dispatcher.UIThread.RunJobs();
        }

        public void Dispose()
        {
            Window.Close();
            Engine.Dispose();
            if (Directory.Exists(Root))
                Directory.Delete(Root, recursive: true);
        }
    }

    private sealed class DisplayFixture : IDisplaySource
    {
        public ScriptedDisplays Topology { get; } = new(S01, []);
        public bool Fails { get; set; }

        public Action? AfterCapture { get; set; }

        public async Task<DisplaySnapshot> GetSnapshotAsync(CancellationToken cancellationToken)
        {
            if (Fails)
                throw new Win32Exception("Synthetic topology read error.");
            var capture = await Topology.GetSnapshotAsync(cancellationToken);
            AfterCapture?.Invoke();
            return capture;
        }

        public IDisposable Subscribe(Action<DisplaySnapshot> onChanged) => Topology.Subscribe(onChanged);
    }

    private sealed class ShellHost : IWorkflowShellHost
    {
        public int Registrations { get; private set; }
        public int Unregistrations { get; private set; }
        public int OverlaysShown { get; private set; }
        public int OverlaysClosed { get; private set; }
        public bool Conflict { get; set; }
        public AppPreferences? Settings { get; private set; }
        public DisplaySnapshot? Identified { get; private set; }
        public Action? TriggerTray { get; private set; }
        public Action<AppShellRequest>? TriggerRequest { get; private set; }

        public OperationResult<IDisposable> Register(AppPreferences settings, Action onDefaultTrayAction,
            Action<AppShellRequest> onRequest)
        {
            Registrations++;
            if (Conflict)
                return new(OperationStatus.Unavailable, EvidenceKind.Simulated, null, "The shortcut is already in use.");

            Settings = settings;
            TriggerTray = onDefaultTrayAction;
            TriggerRequest = onRequest;
            return new(OperationStatus.Succeeded, EvidenceKind.Simulated, new Lease(() =>
            {
                Unregistrations++;
                TriggerTray = null;
                TriggerRequest = null;
            }));
        }

        public OperationResult<IDisposable> ShowDisplayLabels(DisplaySnapshot snapshot)
        {
            Identified = snapshot;
            OverlaysShown++;
            return new(OperationStatus.Succeeded, EvidenceKind.Simulated, new Lease(() => OverlaysClosed++));
        }

        private sealed class Lease(Action release) : IDisposable
        {
            public void Dispose() => release();
        }
    }
}

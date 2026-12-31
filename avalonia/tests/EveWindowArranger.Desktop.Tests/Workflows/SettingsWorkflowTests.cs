using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Threading;
using EveWindowArranger.Core.Configuration;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Desktop.Platform;
using EveWindowArranger.Desktop.ViewModels;
using EveWindowArranger.Desktop.Views;
using EveWindowArranger.TestSupport;
using EveWindowArranger.Windows.Displays;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Desktop.Tests.Workflows;

public sealed class SettingsWorkflowTests
{
    private static readonly AppPreferences Defaults = AppPreferences.Default;
    private static readonly ShortcutChord F7 = new(ShortcutModifiers.None, "F7");
    private sealed class Bindings : ISystemBindings
    {
        internal HashSet<ShortcutChord> Active { get; } = [];
        public ShortcutChord? Conflict;
        public bool Startup, RejectStartup;
        public bool Register(ShortcutChord chord) => Conflict != chord && Active.Add(chord);
        public bool Release(ShortcutChord chord) => Active.Remove(chord);
        public bool SetStartup(bool enabled)
        {
            if (RejectStartup) return false;
            Startup = enabled;
            return true;
        }
    }

    private sealed class RejectWrites : ISettingsStore
    {
        public Task<SettingsResult> LoadAsync(string root, CancellationToken token) =>
            Task.FromResult(new SettingsResult(SettingsStatus.Absent, null, []));
        public Task<SettingsResult> SaveAsync(string root, AppSettingsV2 settings, CancellationToken token) =>
            Task.FromResult(new SettingsResult(SettingsStatus.Unavailable, null, ["disk full"]));
    }

    private sealed class Counter : IClientCounter { public int Read() => 0; }

    private sealed class Fixture : IDisposable
    {
        public readonly string Root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        public readonly ScriptedDisplays Displays = new(S01, []);
        public readonly ScriptedShell Shell = new();
        public readonly Bindings System = new();
        public readonly ScriptedEngine Engine;
        public readonly WorkflowViewModel Model;
        public readonly PrivateWindow Window;
        public readonly ISettingsStore Store;

        public Fixture(AppSettingsV2? initial = null, BatchOutcome? outcome = null, bool recovery = false, bool conflict = false, bool rejectWrites = false)
        {
            if (conflict) System.Conflict = Defaults.ArrangeAll;
            Engine = new(outcome ?? S08Completed);
            if (recovery)
            {
                Directory.CreateDirectory(Root);
                File.WriteAllText(Path.Combine(Root, "settings.json"), """{"schemaVersion":55}""");
                Store = new JsonSettingsStore();
            }
            else if (rejectWrites) Store = new RejectWrites();
            else Store = new ScriptedSettings(Root, initial is null ? null : SettingsJson.Write(initial));
            Model = new(AppSettingsV2.Default, new(Compatibility, []), S01, [], Displays,
                new WindowsMonitorBindingResolver(), null, _ => [], Engine, Store, Root, Shell)
                { Registrations = new(System) };
            Window = new(Model, new Counter());
            Window.Show();
            Dispatcher.UIThread.RunJobs();
        }

        public void Click(Control control)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Window.UpdateLayout();
            Assert.True(control.IsEffectivelyVisible && control.Bounds.Width > 0, $"{control.Name} {control.Bounds}");
            var point = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), Window)!.Value;
            Window.MouseMove(point);
            Assert.True(control.IsPointerOver, $"{control.Name} miss {point} {Window.InputHitTest(point)} client={Window.ClientSize}");
            Window.MouseDown(point, MouseButton.Left);
            Window.MouseUp(point, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        public void Key(PhysicalKey key)
        {
            Window.KeyPressQwerty(key, RawInputModifiers.None);
            Window.KeyReleaseQwerty(key, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }

        public void Dispose()
        {
            Window.Close();
            if (Directory.Exists(Root)) Directory.Delete(Root, true);
        }
    }

    [AvaloniaFact]
    public async Task ReleaseChecksAreOptInAndOfferOnlyAReleaseLink()
    {
        using var f = new Fixture();
        var w = f.Window;
        var calls = 0;
        w.CheckReleases = () =>
        {
            calls++;
            return Task.FromResult(new ReleaseCheck("Version 1.0.0 is available.", new(1, 0, 0)));
        };
        await w.CheckUpdatesAsync(startup: true);
        Assert.Equal(0, calls);
        f.Click(w.AboutTab);
        Assert.False(w.SettingsPane.IsVisible);
        f.Click(w.CheckUpdates);
        Assert.True(w.ViewRelease.IsVisible);
        Assert.Equal(1, calls);
        Assert.False(f.Model.Draft.Preferences.CheckForUpdatesOnStartup);
        Assert.Equal("About •", w.AboutTab.Content);
        Assert.Equal("Settings", w.SettingsTab.Content);
        f.Click(w.SettingsTab);
        Assert.False(w.AboutPane.IsVisible);
        w.UpdateLayout();
        Assert.Equal(new Size(584, 433), w.ClientSize);
        Assert.True(w.SettingsPane.Extent.Height <= w.SettingsPane.Viewport.Height);
        Assert.Equal("Check for Updates on startup", w.StartupCheck.Content);
        Assert.Same(w.Startup.Parent, w.StartupCheck.Parent);
        Assert.Equal(w.Startup.Bounds.Bottom, w.StartupCheck.Bounds.Top);
        Assert.Contains("GitHub", Avalonia.Automation.AutomationProperties.GetHelpText(w.StartupCheck));
        Assert.Equal(ToolTip.GetTip(w.StartupCheck), Avalonia.Automation.AutomationProperties.GetHelpText(w.StartupCheck));
        f.Click(w.StartupCheck);
        Assert.True(f.Model.Draft.Preferences.CheckForUpdatesOnStartup);
        await w.CheckUpdatesAsync(startup: true);
        Assert.Equal(2, calls);
        Assert.Equal(0, f.Engine.Starts);
    }

    [AvaloniaFact]
    public async Task PendingUpdateCheckFitsAndIgnoresRepeatedClicks()
    {
        using var f = new Fixture();
        var w = f.Window;
        f.Click(w.AboutTab);
        var pending = new TaskCompletionSource<ReleaseCheck>();
        var calls = 0;
        w.CheckReleases = () => { calls++; return pending.Task; };
        var first = w.CheckUpdatesAsync(startup: false);
        await w.CheckUpdatesAsync(startup: false);
        w.UpdateLayout();
        Assert.Equal(1, calls);
        Assert.False(w.CheckUpdates.IsEnabled);
        Assert.Equal("Checking for updates…", w.UpdateStatus.Text);
        Assert.Equal(new Size(584, 166), w.ClientSize);
        Assert.True(w.UpdateStatus.Bounds.Bottom <= w.UpdateResult.Bounds.Height);
        pending.SetResult(new ReleaseCheck("Anchor Up is up to date."));
        await first;
        Assert.True(w.CheckUpdates.IsEnabled);
    }

    [AvaloniaFact]
    public async Task AboutFitsAtMinimumSizeAndOpensOnlyTheRequestedTargets()
    {
        using var f = new Fixture();
        var w = f.Window;
        var targets = new List<string>();
        w.LaunchExternal = targets.Add;
        f.Click(w.AboutTab);
        w.UpdateLayout();
        Assert.Equal(new Size(584, 166), w.ClientSize);
        Assert.True(w.CheckUpdates.Bounds.Left >= w.VersionLabel.Bounds.Right);
        Assert.InRange(w.VersionLabel.Bounds.Center.Y, w.CheckUpdates.Bounds.Top, w.CheckUpdates.Bounds.Bottom);
        const string help = "Check the public GitHub Pages feed for a newer version.";
        Assert.Equal(help, ToolTip.GetTip(w.CheckUpdates));
        Assert.Equal(help, Avalonia.Automation.AutomationProperties.GetHelpText(w.CheckUpdates));
        Assert.DoesNotContain(w.AboutPane.Children.OfType<TextBlock>(), label => label.Text?.Contains("GitHub") == true);
        f.Click(w.LicenseLink);
        f.Click(w.Project);
        Assert.Equal(new[] { Path.Combine(AppContext.BaseDirectory, "LICENSE.txt"),
            "https://github.com/Jed-Tech/anchor-up#readme" }, targets);

        w.CheckReleases = () => Task.FromResult(new ReleaseCheck("Version 1.0.0 is available.", new(1, 0, 0)));
        f.Click(w.CheckUpdates);
        Assert.Equal(2, targets.Count);
        f.Click(w.ViewRelease);
        Assert.Equal("https://github.com/Jed-Tech/anchor-up/releases/tag/v1.0.0", targets.Last());
        Assert.True(w.UpdateResult.Bounds.Bottom <= w.AboutPane.Bounds.Height);
        Assert.True(w.ViewRelease.Bounds.Bottom <= w.UpdateResult.Bounds.Height);
        Assert.True(w.UpdateStatus.Bounds.Right <= w.ViewRelease.Bounds.Left);
        Assert.Equal(new Size(584, 166), w.ClientSize);

        w.CheckReleases = () => Task.FromResult(new ReleaseCheck("Could not check for updates. Try again later."));
        await w.CheckUpdatesAsync(startup: false);
        w.UpdateLayout();
        Assert.False(w.ViewRelease.IsVisible);
        Assert.Equal("About", w.AboutTab.Content);
        Assert.True(w.UpdateResult.Bounds.Bottom <= w.AboutPane.Bounds.Height);
        Assert.True(w.UpdateStatus.Bounds.Bottom <= w.UpdateResult.Bounds.Height);
        Assert.Equal(new Size(584, 166), w.ClientSize);
    }

    [AvaloniaFact]
    public async Task RecorderConsumesRegisteredChordsAndMaintainsFixedHeight()
    {
        using var f = new Fixture(conflict: true);
        var w = f.Window;
        const string description = "Arrange every open EVE client, including previously arranged clients.";
        void CheckHelp(string expected)
        {
            Assert.Equal(expected, ToolTip.GetTip(w.ArrangeAll));
            Assert.Equal(expected, Avalonia.Automation.AutomationProperties.GetHelpText(w.ArrangeAll));
        }
        CheckHelp(description + Environment.NewLine + "Ctrl+Alt+A (unavailable)");
        Assert.EndsWith(Environment.NewLine + "Ctrl+Alt+N", f.Model.ArrangeNewHelp);
        f.Click(w.SettingsTab);
        Assert.Equal(433, w.Height);
        Assert.Contains("Unavailable", w.NoteAll.Text);
        Assert.Equal(Defaults.ArrangeAll, f.Model.Draft.Preferences.ArrangeAll);
        Assert.Equal(Defaults.ArrangeNew, Assert.Single(f.System.Active));
        f.Click(w.RecordAll);
        f.Key(PhysicalKey.A);
        Assert.Contains("Needs", w.NoteAll.Text);
        Assert.Contains("invalid", w.NoteAll.Classes);
        Assert.Contains("recording", w.RecordAll.Classes);
        Assert.Equal(433, w.Height);
        await w.HandleShortcutAsync(Defaults.ArrangeNew!);
        Assert.Contains("Already", w.NoteAll.Text);
        Assert.True(w.Recording);
        f.Key(PhysicalKey.Escape);
        Assert.False(w.Recording);
        f.Click(w.RecordAll);
        f.Key(PhysicalKey.F7);
        Assert.Equal(F7, f.Model.Draft.Preferences.ArrangeAll);
        CheckHelp(description + Environment.NewLine + "F7");
        Assert.False(w.Recording);
        f.Click(w.ClearAll);
        Assert.Null(f.Model.Draft.Preferences.ArrangeAll);
        CheckHelp(description);
        Assert.Equal("↺", w.ClearAll.Content);
        Assert.Null((await f.Store.LoadAsync(f.Root, TestContext.Current.CancellationToken)).Settings!.Preferences.ArrangeAll);
        f.System.Conflict = null;
        f.Click(w.ClearAll);
        CheckHelp(description + Environment.NewLine + "Ctrl+Alt+A");
        Assert.Equal(Defaults.ArrangeAll, f.Model.Draft.Preferences.ArrangeAll);
        Assert.Equal(433, w.Height);
        f.Click(w.AboutTab);
        Assert.True(w.AboutPane.IsVisible);
        Assert.Equal(w.GetType().Assembly.GetName().Version!.ToString(3), w.VersionLabel.Text);
        Assert.False(w.SettingsPane.IsVisible);
        Assert.Equal(0, f.Engine.Starts);
    }

    [AvaloniaFact]
    public async Task SettingsEditsAndSeparateResetsNeverArrange()
    {
        using var f = new Fixture(new([], Defaults));
        var w = f.Window;
        Assert.Equal("No monitors enabled. Configure monitors in Windows.", f.Model.PrivateFeedback);
        f.Click(w.SettingsTab);
        f.Click(w.Logging);
        f.Click(w.Startup);
        w.TrayChoice.SelectedIndex = 2;
        Assert.True(f.System.Startup);
        Assert.True(f.Model.DetailedLogging);
        Assert.Equal(TrayAction.OpenPanel, f.Model.DefaultTrayAction);
        f.Click(w.AppReset);
        Assert.True(w.Dismiss.IsFocused);
        Assert.Contains(":focus-visible", w.Dismiss.Classes);
        f.Key(PhysicalKey.Escape);
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
        Assert.True(f.System.Startup);
        f.Click(w.AppReset);
        f.Click(w.Confirm);
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
        Assert.Equal(Defaults, f.Model.Draft.Preferences);
        Assert.False(f.System.Startup);
        Assert.Empty(f.Model.Draft.Monitors!.Value);
        f.Click(w.Logging);
        f.Click(w.LayoutsReset);
        f.Click(w.Confirm);
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
        Assert.Null(f.Model.Draft.Monitors);
        Assert.True(f.Model.DetailedLogging);
        Assert.Equal(0, f.Engine.Starts);
    }

    [Fact]
    public async Task RegistrationAndWriteFaultsKeepPreviousBindingsAndStartup()
    {
        var system = new Bindings();
        var registrations = new PreferenceBindings(system);
        registrations.Load(Defaults);
        var next = Defaults with { ArrangeAll = F7, StartWithWindows = true };
        var saves = 0;
        Task<SettingsResult> Fail()
        {
            saves++;
            Assert.True(system.Startup);
            Assert.Contains(Defaults.ArrangeAll!, system.Active);
            return Task.FromResult(new SettingsResult(SettingsStatus.Unavailable, null, ["disk full"]));
        }
        system.Conflict = F7;
        Assert.False((await registrations.ChangeAsync(next, Fail)).Saved);
        system.Conflict = null;
        system.RejectStartup = true;
        Assert.False((await registrations.ChangeAsync(next, Fail)).Saved);
        Assert.Equal(0, saves);
        system.RejectStartup = false;
        var result = await registrations.ChangeAsync(next, Fail);
        Assert.False(result.Saved);
        Assert.Contains("disk full", result.Message);
        Assert.Equal(1, saves);
        Assert.False(system.Startup);
        Assert.True(system.Active.SetEquals([Defaults.ArrangeAll!, Defaults.ArrangeNew!]));
    }

    [AvaloniaFact]
    public async Task RecoveryUsesTheReviewedFileAndRejectsChangedBytes()
    {
        using var f = new Fixture(recovery: true);
        for (var i = 0; i < 200 && f.Model.OverviewBusy; i++) await Task.Delay(10, TestContext.Current.CancellationToken);
        var pending = Assert.IsType<SettingsResult>(f.Model.PendingRecovery);
        Assert.True(f.Window.ModalOpen);
        f.Key(PhysicalKey.Escape);
        var path = Path.Combine(f.Root, "settings.json");
        Assert.Contains("55", File.ReadAllText(path));
        File.WriteAllText(path, """{"schemaVersion":77}""");
        await f.Model.RecoverAsync(pending);
        Assert.Contains("77", File.ReadAllText(path));
        Assert.False(f.Model.CanChangePreferences);
        await f.Model.ReloadOverviewAsync();
        await f.Model.RecoverAsync(f.Model.PendingRecovery!);
        Assert.Equal(AppSettingsV2.Default, f.Model.Draft);
        Assert.True(f.Model.CanChangePreferences);
        Assert.Equal(0, f.Engine.Starts);
    }

    [AvaloniaFact]
    public async Task FailedWritesRestoreVisiblePreferencesAndKeepDirtyExitOpen()
    {
        using var f = new Fixture(rejectWrites: true);
        var w = f.Window;
        f.Click(w.SettingsTab);
        f.Click(w.Startup);
        Assert.False(f.System.Startup);
        Assert.False(w.Startup.IsChecked);
        w.TrayChoice.SelectedIndex = 2;
        Assert.Equal(0, w.TrayChoice.SelectedIndex);
        Assert.Contains("disk full", f.Model.SettingsFeedback);
        Assert.Equal(Defaults, f.Model.Draft.Preferences);
        f.Click(w.WindowsTab);
        f.Model.EditMonitor(f.Model.Overview!.Tiles[0]);
        f.Model.Editor!.SelectPreset(MonitorPreset.Full);
        var exit = w.AllowExitAsync();
        f.Click(w.Confirm);
        Assert.False(await exit.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken));
        Assert.True(f.Model.Editor.Dirty);
        Assert.Contains("disk full", f.Model.Editor.Error);
        Assert.Empty(f.Engine.Resets);
        Assert.Equal(0, f.Engine.Starts);
    }

    [AvaloniaFact]
    public async Task DirtyExitTracksDisconnectAndDiscard()
    {
        using var f = new Fixture();
        var w = f.Window;
        f.Click(w.WindowsTab);
        f.Model.EditMonitor(f.Model.Overview!.Tiles[1]);
        f.Model.Editor!.SelectPreset(MonitorPreset.Full);
        w.Hide();
        var exit = w.AllowExitAsync();
        Dispatcher.UIThread.RunJobs();
        Assert.True(w.IsVisible);
        Assert.True(w.Confirm.IsEffectivelyEnabled);
        f.Displays.Publish(S06);
        Assert.False(w.Confirm.IsEffectivelyEnabled);
        Assert.True(w.Discard.IsEffectivelyEnabled);
        f.Click(w.Dismiss);
        Assert.False(await exit.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken));
        Assert.True(f.Model.Editor.Dirty);
        exit = w.AllowExitAsync();
        Dispatcher.UIThread.RunJobs();
        f.Click(w.Discard);
        Assert.True(await exit.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken));
        Assert.Null(f.Model.Editor);
        Assert.Null(f.Model.Draft.Monitors);
    }

    [AvaloniaFact]
    public async Task ButtonsTrayAndHotkeysShareCommittedStateAndReportEachFailureOnce()
    {
        using var f = new Fixture(outcome: S08Failed);
        var problems = new List<string>();
        f.Model.Problem += problems.Add;
        f.Model.EditMonitor(f.Model.Overview!.Tiles[0]);
        f.Model.Editor!.SelectPreset(MonitorPreset.Corners);
        foreach (var all in new[] { true, false })
        {
            await (all ? f.Model.ArrangeAllCommand : f.Model.ArrangeNewCommand).ExecuteAsync(null);
            f.Shell.Publish(all ? AppShellRequest.ArrangeAll : AppShellRequest.ArrangeNew);
            await f.Window.HandleShortcutAsync((all ? Defaults.ArrangeAll : Defaults.ArrangeNew)!);
            Assert.Equal(all ? ArrangeMode.All : ArrangeMode.New, f.Engine.LastRequest!.Mode);
            Assert.Null(Assert.IsType<MonitorIntent>(f.Engine.LastRequest.Intent).Monitors);
        }
        Assert.Equal(6, f.Engine.Starts);
        Assert.Equal(6, problems.Count);
        Assert.Contains("Client 1", f.Model.Observations);
        Assert.True(f.Model.Editor.Dirty);
    }

    private sealed class Tray : ITrayHost
    {
        public bool HasTray => true;
        public List<string> Messages { get; } = [];
        public bool Notify(string message) { Messages.Add(message); return true; }
        public Func<TrayAction> LeftClick { get; set; } = null!;
        public Func<bool> CanArrange { get; set; } = null!;
        public Func<bool> CanCancel { get; set; } = null!;
        public event Action? Exit;
        public event Action<ShortcutChord>? Shortcut;
        public void Press(ShortcutChord key) => Shortcut?.Invoke(key);
        public void Quit() => Exit?.Invoke();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task QuietLaunchRestoreHideAndNotificationsDoNotDisturbDraft(bool failure)
    {
        var root = Directory.CreateTempSubdirectory();
        var tray = new Tray();
        var shell = new ScriptedShell();
        var engine = new ScriptedEngine(failure ? S08Failed : S08Completed);
        using var model = new WorkflowViewModel(AppSettingsV2.Default, new(Compatibility, []), S01, [],
            new ScriptedDisplays(S01, []), new WindowsMonitorBindingResolver(), null, _ => [], engine,
            new ScriptedSettings(root.FullName), root.FullName, shell);
        var window = new PrivateWindow(model, new Counter());
        var exited = false;
        var session = new DesktopSession(window, model, tray, new(root.FullName), () => exited = true);
        try
        {
            Assert.False(session.Start(true));
            Assert.False(window.IsVisible);
            Assert.Equal(0, engine.Starts);
            Assert.True(tray.CanArrange());
            Assert.False(tray.CanCancel());
            Assert.Equal(TrayAction.ArrangeAll, tray.LeftClick());
            await model.ChangePreferencesAsync(Defaults with { TrayAction = TrayAction.ArrangeNew });
            Assert.Equal(TrayAction.ArrangeNew, tray.LeftClick());
            tray.Press(Defaults.ArrangeNew!);
            Assert.Equal(ArrangeMode.New, engine.LastRequest!.Mode);
            Assert.Equal(failure ? 1 : 0, tray.Messages.Count);
            Assert.False(window.IsVisible);
            shell.Publish(AppShellRequest.OpenPanel);
            Assert.True(window.IsVisible);
            model.EditMonitor(model.Overview!.Tiles[0]);
            var editor = model.Editor!;
            editor.SelectPreset(MonitorPreset.Corners);
            tray.Press(Defaults.ArrangeAll!);
            Assert.Equal(failure ? 1 : 0, tray.Messages.Count);
            window.Close();
            Assert.False(window.IsVisible);
            Assert.False(exited);
            shell.Publish(AppShellRequest.OpenPanel);
            Assert.Same(editor, model.Editor);
            Assert.True(editor.Dirty);
            Assert.Equal(2, engine.Starts);
        }
        finally
        {
            model.CancelEditor();
            tray.Quit();
            window.Close();
            root.Delete(true);
        }
        Assert.True(exited);
    }

    [AvaloniaFact]
    public async Task MissingAndDisabledConfigurationsBlockAllEntryPoints()
    {
        var missing = new MonitorSettings(new("gone", new(-1920, 0, 1920, 1080, Pixels)), true,
            MonitorPreset.Full, 1920, 1080);
        foreach (var enabled in new[] { true, false })
        {
            using var f = new Fixture(new([missing with { Enabled = enabled }], Defaults));
            Assert.Contains(enabled ? "connected" : "No monitors enabled", f.Model.PrivateFeedback);
            Assert.Equal(f.Model.PrivateFeedback, ToolTip.GetTip(f.Window.ArrangeAll));
            f.Click(f.Window.WindowsTab);
            Assert.True(f.Window.UnavailableSection.IsVisible);
            Assert.Equal(enabled ? "No enabled monitor is connected." : "No monitors enabled.", f.Window.OverviewStatus.Text);
            Assert.False(f.Model.ArrangeAllCommand.CanExecute(null));
            f.Shell.Publish(AppShellRequest.ArrangeAll);
            await f.Window.HandleShortcutAsync(Defaults.ArrangeNew!);
            Assert.Equal(0, f.Engine.Starts);
        }
    }

    [AvaloniaFact]
    public async Task ReleasedAndPartialResultsRemainDistinct()
    {
        using var released = new Fixture(outcome: S08Released);
        await released.Model.ArrangeNewCommand.ExecuteAsync(null);
        Assert.Contains("released", released.Model.PrivateFeedback);
        using var partial = new Fixture(outcome: S08Failed with { Counts = new(0, 1, 1, 0, 0),
            Windows = [.. S08Completed.Windows, .. S08Failed.Windows] });
        await partial.Model.ArrangeAllCommand.ExecuteAsync(null);
        Assert.Contains("1 arranged, 1 failed", partial.Model.PrivateFeedback);
        Assert.Contains("Client 2", partial.Model.Observations);
    }

    [Fact]
    public void LogsRotateWithoutRawReasonsOrIdentities()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var logs = new LocalDiagnostics(root.FullName, 180);
            logs.Record(S08Completed, S01, false);
            Assert.Empty(root.GetFiles("*", SearchOption.AllDirectories));
            logs.Record(S08Failed, S01, false);
            for (var i = 0; i < 5; i++) logs.Record(S08Failed, S01, true);
            var files = root.GetFiles("*", SearchOption.AllDirectories);
            Assert.Equal(2, files.Length);
            var text = string.Join("", files.Select(file => File.ReadAllText(file.FullName)));
            Assert.Contains("observed=", text);
            Assert.DoesNotContain("Synthetic", text);
            Assert.DoesNotContain("Twin", text);
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public async Task SecondLaunchSignalsTheExistingInstance()
    {
        var name = "AnchorUp-test-" + Guid.NewGuid().ToString("N");
        using var instance = Assert.IsType<SingleInstance>(SingleInstance.Acquire(name));
        var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var listening = instance.ListenAsync(() => signal.TrySetResult());
        using var second = SingleInstance.Acquire(name);
        Assert.Null(second);
        await signal.Task.WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);
        instance.Dispose();
        await listening;
    }
}

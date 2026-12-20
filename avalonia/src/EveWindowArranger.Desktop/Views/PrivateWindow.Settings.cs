using System.Diagnostics;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Desktop.ViewModels;
using EveWindowArranger.Desktop.Platform;

namespace EveWindowArranger.Desktop.Views;

public sealed partial class PrivateWindow
{
    private bool _syncSettings;
    private bool? _recordAll;
    private string _allError = "", _newError = "";
    private TaskCompletionSource<int>? _answer;
    private static readonly TrayAction[] Actions = [TrayAction.ArrangeAll, TrayAction.ArrangeNew, TrayAction.OpenPanel];
    internal bool Recording => _recordAll.HasValue;
    internal bool ModalOpen => Modal.IsVisible;
    private AppPreferences Preferences => _model.Draft.Preferences;
    private string? _releaseUrl;
    internal Func<Task<ReleaseCheck>> CheckReleases { get; set; } = () =>
        ReleaseCheck.RunAsync(Version.Parse(typeof(PrivateWindow).Assembly.GetName().Version!.ToString(3)));

    internal async Task CheckUpdatesAsync(bool startup)
    {
        if ((startup && !Preferences.CheckForUpdatesOnStartup) || !CheckUpdates.IsEnabled) return;
        CheckUpdates.IsEnabled = false;
        ViewRelease.IsVisible = false;
        UpdateStatus.Text = "Checking GitHub…";
        var result = await CheckReleases();
        UpdateStatus.Text = result.Message;
        _releaseUrl = result.ReleaseUrl;
        ViewRelease.IsVisible = _releaseUrl is not null;
        SettingsTab.Content = _releaseUrl is null ? "Settings" : "Settings •";
        CheckUpdates.IsEnabled = true;
    }

    private void InitializeSettings()
    {
        TrayChoice.ItemsSource = new[] { "Arrange all", "Arrange new", "Open Anchor Up App" };
        TrayChoice.SelectionChanged += async (_, _) =>
        {
            if (!_syncSettings && TrayChoice.SelectedIndex >= 0)
                await Apply(Preferences with { TrayAction = Actions[TrayChoice.SelectedIndex] });
        };
        Logging.Click += async (_, _) => await Apply(Preferences with { DetailedLogging = Logging.IsChecked == true });
        Startup.Click += async (_, _) => await Apply(Preferences with { StartWithWindows = Startup.IsChecked == true });
        StartupCheck.Click += async (_, _) => await Apply(Preferences with { CheckForUpdatesOnStartup = StartupCheck.IsChecked == true });
        CheckUpdates.Click += async (_, _) => await CheckUpdatesAsync(false);
        ViewRelease.Click += (_, _) => { if (_releaseUrl is not null) OpenExternal(_releaseUrl, false); };
        RecordAll.Click += (_, _) => Record(true);
        RecordNew.Click += (_, _) => Record(false);
        RecordAll.LostFocus += (_, _) => { if (_recordAll == true) StopRecording(); };
        RecordNew.LostFocus += (_, _) => { if (_recordAll == false) StopRecording(); };
        Deactivated += (_, _) => StopRecording();
        ClearAll.Click += async (_, _) => await ChangeChord(true, Preferences.ArrangeAll is null ? AppPreferences.Default.ArrangeAll : null);
        ClearNew.Click += async (_, _) => await ChangeChord(false, Preferences.ArrangeNew is null ? AppPreferences.Default.ArrangeNew : null);
        LayoutsReset.Click += async (_, _) =>
        {
            if (await Ask("Reset all monitor layouts?", "Every saved monitor, preset, size and order is cleared, and adaptive defaults take over again. This cannot be undone. Open clients are not moved.", "Reset") == 1)
                await _model.ResetLayoutsAsync();
        };
        AppReset.Click += async (_, _) =>
        {
            if (await Ask("Reset application settings?", "Every application setting returns to its default. Monitor layouts are not affected.", "Reset") == 1)
                await Apply(AppPreferences.Default);
        };
        Recover.Click += async (_, _) =>
        {
            if (_model.PendingRecovery is { } pending) await OfferRecovery(pending);
            else await _model.ReloadOverviewAsync();
        };
        Folder.Click += (_, _) => OpenExternal(_model.SettingsDirectory, true);
        LicenseLink.Click += (_, _) => OpenExternal(Path.Combine(AppContext.BaseDirectory, "LICENSE.txt"), false);
        var notices = Path.Combine(AppContext.BaseDirectory, "THIRD-PARTY-NOTICES.txt");
        NoticesLink.IsVisible = File.Exists(notices);
        NoticesLink.Click += (_, _) => OpenExternal(notices, false);
        Project.Click += (_, _) => OpenExternal("https://github.com/Jed-Tech/anchor-up#readme", false);
        Details.Click += async (_, _) => await Ask("Client results", _model.Observations, null);
        Dismiss.Click += (_, _) => _answer?.TrySetResult(0);
        Scrim.PointerPressed += (_, _) => _answer?.TrySetResult(0);
        Confirm.Click += (_, _) => _answer?.TrySetResult(1);
        Discard.Click += (_, _) => _answer?.TrySetResult(2);
        Closed += (_, _) => _answer?.TrySetResult(0);
        AddHandler(KeyDownEvent, CaptureKey, RoutingStrategies.Tunnel);
        AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (Recording && !(_recordAll == true ? RecordAll : RecordNew).IsPointerOver) StopRecording();
        }, RoutingStrategies.Tunnel);
        _model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(_model.Draft) or nameof(_model.OverviewBusy) or nameof(_model.Observations))
                SyncSettings();
        };
        _model.OverviewChanged += SyncSettings;
        _model.Notice += message =>
        {
            if (IsVisible && _model.PendingRecovery is { } pending) _ = OfferRecovery(pending);
        };
        Opened += (_, _) =>
        {
            if (_model.PendingRecovery is { } pending && !ModalOpen) _ = OfferRecovery(pending);
        };
        SyncSettings();
    }

    private async Task OfferRecovery(SettingsResult pending)
    {
        if (await Ask("Reset incompatible or damaged settings?", string.Join(" ", pending.Issues) +
            " Anchor Up will preserve the original file before restoring defaults.", "Reset") == 1)
            await _model.RecoverAsync(pending);
    }

    private async void OpenExternal(string target, bool directory)
    {
        try
        {
            if (directory) Directory.CreateDirectory(target);
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Failed?.Invoke(Failure.ExternalLink);
            await Ask("Could not open " + (directory ? "settings folder" : "project link"), ex.Message, null);
        }
    }

    private void SyncSettings()
    {
        _syncSettings = true;
        try
        {
            var p = Preferences;
            TrayChoice.SelectedIndex = Array.IndexOf(Actions, p.TrayAction);
            Logging.IsChecked = p.DetailedLogging;
            Startup.IsChecked = p.StartWithWindows;
            StartupCheck.IsChecked = p.CheckForUpdatesOnStartup;
            StartupCheck.IsEnabled = _model.CanChangePreferences;
            Details.IsVisible = _model.Observations.Length != 0;
            foreach (var control in new Control[] { TrayChoice, Logging, Startup, LayoutsReset, AppReset, RecordAll, RecordNew, ClearAll, ClearNew })
                control.IsEnabled = _model.CanChangePreferences;
            Recover.IsVisible = !_model.CanChangePreferences && !_model.OverviewBusy && _model.Editor is null;
            Recover.Content = _model.PendingRecovery is null ? "Retry" : "Review reset…";
            Field(true, RecordAll, ClearAll, NoteAll, p.ArrangeAll, _allError);
            Field(false, RecordNew, ClearNew, NoteNew, p.ArrangeNew, _newError);
            if (Discard.IsVisible) Confirm.IsEnabled = _model.CanSaveEditor;
        }
        finally { _syncSettings = false; }
    }

    private void Field(bool all, Button field, Button clear, TextBlock note, ShortcutChord? chord, string error)
    {
        var action = all ? "Arrange all" : "Arrange new";
        field.Content = _recordAll == all ? "Press shortcut…" : WorkflowViewModel.DescribeShortcut(chord);
        field.Classes.Set("recording", _recordAll == all);
        clear.Content = chord is null ? "↺" : "×";
        AutomationProperties.SetName(field, $"{action} shortcut, {field.Content}");
        AutomationProperties.SetName(clear, (chord is null ? "Restore default " : "Clear ") + action + " shortcut");
        note.Classes.Set("invalid", error.Length > 0);
        note.Text = error.Length > 0 ? error : _model.Registrations?.Unavailable(chord) == true
            ? "Unavailable right now — saved shortcut kept." : "";
        AutomationProperties.SetHelpText(field, note.Text);
    }

    private void Record(bool all)
    {
        (all ? RecordAll : RecordNew).Focus();
        _recordAll = all;
        _allError = _newError = "";
        SyncSettings();
    }

    private void StopRecording()
    {
        if (!Recording) return;
        _recordAll = null;
        _allError = _newError = "";
        SyncSettings();
    }

    private async void CaptureKey(object? sender, KeyEventArgs e)
    {
        if (ModalOpen && e.Key == Key.Escape) { e.Handled = true; _answer?.TrySetResult(0); return; }
        if (_recordAll is not { } all) return;
        e.Handled = true;
        if (e.Key == Key.Escape) { StopRecording(); return; }
        if (e.Key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift) return;
        var mods = e.KeyModifiers;
        var modifiers = (mods.HasFlag(KeyModifiers.Control) ? ShortcutModifiers.Control : 0) |
            (mods.HasFlag(KeyModifiers.Shift) ? ShortcutModifiers.Shift : 0) |
            (mods.HasFlag(KeyModifiers.Alt) ? ShortcutModifiers.Alt : 0);
        var key = e.Key switch
        {
            Key.Return => "ENTER", Key.Back => "BACKSPACE", Key.Prior => "PAGEUP", Key.Next => "PAGEDOWN",
            >= Key.D0 and <= Key.D9 => (e.Key - Key.D0).ToString(),
            Key.OemComma => ",", Key.OemPeriod => ".", Key.OemMinus => "-", Key.OemPlus => "=",
            Key.Oem1 => ";", Key.Oem2 => "/", Key.Oem3 => "`", Key.Oem4 => "[", Key.Oem5 => "\\",
            Key.Oem6 => "]", Key.Oem7 => "'", _ => e.Key.ToString()
        };
        ShortcutChord chord;
        try { chord = new(modifiers, mods.HasFlag(KeyModifiers.Meta) ? "" : key); }
        catch (ArgumentException) { Error(all, "Needs Ctrl/Alt or an F-key. Esc cancels."); return; }
        await ChangeChord(all, chord);
    }

    // Windows consumes registered chords before the focused control sees them.
    internal async Task HandleShortcutAsync(ShortcutChord chord)
    {
        if (_recordAll is { } all) { await ChangeChord(all, chord); return; }
        if (chord == Preferences.ArrangeAll) _model.InvokeArrangement(true);
        else if (chord == Preferences.ArrangeNew) _model.InvokeArrangement(false);
    }

    private void Error(bool all, string message)
    {
        if (all) _allError = message; else _newError = message;
        SyncSettings();
    }

    private async Task ChangeChord(bool all, ShortcutChord? chord)
    {
        if (chord is not null && chord == (all ? Preferences.ArrangeNew : Preferences.ArrangeAll))
        {
            Error(all, "Already used by the other shortcut.");
            return;
        }
        var listening = Recording;
        StopRecording();
        if (!await Apply(all ? Preferences with { ArrangeAll = chord } : Preferences with { ArrangeNew = chord }))
        {
            if (listening && IsActive && _page == 2) Record(all);
            Error(all, _model.SettingsFeedback.StartsWith("Shortcut unavailable") ? "Shortcut unavailable. Try another." : "Could not save shortcut.");
        }
    }

    private async Task<bool> Apply(AppPreferences preferences)
    {
        _allError = _newError = "";
        var result = await _model.ChangePreferencesAsync(preferences);
        SyncSettings();
        return result;
    }

    private async Task<int> Ask(string title, string text, string? action, bool exit = false)
    {
        if (ModalOpen) return 0;
        StopRecording();
        var previous = FocusManager?.GetFocusedElement();
        _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Question.Text = title;
        Explanation.Text = text;
        Dismiss.Content = action is null ? "Close" : "Cancel";
        Confirm.Content = action;
        Confirm.IsVisible = action is not null;
        Discard.IsVisible = exit;
        var editor = _model.Editor;
        void CheckSave() => Confirm.IsEnabled = !exit || _model.CanSaveEditor;
        CheckSave();
        if (editor is not null) editor.Changed += CheckSave;
        NavigationShell.IsEnabled = EditorHost.IsEnabled = false;
        Modal.IsVisible = true;
        Dismiss.Focus(NavigationMethod.Tab);
        var answer = await _answer.Task;
        if (editor is not null) editor.Changed -= CheckSave;
        Modal.IsVisible = false;
        NavigationShell.IsEnabled = EditorHost.IsEnabled = true;
        previous?.Focus();
        _answer = null;
        return answer;
    }

    internal async Task<bool> AllowExitAsync()
    {
        if (ModalOpen) { Restore(); return false; }
        if (_model.OverviewBusy || _model.IsBusy)
        {
            Restore();
            await Ask("Anchor Up is busy", "Wait for the current operation to finish or cancel the arrangement before exiting.", null);
            return false;
        }
        if (_model.Editor is not { Dirty: true }) return true;
        Restore();
        var answer = await Ask("Unsaved monitor layout", "Save changes to this monitor before exiting?", "Save and exit", true);
        if (answer == 2) { _model.CancelEditor(); return true; }
        return answer == 1 && await _model.SaveEditorAsync();
    }

    internal void Restore()
    {
        if (!IsVisible) Show();
        if (WindowState == Avalonia.Controls.WindowState.Minimized) WindowState = Avalonia.Controls.WindowState.Normal;
        Activate();
    }
}

using EveWindowArranger.Core.Configuration;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Desktop.Platform;

namespace EveWindowArranger.Desktop.ViewModels;

public sealed partial class WorkflowViewModel
{
    internal PreferenceBindings? Registrations { get; init; }
    internal SettingsResult? PendingRecovery { get; private set; }
    internal bool CanChangePreferences => !_disposed && !_saving && _storageIssue is null && Editor is null;
    internal string SettingsDirectory => _storageRoot;
    internal event Action<string>? Notice;
    internal event Action<string>? Problem;
    internal event Action<BatchOutcome>? Finished;

    private void Loaded(SettingsResult result)
    {
        PendingRecovery = result.CanConfirmReset ? result : null;
        if (result.Status is not (SettingsStatus.Valid or SettingsStatus.Absent))
        {
            _storageIssue = DescribeSettings(result, "");
            SettingsFeedback = _storageIssue;
            Notice?.Invoke(SettingsFeedback);
            return;
        }
        _storageIssue = null;
        var next = result.Settings ?? AppSettingsV2.Default;
        if (_settingsLoaded) _engine.ApplyReset(SessionReset.AfterCommit(Draft, next));
        Draft = next;
        _savedPreferences = next.Preferences;
        _settingsLoaded = true;
        OverviewMessage = string.Join(" ", result.Issues);
        SettingsFeedback = (OverviewMessage + " " + Registrations?.Load(next.Preferences)).Trim();
        _startupNotice = SettingsFeedback;
        if (SettingsFeedback.Length != 0) Notice?.Invoke(SettingsFeedback);
    }

    private string _startupNotice = "";
    private bool _settingsLoaded;
    internal async Task RecoverAsync(SettingsResult prompt)
    {
        if (!ReferenceEquals(PendingRecovery, prompt) || _store is not JsonSettingsStore store) return;
        await RunOverviewAsync(async () =>
        {
            var result = await store.ConfirmResetAsync(_storageRoot, prompt, _lifetime.Token);
            if (!_disposed) Loaded(result);
        });
    }

    internal Task<bool> ChangePreferencesAsync(AppPreferences preferences) =>
        PublishSettingsAsync(Draft with { Preferences = preferences });

    internal Task<bool> ResetLayoutsAsync() => PublishSettingsAsync(Draft.ResetMonitorLayouts());

    private async Task<bool> PublishSettingsAsync(AppSettingsV2 next)
    {
        if (!CanChangePreferences) return false;
        if (next.Preferences.ArrangeAll is { } all && all == next.Preferences.ArrangeNew)
        {
            SettingsFeedback = "Already used by the other shortcut.";
            return false;
        }
        var saved = false;
        await RunOverviewAsync(async () =>
        {
            Task<SettingsResult> Save() => _store.SaveAsync(_storageRoot, next, _lifetime.Token);
            if (Registrations is not null && next.Preferences != _savedPreferences)
                (saved, SettingsFeedback) = await Registrations.ChangeAsync(next.Preferences, Save);
            else
            {
                var result = await Save();
                saved = result.Status == SettingsStatus.Valid;
                SettingsFeedback = saved ? "" : DescribeSettings(result, "");
            }
            if (saved)
            {
                _engine.ApplyReset(SessionReset.AfterCommit(Draft, next));
                _savedPreferences = next.Preferences;
                Draft = next;
            }
            if (SettingsFeedback.Length > 0) Notice?.Invoke(SettingsFeedback);
        });
        return saved;
    }
}

using System.Collections.Immutable;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Desktop.Platform;

namespace EveWindowArranger.Desktop.ViewModels;

public sealed partial class WorkflowViewModel
{
    private bool _overviewStarted;
    private bool _pendingTopology;
    private string? _storageIssue;
    internal TimeProvider Clock { get; init; } = TimeProvider.System;
    internal MonitorOverview? Overview { get; private set; }
    internal string OverviewMessage { get; private set; } = "";
    public bool OverviewBusy => _saving;
    internal bool CanEditOverview => Editor is null && !_saving && _displayReadIssue is null && _storageIssue is null &&
        Overview is { Problem: null };
    internal event Action? OverviewChanged;
    internal event Action<MonitorTile>? EditMonitorRequested;

    internal void EditMonitor(MonitorTile tile)
    {
        if (!CanEditOverview || !tile.Display.IsAvailable || !Overview!.Tiles.Contains(tile)) return;
        Editor = new MonitorDraft(tile, Snapshot);
        EditMonitorRequested?.Invoke(tile);
    }

    private MonitorOverview CurrentOverview() =>
        new(Snapshot, Draft.Monitors, DateOnly.FromDateTime(Clock.GetUtcNow().UtcDateTime));

    internal async Task StartOverviewAsync()
    {
        if (_overviewStarted) return;
        _overviewStarted = true;
        if (_layouts is null && Recipe.MonitorBindings.IsEmpty)
            await ReloadOverviewAsync();
        else
            await ReconcileAsync();
    }

    internal async Task ReloadOverviewAsync()
    {
        if (_saving || _disposed) return;
        await RunOverviewAsync(async () =>
        {
            _storageIssue = "Reading settings…";
            UpdatePreview();
            var result = await _store.LoadAsync(_storageRoot, _lifetime.Token);
            if (_disposed) return;
            if (result.Status is not (SettingsStatus.Absent or SettingsStatus.Valid))
            {
                _storageIssue = DescribeSettings(result, "");
                return;
            }
            _storageIssue = null;
            Draft = result.Settings ?? AppSettingsV2.Default;
            _savedPreferences = Draft.Preferences;
            OverviewMessage = string.Join(" ", result.Issues);
            if (OverviewMessage.Length > 0) SettingsFeedback = OverviewMessage;
            if (await RefreshDisplayEvidenceAsync()) await RecordTransitionsAsync();
        });
    }

    private void TopologyChanged()
    {
        if (_shell is WorkflowShellAdapter adapter) adapter.HideLabels();
        if (!_overviewStarted) return;
        RefreshEditor();
        if (_saving) _pendingTopology = true;
        else _ = ReconcileAsync();
    }

    internal Task ReconcileAsync() => RunOverviewAsync(RecordTransitionsAsync);

    private async Task RecordTransitionsAsync()
    {
        if (_displayReadIssue is not null || _storageIssue is not null) return;
        var overview = CurrentOverview();
        if (overview.DatesChanged)
            await CommitMonitorsAsync(overview.DatedRecords);
    }

    internal Task ChangeOrderAsync(MonitorTile tile, int rank)
    {
        if (!CanEditOverview || rank == tile.Rank || !Overview!.Tiles.Contains(tile)) return Task.CompletedTask;
        var snapshot = Snapshot;
        var current = Overview;
        return RunOverviewAsync(async () =>
        {
            if (!await RefreshDisplayEvidenceAsync()) return;
            if (snapshot.Revision != Snapshot.Revision)
            {
                OverviewMessage = "Displays changed. Review the updated order.";
                return;
            }
            await CommitMonitorsAsync(current.ChangeOrder(tile, rank));
        });
    }

    internal Task ConfirmForgetAsync(ForgetRequest request)
    {
        if (!CanEditOverview) return Task.CompletedTask;
        return RunOverviewAsync(async () =>
        {
            // The confirmation can remain open during a file or topology change.
            // Validate against the durable records as well as the fresh display read.
            var stored = await _store.LoadAsync(_storageRoot, _lifetime.Token);
            if (_disposed) return;
            if (stored.Status is not (SettingsStatus.Valid or SettingsStatus.Absent))
            {
                _storageIssue = DescribeSettings(stored, "");
                return;
            }
            var actual = stored.Settings ?? AppSettingsV2.Default;
            if (actual.Monitors is not { } records || Draft.Monitors is not { } expected ||
                !records.SequenceEqual(expected) || actual.Preferences != _savedPreferences || !stored.Issues.IsEmpty)
            {
                _savedPreferences = actual.Preferences;
                Draft = actual;
                OverviewMessage = DescribeSettings(stored, "Settings changed. Review the updated list.");
                await RecordTransitionsAsync();
                return;
            }
            if (!await RefreshDisplayEvidenceAsync()) return;
            var current = CurrentOverview();
            if (current.Forget(request) is { } remaining)
                await CommitMonitorsAsync(remaining);
            else
            {
                OverviewMessage = "Unavailable monitors changed. Review the updated list.";
                await RecordTransitionsAsync();
            }
        });
    }

    private async Task<bool> CommitMonitorsAsync(ImmutableArray<MonitorSettings> monitors, CancellationToken? token = null)
    {
        var before = Draft with { Preferences = _savedPreferences };
        var next = before with { Monitors = monitors };
        var result = await _store.SaveAsync(_storageRoot, next, token ?? _lifetime.Token);
        if (_disposed) return false;
        if (result.Status != SettingsStatus.Valid)
        {
            OverviewMessage = DescribeSettings(result, "");
            return false;
        }
        _engine.ApplyReset(SessionReset.AfterCommit(before, next));
        Draft = Draft with { Monitors = monitors };
        return true;
    }

    private async Task RunOverviewAsync(Func<Task> action)
    {
        if (_disposed || _saving) return;
        _saving = true;
        UpdateSettingsActions();
        OverviewMessage = "";
        try
        {
            _pendingTopology = false;
            await action();
            while (!_disposed && _pendingTopology)
            {
                _pendingTopology = false;
                await RecordTransitionsAsync();
            }
        }
        catch (OperationCanceledException) when (_disposed) { }
        finally
        {
            _saving = false;
            if (!_disposed)
            {
                UpdateSettingsActions();
                UpdatePreview();
                Overview = _displayReadIssue is null && _storageIssue is null ? CurrentOverview() : null;
                OverviewMessage = _displayReadIssue ?? _storageIssue ?? Overview?.Problem ?? OverviewMessage;
                OverviewChanged?.Invoke();
            }
        }
    }
}

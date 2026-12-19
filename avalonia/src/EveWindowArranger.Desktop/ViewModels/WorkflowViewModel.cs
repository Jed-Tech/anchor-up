using EveWindowArranger.Core.Layouts;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.ComponentModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Windows.Displays;

namespace EveWindowArranger.Desktop.ViewModels;

public sealed record WorkflowPreset(string Name, LayoutDefinition Layout);
public sealed record WorkflowRecipe(LayoutDefinition Layout, ImmutableArray<EvidenceBinding> MonitorBindings);
public sealed record DisplayChoice(DisplayDescriptor Display)
{
    public string Label => Display.FriendlyName is { Length: > 0 } name
        ? $"{name} ({Display.Id.Value})"
        : Display.Id.Value;
}

public sealed partial class WorkflowViewModel : ObservableObject, IDisposable
{
    private readonly IDisplaySource _displays;
    private readonly IMonitorBindingResolver _bindings;
    private readonly ILayoutResolver? _layouts;
    private readonly Func<DisplaySnapshot, ImmutableArray<WindowConstraints>> _constraints;
    private readonly IArrangementEngine _engine;
    private readonly ISettingsStore _store;
    private readonly string _storageRoot;
    private readonly IAppShellAdapter _shell;
    private readonly bool _requireExplicitAssignment;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly IDisposable _displaySubscription;
    private readonly ConcurrentQueue<Action> _displayNotifications = new();
    private readonly IDisposable _engineSubscription;
    private readonly IDisposable _shellSubscription;
    private readonly Dictionary<string, DisplayId> _sessionSelections = new(StringComparer.Ordinal);
    private ArrangementIntent? _request;
    private string? _displayReadIssue;
    private long _displayAvailabilityVersion;
    private bool _starting;
    private bool _saving;
    private bool _disposed;
    private AppPreferences _savedPreferences;

    [ObservableProperty] private AppSettingsV2 _draft;
    public WorkflowRecipe Recipe { get; private set; }
    [ObservableProperty] private DisplaySnapshot _snapshot;
    [ObservableProperty] private LayoutResolution? _preview;
    [ObservableProperty] private string _previewSummary = "";
    [ObservableProperty] private ImmutableArray<DisplayChoice> _displayChoices = [];
    [ObservableProperty] private ImmutableArray<string> _bindingChoices = [];
    [ObservableProperty] private ImmutableArray<string> _positionChoices = [];
    [ObservableProperty] private DisplayChoice? _selectedDisplay;
    [ObservableProperty] private string? _selectedBinding;
    [ObservableProperty] private int _selectedPosition = -1;
    [ObservableProperty] private WorkflowPreset? _selectedPreset;
    [ObservableProperty] private string _status = "Ready.";
    [ObservableProperty] private string _privateFeedback = "Ready.";
    public bool PrivateFeedbackIsError => _blocked is not null || PrivateFeedback.Contains("failed") || PrivateFeedback.StartsWith("Could not");
    private string? _blocked;
    private string _observations = "";
    public string Observations { get => _observations; private set => SetProperty(ref _observations, value); }

    private void Blocked(string? message)
    {
        var previous = _blocked;
        _blocked = message;
        if (message is not null) PrivateFeedback = message;
        else if (previous is not null) PrivateFeedback = "Ready.";
    }

    internal void InvokeArrangement(bool all)
    {
        var command = all ? ArrangeAllCommand : ArrangeNewCommand;
        if (command.CanExecute(null)) command.Execute(null);
        else
        {
            PrivateFeedback = IsBusy ? "Already arranging clients." : _blocked ?? "Review monitor settings in Windows.";
            Problem?.Invoke(PrivateFeedback);
        }
    }
    partial void OnPrivateFeedbackChanged(string value) => OnPropertyChanged(nameof(PrivateFeedbackIsError));
    [ObservableProperty] private string _settingsFeedback = "";
    [ObservableProperty] private string _shellStatus = "";
    [ObservableProperty] private bool _shellActive;

    public WorkflowViewModel(AppSettingsV2 initial, WorkflowRecipe recipe, DisplaySnapshot snapshot, IEnumerable<WorkflowPreset> presets,
        IDisplaySource displays, IMonitorBindingResolver bindings, ILayoutResolver? layouts,
        Func<DisplaySnapshot, ImmutableArray<WindowConstraints>> constraints, IArrangementEngine engine,
        ISettingsStore store, string storageRoot, IAppShellAdapter shell,
        bool requireExplicitAssignment = false)
    {
        _draft = initial;
        _savedPreferences = initial.Preferences;
        Recipe = recipe;
        _snapshot = snapshot;
        if (snapshot.Displays.IsEmpty) _displayReadIssue = "Display information is unavailable.";
        Presets = [.. presets];
        _displays = displays;
        _bindings = bindings;
        _layouts = layouts;
        _constraints = constraints;
        _engine = engine;
        _store = store;
        _storageRoot = storageRoot;
        _shell = shell;
        _requireExplicitAssignment = requireExplicitAssignment;

        _selectedPreset = Presets.FirstOrDefault(preset => preset.Layout.PresetId == recipe.Layout.PresetId);
        UpdateDisplays();
        UpdateRecipe();
        _displaySubscription = displays is WindowsDisplaySource windowsDisplays
            ? windowsDisplays.Subscribe(next => QueueDisplayNotification(() => AcceptSnapshot(next)),
                () => QueueDisplayNotification(HandleDisplayUnavailable))
            : displays.Subscribe(next => OnUi(() => AcceptSnapshot(next)));
        _engineSubscription = engine.Subscribe(
            progress => OnUi(() =>
            {
                Status = $"{progress.Evidence}: {progress.Status}. {progress.Counts.Pending} pending.";
                UpdateActions();
            }),
            outcome => Dispatcher.UIThread.Post(() =>
            {
                if (_disposed)
                    return;
                Report(outcome);
                UpdateActions();
            }));
        _shellSubscription = shell.Subscribe(request => OnUi(() => HandleShellRequest(request)));
    }

    public ImmutableArray<WorkflowPreset> Presets { get; }
    public TrayAction[] TrayActions { get; } = Enum.GetValues<TrayAction>();
    public bool IsBusy => _starting || _engine.ReadState().ActiveBatch is not null;
    internal event Action? DisplayError;
    public event Action? ShowPanelRequested;
    public event Action? HidePanelRequested;

    public TrayAction DefaultTrayAction
    {
        get => Draft.Preferences.TrayAction;
        set => Draft = Draft with { Preferences = Draft.Preferences with { TrayAction = value } };
    }

    public bool DetailedLogging
    {
        get => Draft.Preferences.DetailedLogging;
        set => Draft = Draft with { Preferences = Draft.Preferences with { DetailedLogging = value } };
    }

    public string ShortcutSummary =>
        $"Arrange all: {DescribeShortcut(Draft.Preferences.ArrangeAll)}{Environment.NewLine}" +
        $"Arrange new: {DescribeShortcut(Draft.Preferences.ArrangeNew)}";

    partial void OnDraftChanged(AppSettingsV2 value)
    {
        OnPropertyChanged(nameof(DefaultTrayAction));
        OnPropertyChanged(nameof(DetailedLogging));
        OnPropertyChanged(nameof(ShortcutSummary));
    }

    partial void OnSelectedPresetChanged(WorkflowPreset? value)
    {
        if (value is null)
            return;
        var newBindings = value.Layout.Positions.Select(position => position.BindingId).Distinct()
            .Where(id => Recipe.MonitorBindings.All(binding => binding.Id != id));
        Recipe = Recipe with
        {
            Layout = value.Layout,
            MonitorBindings = [.. Recipe.MonitorBindings, .. newBindings.Select(id => new EvidenceBinding(id, new()))]
        };
        UpdateRecipe();
    }

    partial void OnSelectedPositionChanged(int value)
    {
        EarlierCommand.NotifyCanExecuteChanged();
        LaterCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedBindingChanged(string? value) => AssignDisplayCommand.NotifyCanExecuteChanged();
    partial void OnSelectedDisplayChanged(DisplayChoice? value) => AssignDisplayCommand.NotifyCanExecuteChanged();

    private bool CanAssignDisplay() => !Recipe.MonitorBindings.IsEmpty && _displayReadIssue is null && SelectedBinding is not null &&
        SelectedDisplay is { Display.IsAvailable: true } selected && DisplayChoices.Contains(selected);

    [RelayCommand(CanExecute = nameof(CanAssignDisplay))]
    private void AssignDisplay()
    {
        if (!CanAssignDisplay())
            return;

        _sessionSelections[SelectedBinding!] = SelectedDisplay!.Display.Id;
        UpdatePreview();
    }

    private bool CanEarlier() => SelectedPosition > 0;
    private bool CanLater() => SelectedPosition >= 0 && SelectedPosition < Recipe.Layout.Positions.Length - 1;

    [RelayCommand(CanExecute = nameof(CanEarlier))]
    private void Earlier() => MovePosition(-1);

    [RelayCommand(CanExecute = nameof(CanLater))]
    private void Later() => MovePosition(1);

    private void MovePosition(int offset)
    {
        var current = SelectedPosition;
        var next = current + offset;
        var layout = Recipe.Layout;
        var order = layout.Positions.ToBuilder();
        (order[current], order[next]) = (order[next], order[current]);
        Recipe = Recipe with
        {
            Layout = new(layout.PresetId, layout.Parameters, order.ToImmutable(), layout.Overflow, layout.Overlap)
        };
        UpdateRecipe();
        SelectedPosition = next;
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await RefreshDisplayEvidenceAsync();
    }

    [RelayCommand]
    private async Task IdentifyAsync()
    {
        if (!await RefreshDisplayEvidenceAsync())
        {
            if (!_disposed)
                ShellStatus = _displayReadIssue ?? "Display identification is unavailable.";
            return;
        }
        var result = await _shell.IdentifyAsync(Snapshot, _lifetime.Token);
        ShellStatus = DescribeShell(result);
        if (_overviewStarted && result.Status != OperationStatus.Succeeded)
        {
            OverviewMessage = ShellStatus;
            DisplayError?.Invoke();
            OverviewChanged?.Invoke();
        }
    }

    private bool CanActivateShell() => !ShellActive;

    [RelayCommand(CanExecute = nameof(CanActivateShell))]
    private async Task ActivateShellAsync()
    {
        try { SettingsJson.Write(Draft); }
        catch (ArgumentException error)
        {
            ShellStatus = error.Message;
            return;
        }

        var result = await _shell.ActivateAsync(Draft.Preferences, _lifetime.Token);
        ShellStatus = DescribeShell(result);
        ShellActive = result.Status == OperationStatus.Succeeded;
        HideToTrayCommand.NotifyCanExecuteChanged();
        ActivateShellCommand.NotifyCanExecuteChanged();
    }

    private bool CanHideToTray() => ShellActive;

    [RelayCommand(CanExecute = nameof(CanHideToTray))]
    private void HideToTray() => HidePanelRequested?.Invoke();

    private bool CanChangeStoredSettings() => !_saving;

    [RelayCommand(CanExecute = nameof(CanChangeStoredSettings))]
    private async Task LoadSettingsAsync()
    {
        _saving = true;
        UpdateSettingsActions();
        try
        {
            var draft = Draft;
            var result = await _store.LoadAsync(_storageRoot, _lifetime.Token);
            if (result.Status == SettingsStatus.Valid && result.Settings is { } loaded)
            {
                if (!ReferenceEquals(draft, Draft))
                {
                    SettingsFeedback = "New edits kept. Load settings again to replace them.";
                    return;
                }
                _sessionSelections.Clear();
                _savedPreferences = loaded.Preferences;
                Draft = loaded;
                UpdatePreview();
            }
            SettingsFeedback = DescribeSettings(result, "Settings loaded.");
        }
        finally
        {
            _saving = false;
            UpdateSettingsActions();
            if (_overviewStarted && !_disposed) await ReconcileAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(CanChangeStoredSettings))]
    private async Task SaveSettingsAsync()
    {
        _saving = true;
        UpdateSettingsActions();
        try
        {
            var draft = Draft;
            var current = await _store.LoadAsync(_storageRoot, _lifetime.Token);
            if (current.Status is not (SettingsStatus.Absent or SettingsStatus.Valid))
            {
                SettingsFeedback = DescribeSettings(current, "");
                return;
            }
            var settings = current.Settings is { } existing
                ? WithPanelPreferences(existing, draft.Preferences)
                : draft;
            var result = await _store.SaveAsync(_storageRoot, settings, _lifetime.Token);
            var unchanged = ReferenceEquals(draft, Draft);
            if (result.Status == SettingsStatus.Valid)
            {
                _engine.ApplyReset(SessionReset.AfterCommit(current.Settings ?? AppSettingsV2.Default, settings));
                _savedPreferences = settings.Preferences;
                if (unchanged)
                    Draft = settings;
            }
            SettingsFeedback = DescribeSettings(result with { Issues = current.Issues.AddRange(result.Issues) }, unchanged ?
                "Settings saved." : "Earlier draft saved. The current draft has newer edits.");
        }
        finally
        {
            _saving = false;
            UpdateSettingsActions();
            if (_overviewStarted && !_disposed) await ReconcileAsync();
        }
    }

    private AppSettingsV2 WithPanelPreferences(AppSettingsV2 current, AppPreferences draft) => current with
    {
        Preferences = current.Preferences with
        {
            TrayAction = draft.TrayAction == _savedPreferences.TrayAction ? current.Preferences.TrayAction : draft.TrayAction,
            DetailedLogging = draft.DetailedLogging == _savedPreferences.DetailedLogging
                ? current.Preferences.DetailedLogging : draft.DetailedLogging
        }
    };

    private bool CanArrange() => !IsBusy && _request is not null && Preview?.Status == LayoutStatus.Ready;

    public string ArrangeAllHelp => ArrangementHelp(
        "Arrange every open EVE client, including previously arranged clients.", _savedPreferences.ArrangeAll);
    public string ArrangeNewHelp => ArrangementHelp(
        "Arrange unhandled EVE clients while preserving existing window positions.", _savedPreferences.ArrangeNew);
    public string CancelHelp => "Stop arranging remaining clients. Windows already moved stay in place.";

    private string ArrangementHelp(string description, ShortcutChord? shortcut)
    {
        if (IsBusy) return "Already arranging clients.";
        if (!CanArrange()) return _blocked ?? "Choose a display for each layout position in Windows.";
        if (shortcut is null) return description;
        var status = Registrations?.Unavailable(shortcut) == true ? " (unavailable)" : "";
        return $"{description}{Environment.NewLine}{DescribeShortcut(shortcut)}{status}";
    }

    [RelayCommand(CanExecute = nameof(CanArrange))]
    private Task ArrangeAllAsync() => ArrangeAsync(ArrangeMode.All);

    [RelayCommand(CanExecute = nameof(CanArrange))]
    private Task ArrangeNewAsync() => ArrangeAsync(ArrangeMode.New);

    private async Task ArrangeAsync(ArrangeMode mode)
    {
        if (!CanArrange())
            return;
        var availabilityVersion = _displayAvailabilityVersion;
        _starting = true;
        Observations = "";
        PrivateFeedback = "Arranging clients…";
        UpdateActions();
        try
        {
            if (_engine.ReadState().ActiveBatch is not null)
                return;

            if (_request is null || Preview?.Status != LayoutStatus.Ready)
            {
                Status = "Review display assignments and fit before arranging.";
                return;
            }

            var operation = _engine.StartAsync(new(mode, _request), _lifetime.Token);
            UpdateActions();
            var outcome = await operation;
            if (!_disposed && outcome.DisplayReadFailed && _displayAvailabilityVersion == availabilityVersion)
            {
                _displayAvailabilityVersion++;
                _sessionSelections.Clear();
                _displayReadIssue = outcome.Reason ?? "Display information is unavailable.";
                ClearPreview(_displayReadIssue);
                TopologyChanged();
            }
            Report(outcome);
            if (_disposed) return;
            Finished?.Invoke(outcome);
            var results = outcome.Windows.Select((w, i) =>
                $"Client {i + 1} · {w.Status} · {w.Attempts} attempt(s)" +
                (w.Observed is { } frame ? $" · {DescribeBounds(frame)}" : "") +
                (w.Reason is { } reason ? $" · {reason}" : ""));
            Observations = string.Join("\n", outcome.Reason is { Length: > 0 } summary ? results.Prepend(summary) : results);
            PrivateFeedback = _blocked ?? outcome.Status switch
            {
                BatchStatus.Busy => "Already arranging clients.",
                _ when outcome.Counts.Failed > 0 && outcome.Counts.Completed > 0 =>
                    $"{outcome.Counts.Completed} arranged, {outcome.Counts.Failed} failed. See details.",
                _ when outcome.Counts.Released > 0 && outcome.Counts.Failed == 0 =>
                    $"{outcome.Counts.Released} released after manual movement. See details.",
                BatchStatus.Cancelled => "Arrangement cancelled.",
                BatchStatus.Completed when outcome.Counts.Completed == 0 && outcome.Counts.Failed == 0 && outcome.Counts.Released == 0 && outcome.Counts.Cancelled == 0 => "No clients to arrange.",
                BatchStatus.Completed when outcome.Counts.Failed == 0 && outcome.Counts.Released == 0 && outcome.Counts.Cancelled == 0 => "Arrangement complete.",
                _ => "Could not arrange clients."
            };
            if (outcome.Status is BatchStatus.Failed or BatchStatus.Busy || outcome.Counts.Failed > 0 || outcome.DisplayReadFailed)
                Problem?.Invoke(PrivateFeedback);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Win32Exception error)
        {
            if (!_disposed)
            {
                Status = $"Arrangement could not continue. {error.Message}";
                PrivateFeedback = "Could not arrange clients.";
                Problem?.Invoke(PrivateFeedback);
            }
        }
        finally
        {
            _starting = false;
            if (PrivateFeedback == "Arranging clients…")
                PrivateFeedback = "Could not arrange clients.";
            if (!_disposed)
                UpdateActions();
        }
    }

    private bool CanCancel() => _engine.ReadState().ActiveBatch is not null;

    [RelayCommand(CanExecute = nameof(CanCancel))]
    private async Task CancelAsync()
    {
        if (_engine.ReadState().ActiveBatch is not { } active)
            return;
        var result = await _engine.CancelAsync(active.BatchId, _lifetime.Token);
        if (result.Status != OperationStatus.Succeeded)
        {
            Status = $"{result.Evidence}: Cancel {result.Status}. {result.Reason}".TrimEnd();
            PrivateFeedback = "Could not cancel arrangement.";
            Problem?.Invoke(PrivateFeedback);
        }
    }

    private void QueueDisplayNotification(Action notification)
    {
        _displayNotifications.Enqueue(notification);
        OnUi(() =>
        {
            while (!_disposed && _displayNotifications.TryDequeue(out var next))
                next();
        });
    }

    private void HandleDisplayUnavailable()
    {
        if (_disposed)
            return;
        _displayAvailabilityVersion++;
        _sessionSelections.Clear();
        DisplayError?.Invoke();
        _displayReadIssue = "Display information is unavailable.";
        Status = _displayReadIssue;
        ClearPreview(_displayReadIssue);
        TopologyChanged();
    }

    private void AcceptSnapshot(DisplaySnapshot snapshot)
    {
        if (_disposed || snapshot.Revision < Snapshot.Revision ||
            snapshot.Revision == Snapshot.Revision && _displayReadIssue is null)
            return;
        _sessionSelections.Clear();
        ResumeDisplayReads();
        Snapshot = snapshot;
        UpdateDisplays();
        UpdatePreview();
        TopologyChanged();
    }

    private async Task<bool> RefreshDisplayEvidenceAsync()
    {
        var availabilityVersion = _displayAvailabilityVersion;
        DisplaySnapshot snapshot;
        try
        {
            snapshot = await _displays.GetSnapshotAsync(_lifetime.Token);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { return false; }
        catch (Exception error)
        {
            if (_disposed)
                return false;
            if (_displayAvailabilityVersion != availabilityVersion)
                return _displayReadIssue is null;
            _displayAvailabilityVersion++;
            _sessionSelections.Clear();
            DisplayError?.Invoke();
            _displayReadIssue = $"Display information is unavailable. {error.Message}";
            Status = _displayReadIssue;
            ClearPreview(_displayReadIssue);
            TopologyChanged();
            return false;
        }

        if (_disposed)
            return false;
        if (_displayAvailabilityVersion != availabilityVersion && _displayReadIssue is not null)
            return false;
        if (snapshot.Revision < Snapshot.Revision)
            return _displayReadIssue is null;

        if (snapshot.Revision > Snapshot.Revision ||
            snapshot.Revision == Snapshot.Revision && _displayReadIssue is not null)
            AcceptSnapshot(snapshot);
        else
        {
            ResumeDisplayReads();
            UpdatePreview();
        }
        return true;
    }

    private void ResumeDisplayReads()
    {
        if (_displayReadIssue is { } issue)
        {
            _displayReadIssue = null;
            _displayAvailabilityVersion++;
            if (Status == issue)
                Status = "Ready.";
        }
    }

    private void UpdateDisplays()
    {
        var selected = SelectedDisplay?.Display.Id;
        DisplayChoices = [.. Snapshot.Displays.Select(display => new DisplayChoice(display))];
        SelectedDisplay = DisplayChoices.FirstOrDefault(choice => choice.Display.Id == selected) ??
            DisplayChoices.FirstOrDefault();
    }

    private void UpdateRecipe()
    {
        var selectedBinding = SelectedBinding;
        var selectedPosition = SelectedPosition;
        BindingChoices = [.. Recipe.Layout.Positions.Select(position => position.BindingId).Distinct()];
        SelectedBinding = selectedBinding is not null && BindingChoices.Contains(selectedBinding)
            ? selectedBinding
            : BindingChoices[0];
        PositionChoices = [.. Recipe.Layout.Positions.Select(position => position.Id)];
        SelectedPosition = Math.Clamp(selectedPosition, 0, PositionChoices.Length - 1);
        EarlierCommand.NotifyCanExecuteChanged();
        LaterCommand.NotifyCanExecuteChanged();
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if ((_displayReadIssue ?? _storageIssue) is { } issue)
        {
            ClearPreview(issue);
            return;
        }
        if (_layouts is null && Recipe.MonitorBindings.IsEmpty)
        {
            var saved = Draft.Monitors;
            var resolver = new WindowsMonitorBindingResolver();
            var evidence = saved is { } records
                ? resolver.ResolveSaved([.. records.Select(m => m.Binding)], Snapshot) : [];
            _request = new MonitorIntent(saved);
            var selection = MonitorSelection.Select(Snapshot, saved, evidence);
            Preview = LayoutProjection.Resolve(selection);
            Blocked(selection.Status switch
            {
                SelectionStatus.Ready when Preview.Status == LayoutStatus.Ready => null,
                SelectionStatus.NoEnabled => "No monitors enabled. Configure monitors in Windows.",
                SelectionStatus.NoneConnected => "No enabled monitor is connected. Review Windows.",
                _ => "Check monitor assignments in Windows."
            });
            PreviewSummary = string.Join(Environment.NewLine, Preview.Findings.Select(f => f.Reason)
                .Concat(Preview.Targets.Select(t => $"{DisplayLabel(t.Display)}  {DescribeBounds(t.Bounds)}")));
            UpdateActions();
            return;
        }
        var usedBindings = Recipe.MonitorBindings.Where(binding => BindingChoices.Contains(binding.Id)).ToImmutableArray();
        var unconfirmed = usedBindings.Where(binding => !_sessionSelections.ContainsKey(binding.Id)).ToImmutableArray();
        var matches = (_requireExplicitAssignment
            ? unconfirmed.Select(binding => new MonitorMatchResult(binding.Id, MonitorMatchStatus.Missing, [])).ToImmutableArray()
            : _bindings.Resolve(unconfirmed, Snapshot)).AddRange(usedBindings
            .Where(binding => _sessionSelections.ContainsKey(binding.Id))
            .Select(binding => new MonitorMatchResult(binding.Id, MonitorMatchStatus.Resolved,
                [_sessionSelections[binding.Id]])));
        if (BindingChoices.Any(id => matches.All(match => match.BindingId != id)))
        {
            ClearPreview("Each layout position needs a display assignment.");
            return;
        }

        var constraints = _constraints(Snapshot).Where(constraint =>
            constraint.Revision == Snapshot.Revision && Snapshot.Displays.Any(display =>
                display.Id == constraint.Display && display.Space == constraint.Space)).ToImmutableArray();
        LayoutResolution result;
        if (_layouts is not null)
        {
            var request = new LayoutRequest(Recipe.Layout, Snapshot, matches, constraints);
            _request = request.ExplicitIntent();
            result = _layouts.Resolve(request);
        }
        else
        {
            var preset = Recipe.Layout.PresetId == "fixture-full" ? MonitorPreset.Full : MonitorPreset.HalvesLeftRight;
            ImmutableArray<MonitorSettings> monitors = [.. matches.Where(m => m.ResolvedDisplay is not null).Select(m =>
            {
                var display = Snapshot.RequireDisplay(m.ResolvedDisplay!);
                var size = LayoutProjection.Size(preset, (int)display.WorkArea.Width, (int)display.WorkArea.Height);
                return new MonitorSettings(new(m.BindingId, display.Bounds), true, preset,
                    Recipe.Layout.PresetId == "fixture-halves" ? 1200 : size.Width, size.Height);
            })];
            _request = new MonitorIntent(monitors);
            result = LayoutProjection.Resolve(MonitorSelection.Select(Snapshot, monitors,
                [.. matches.Where(m => m.ResolvedDisplay is not null)]));
        }
        if (result.SnapshotRevision != Snapshot.Revision || result.Targets.Any(target => !target.IsCurrent(Snapshot)))
        {
            ClearPreview("Display topology changed. Refresh the preview.");
            return;
        }

        var assignments = Recipe.Layout.Positions.Select((position, index) =>
        {
            var match = matches.Single(item => item.BindingId == position.BindingId);
            var assignment = match.Status switch
            {
                MonitorMatchStatus.Resolved => DisplayLabel(match.Candidates[0]),
                MonitorMatchStatus.Unavailable => $"Unavailable ({match.UnavailableReason})",
                MonitorMatchStatus.Ambiguous => $"Ambiguous ({string.Join(", ", match.Candidates.Select(DisplayLabel))})",
                _ => "Needs assignment"
            };
            var target = result.Targets.FirstOrDefault(item => item.PositionId == position.Id);
            var extent = target is null ? "" : $" · {DescribeBounds(target.Bounds)}";
            return $"{index + 1}. {position.Id} · {assignment}{extent}";
        });
        var topology = DisplayChoices.Select(choice =>
            $"{choice.Label} · {DescribeBounds(choice.Display.Bounds)} · work area {DescribeBounds(choice.Display.WorkArea)}");
        var findings = result.Findings.Select(finding => finding.PositionId is { } positionId
            ? $"{positionId} · {finding.Kind}: {finding.Reason}"
            : $"{finding.Kind}: {finding.Reason}");
        var unresolved = matches.Any(match => match.Status != MonitorMatchStatus.Resolved);
        Preview = result;
        if (unresolved)
            _request = null;
        var status = unresolved ? "Review display assignments." : $"Fit: {DescribeFit(result.Status)}.";
        PreviewSummary = string.Join(Environment.NewLine, new[] { status }.Concat(findings).Concat(assignments).Concat(topology));
        UpdateActions();
    }

    private string DisplayLabel(DisplayId id) => DisplayChoices.Single(choice => choice.Display.Id == id).Label;

    private void ClearPreview(string reason)
    {
        if (_overviewStarted) Blocked(_storageIssue is null ? "Display unavailable. Retry in Windows." : "Settings unavailable. Review Settings.");
        _request = null;
        Preview = null;
        PreviewSummary = reason;
        UpdateActions();
    }

    private void HandleShellRequest(AppShellRequest request)
    {
        switch (request)
        {
            case AppShellRequest.OpenPanel: ShowPanelRequested?.Invoke(); break;
            case AppShellRequest.ArrangeAll: InvokeArrangement(true); break;
            case AppShellRequest.ArrangeNew: InvokeArrangement(false); break;
            case AppShellRequest.Cancel: ExecuteIfEnabled(CancelCommand); break;
        }
    }

    private static void ExecuteIfEnabled(IRelayCommand command)
    {
        if (command.CanExecute(null))
            command.Execute(null);
    }

    private void UpdateActions()
    {
        OnPropertyChanged(nameof(IsBusy));
        OnPropertyChanged(nameof(ArrangeAllHelp));
        OnPropertyChanged(nameof(ArrangeNewHelp));
        AssignDisplayCommand.NotifyCanExecuteChanged();
        ArrangeAllCommand.NotifyCanExecuteChanged();
        ArrangeNewCommand.NotifyCanExecuteChanged();
        CancelCommand.NotifyCanExecuteChanged();
    }

    private void UpdateSettingsActions()
    {
        OnPropertyChanged(nameof(OverviewBusy));
        SaveSettingsCommand.NotifyCanExecuteChanged();
        LoadSettingsCommand.NotifyCanExecuteChanged();
    }

    private void Report(BatchOutcome outcome)
    {
        if (_disposed)
            return;
        var counts = outcome.Counts;
        var details = new (int Count, string Label)[]
        {
            (counts.Completed, "completed"), (counts.Failed, "failed"), (counts.Released, "released"),
            (counts.Cancelled, "cancelled")
        };
        var summary = string.Join(", ", details.Where(detail => detail.Count > 0)
            .Select(detail => $"{detail.Count} {detail.Label}"));
        Status = string.Join(" ", new[] { $"{outcome.Evidence}: {outcome.Status}.",
            summary.Length == 0 ? "" : $"{summary}.", outcome.Reason ?? outcome.Windows.FirstOrDefault(window =>
                window.Status is OperationStatus.Failed or OperationStatus.Stale or OperationStatus.Unavailable &&
                !string.IsNullOrWhiteSpace(window.Reason))?.Reason }.Where(text => !string.IsNullOrEmpty(text)));
    }

    private static string DescribeFit(LayoutStatus status) => status switch
    {
        LayoutStatus.NeedsInformation => "needs information",
        LayoutStatus.Invalid => "invalid",
        _ => "ready"
    };

    private static string DescribeBounds(DesktopRect bounds)
    {
        var unit = bounds.Space == CoordinateSpace.WindowsPhysicalPixels ? "px" : "pt";
        return $"{bounds.Width:0.##} × {bounds.Height:0.##} {unit} at ({bounds.X:0.##}, {bounds.Y:0.##})";
    }

    internal static string DescribeShortcut(ShortcutChord? binding)
    {
        if (binding is null) return "Not set";
        var keys = new List<string>();
        if (binding.Modifiers.HasFlag(ShortcutModifiers.Control)) keys.Add("Ctrl");
        if (binding.Modifiers.HasFlag(ShortcutModifiers.Alt)) keys.Add("Alt");
        if (binding.Modifiers.HasFlag(ShortcutModifiers.Shift)) keys.Add("Shift");
        keys.Add(binding.Key);
        return string.Join("+", keys);
    }

    private static string DescribeShell(OperationResult<string> result) =>
        $"{result.Evidence}: {result.Reason ?? result.Value ?? result.Status.ToString()}";

    private static string DescribeSettings(SettingsResult result, string success) =>
        result.Status == SettingsStatus.Valid
            ? string.Join(" ", result.Issues.Append(success))
            : $"{result.Status}. {string.Join(" ", result.Issues)}";

    private void OnUi(Action action)
    {
        void Invoke() { if (!_disposed) action(); }
        if (Dispatcher.UIThread.CheckAccess())
            Invoke();
        else
            Dispatcher.UIThread.Post(Invoke);
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _displaySubscription.Dispose();
        _engineSubscription.Dispose();
        _shellSubscription.Dispose();
        _lifetime.Cancel();
        _lifetime.Dispose();
        _shell.Dispose();
    }
}

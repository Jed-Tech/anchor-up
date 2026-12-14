using System.Collections.Immutable;
using System.ComponentModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Desktop.ViewModels;

public sealed record WorkflowPreset(string Name, LayoutDefinition Layout);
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
    private readonly ILayoutResolver _layouts;
    private readonly Func<GameMatch, DisplaySnapshot, ImmutableArray<WindowConstraints>> _constraints;
    private readonly IArrangementEngine _engine;
    private readonly ISettingsStore _store;
    private readonly ILegacySettingsImporter _importer;
    private readonly string _storageRoot;
    private readonly IAppShellAdapter _shell;
    private readonly Func<GameMatch, bool>? _gameAllowed;
    private readonly bool _requireExplicitAssignment;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly IDisposable _displaySubscription;
    private readonly IDisposable _engineSubscription;
    private readonly IDisposable _shellSubscription;
    private readonly Dictionary<string, DisplayId> _sessionSelections = new(StringComparer.Ordinal);
    private LayoutRequest? _request;
    private string? _displayReadIssue;
    private LegacyImportResult? _review;
    private bool _starting;
    private bool _saving;
    private bool _disposed;
    private bool _syncingPreset;

    [ObservableProperty] private AppSettingsV1 _draft;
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
    public bool PrivateFeedbackIsError => PrivateFeedback == "Could not arrange clients.";
    partial void OnPrivateFeedbackChanged(string value) => OnPropertyChanged(nameof(PrivateFeedbackIsError));
    [ObservableProperty] private string _settingsFeedback = "";
    [ObservableProperty] private string _shellStatus = "";
    [ObservableProperty] private string _legacyIni = "";
    [ObservableProperty] private string _importSummary = "";
    [ObservableProperty] private bool _shellActive;

    public WorkflowViewModel(AppSettingsV1 initial, DisplaySnapshot snapshot, IEnumerable<WorkflowPreset> presets,
        IDisplaySource displays, IMonitorBindingResolver bindings, ILayoutResolver layouts,
        Func<GameMatch, DisplaySnapshot, ImmutableArray<WindowConstraints>> constraints, IArrangementEngine engine,
        ISettingsStore store, ILegacySettingsImporter importer, string storageRoot, IAppShellAdapter shell,
        Func<GameMatch, bool>? gameAllowed = null, bool requireExplicitAssignment = false)
    {
        _draft = initial;
        _snapshot = snapshot;
        Presets = [.. presets];
        _displays = displays;
        _bindings = bindings;
        _layouts = layouts;
        _constraints = constraints;
        _engine = engine;
        _store = store;
        _importer = importer;
        _storageRoot = storageRoot;
        _shell = shell;
        _gameAllowed = gameAllowed;
        _requireExplicitAssignment = requireExplicitAssignment;

        SyncPreset();
        UpdateDisplays();
        UpdateDraft();
        _displaySubscription = displays.Subscribe(next => OnUi(() => AcceptSnapshot(next)));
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
    public DiagnosticPreference[] DiagnosticPreferences { get; } = Enum.GetValues<DiagnosticPreference>();
    public bool IsBusy => _starting || _engine.ReadState().ActiveBatch is not null;
    public event Action? ShowPanelRequested;
    public event Action? HidePanelRequested;

    public TrayAction DefaultTrayAction
    {
        get => Draft.DefaultTrayAction;
        set => Draft = Draft with { DefaultTrayAction = value };
    }

    public DiagnosticPreference Diagnostics
    {
        get => Draft.Diagnostics;
        set => Draft = Draft with { Diagnostics = value };
    }

    public string GameExecutable
    {
        get => Draft.Game.Executable;
        set => Draft = Draft with { Game = Draft.Game with { Executable = value ?? "" } };
    }

    public string? GameClass
    {
        get => Draft.Game.WindowClass;
        set => Draft = Draft with { Game = Draft.Game with { WindowClass = BlankToNull(value) } };
    }

    public string? GamePath
    {
        get => Draft.Game.OptionalPath;
        set => Draft = Draft with { Game = Draft.Game with { OptionalPath = BlankToNull(value) } };
    }

    public string ShortcutSummary => Draft.Shortcuts.IsEmpty ? "No shortcuts configured." :
        string.Join(Environment.NewLine, Draft.Shortcuts.Select(DescribeShortcut));

    partial void OnDraftChanged(AppSettingsV1? oldValue, AppSettingsV1 newValue)
    {
        OnPropertyChanged(nameof(DefaultTrayAction));
        OnPropertyChanged(nameof(Diagnostics));
        OnPropertyChanged(nameof(GameExecutable));
        OnPropertyChanged(nameof(GameClass));
        OnPropertyChanged(nameof(GamePath));
        OnPropertyChanged(nameof(ShortcutSummary));
        if (oldValue?.Layout != newValue.Layout || oldValue.MonitorBindings != newValue.MonitorBindings)
            UpdateDraft();
        else if (oldValue.Game != newValue.Game)
            UpdatePreview();
    }

    partial void OnSelectedPresetChanged(WorkflowPreset? value)
    {
        if (_syncingPreset || value is null)
            return;
        var newBindings = value.Layout.Positions.Select(position => position.BindingId).Distinct()
            .Where(id => Draft.MonitorBindings.All(binding => binding.Id != id));
        Draft = Draft with
        {
            Layout = value.Layout,
            MonitorBindings = [.. Draft.MonitorBindings, .. newBindings.Select(id => new EvidenceBinding(id, new()))]
        };
    }

    partial void OnSelectedPositionChanged(int value)
    {
        EarlierCommand.NotifyCanExecuteChanged();
        LaterCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedBindingChanged(string? value) => AssignDisplayCommand.NotifyCanExecuteChanged();
    partial void OnSelectedDisplayChanged(DisplayChoice? value) => AssignDisplayCommand.NotifyCanExecuteChanged();

    partial void OnLegacyIniChanged(string value)
    {
        _review = null;
        ImportSummary = "";
        UseImportCommand.NotifyCanExecuteChanged();
    }

    private bool CanAssignDisplay() => _displayReadIssue is null && SelectedBinding is not null &&
        SelectedDisplay is { Display.IsAvailable: true } selected && DisplayChoices.Contains(selected);

    [RelayCommand(CanExecute = nameof(CanAssignDisplay))]
    private void AssignDisplay()
    {
        if (!CanAssignDisplay())
            return;

        var id = SelectedBinding!;
        var selected = SelectedDisplay!.Display;
        // This is a choice of a current surface. Only evidence goes into the draft.
        _sessionSelections[id] = selected.Id;
        Draft = Draft with
        {
            MonitorBindings = [.. Draft.MonitorBindings.Select(binding =>
                binding.Id == id ? binding with { Evidence = selected.Identity } : binding)]
        };
        if (_requireExplicitAssignment)
            UpdatePreview();
    }

    private bool CanEarlier() => SelectedPosition > 0;
    private bool CanLater() => SelectedPosition >= 0 && SelectedPosition < Draft.Layout.Positions.Length - 1;

    [RelayCommand(CanExecute = nameof(CanEarlier))]
    private void Earlier() => MovePosition(-1);

    [RelayCommand(CanExecute = nameof(CanLater))]
    private void Later() => MovePosition(1);

    private void MovePosition(int offset)
    {
        var current = SelectedPosition;
        var next = current + offset;
        var layout = Draft.Layout;
        var order = layout.Positions.ToBuilder();
        (order[current], order[next]) = (order[next], order[current]);
        Draft = Draft with
        {
            Layout = new(layout.PresetId, layout.Parameters, order.ToImmutable(), layout.Overflow, layout.Overlap)
        };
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
    }

    private bool CanActivateShell() => !ShellActive;

    [RelayCommand(CanExecute = nameof(CanActivateShell))]
    private async Task ActivateShellAsync()
    {
        try { SettingsJson.Write(WithPanelPreferences(AppSettingsV2.Default, Draft)); }
        catch (ArgumentException error)
        {
            ShellStatus = error.Message;
            return;
        }

        var result = await _shell.ActivateAsync(Draft, _lifetime.Token);
        ShellStatus = DescribeShell(result);
        ShellActive = result.Status == OperationStatus.Succeeded;
        HideToTrayCommand.NotifyCanExecuteChanged();
        ActivateShellCommand.NotifyCanExecuteChanged();
    }

    private bool CanHideToTray() => ShellActive;

    [RelayCommand(CanExecute = nameof(CanHideToTray))]
    private void HideToTray() => HidePanelRequested?.Invoke();

    private bool CanUseImport() => _review?.Proposal.Settings is not null && !_saving;
    private bool CanChangeStoredSettings() => !_saving;

    [RelayCommand(CanExecute = nameof(CanChangeStoredSettings))]
    private async Task ReviewImportAsync()
    {
        var ini = LegacyIni;
        var revision = Snapshot.Revision;
        var review = await _importer.ProposeAsync(new(ini, Snapshot, Draft.MonitorBindings), _lifetime.Token);
        if (_disposed || ini != LegacyIni || Snapshot.Revision != revision)
            return;

        _review = review;
        var proposed = review.Proposal.Settings;
        var details = proposed is null ? Enumerable.Empty<string>() :
            new[] { $"Game: {proposed.Game.Executable}, {proposed.Game.WindowClass ?? "any window class"}, {proposed.Game.OptionalPath ?? "any path"}.",
                $"Tray: {proposed.DefaultTrayAction}. Diagnostics: {proposed.Diagnostics}.",
                $"Shortcuts: {string.Join(", ", proposed.Shortcuts.Select(DescribeShortcut).DefaultIfEmpty("none"))}." };
        ImportSummary = string.Join(Environment.NewLine, details.Concat(review.Proposal.Issues)
            .Concat(review.UnresolvedBindings).Concat(review.UnresolvedShortcuts).Concat(review.Warnings));
        UseImportCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanUseImport))]
    private void UseImport()
    {
        if (_review?.Proposal.Settings is not { } proposed)
            return;
        ReplaceDraft(proposed);
        SettingsFeedback = "Import copied to the draft. Save settings to keep it.";
        _review = null;
        UseImportCommand.NotifyCanExecuteChanged();
    }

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
                ReplaceDraft(draft with
                {
                    DefaultTrayAction = loaded.Preferences.TrayAction,
                    Diagnostics = loaded.Preferences.DetailedLogging ? DiagnosticPreference.Verbose : DiagnosticPreference.Normal
                });
            }
            SettingsFeedback = DescribeSettings(result, "Settings loaded.");
        }
        finally
        {
            _saving = false;
            UpdateSettingsActions();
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
            var settings = WithPanelPreferences(current.Settings ?? AppSettingsV2.Default, draft);
            var result = await _store.SaveAsync(_storageRoot, settings, _lifetime.Token);
            SettingsFeedback = DescribeSettings(result, ReferenceEquals(draft, Draft) ?
                "Settings saved." : "Earlier draft saved. The current draft has newer edits.");
        }
        finally
        {
            _saving = false;
            UpdateSettingsActions();
        }
    }

    private static AppSettingsV2 WithPanelPreferences(AppSettingsV2 current, AppSettingsV1 draft) => current with
    {
        Preferences = current.Preferences with
        {
            TrayAction = draft.DefaultTrayAction,
            DetailedLogging = draft.Diagnostics == DiagnosticPreference.Verbose
        }
    };

    private bool CanArrange() => !IsBusy && _request is not null && Preview?.Status == LayoutStatus.Ready;

    [RelayCommand(CanExecute = nameof(CanArrange))]
    private Task ArrangeAllAsync() => ArrangeAsync(ArrangeMode.All);

    [RelayCommand(CanExecute = nameof(CanArrange))]
    private Task ArrangeNewAsync() => ArrangeAsync(ArrangeMode.New);

    private async Task ArrangeAsync(ArrangeMode mode)
    {
        if (!CanArrange())
            return;
        _starting = true;
        PrivateFeedback = "Arranging clients…";
        UpdateActions();
        try
        {
            var previewRevision = _request!.Displays.Revision;
            if (!await RefreshDisplayEvidenceAsync() || _engine.ReadState().ActiveBatch is not null)
                return;

            if (Snapshot.Revision != previewRevision)
            {
                Status = "Display topology changed. Review the new preview before arranging.";
                return;
            }

            if (_request is null || Preview?.Status != LayoutStatus.Ready)
            {
                Status = "Review display assignments and fit before arranging.";
                return;
            }

            var operation = _engine.StartAsync(new(mode, _request.ExplicitIntent()), _lifetime.Token);
            UpdateActions();
            var outcome = await operation;
            Report(outcome);
            PrivateFeedback = outcome.Status switch
            {
                BatchStatus.Cancelled => "Arrangement cancelled.",
                BatchStatus.Completed when outcome.Counts.Completed == 0 && outcome.Counts.Failed == 0 && outcome.Counts.Released == 0 && outcome.Counts.Cancelled == 0 => "No clients to arrange.",
                BatchStatus.Completed when outcome.Counts.Failed == 0 && outcome.Counts.Released == 0 && outcome.Counts.Cancelled == 0 => "Arrangement complete.",
                _ => "Could not arrange clients."
            };
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Win32Exception error)
        {
            if (!_disposed)
            {
                Status = $"Arrangement could not continue. {error.Message}";
                PrivateFeedback = "Could not arrange clients.";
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
            Status = $"{result.Evidence}: Cancel {result.Status}. {result.Reason}".TrimEnd();
    }

    private void AcceptSnapshot(DisplaySnapshot snapshot)
    {
        if (_disposed || snapshot.Revision <= Snapshot.Revision)
            return;
        _sessionSelections.Clear();
        ResumeDisplayReads();
        Snapshot = snapshot;
        _review = null;
        ImportSummary = "";
        UseImportCommand.NotifyCanExecuteChanged();
        UpdateDisplays();
        UpdatePreview();
    }

    private async Task<bool> RefreshDisplayEvidenceAsync()
    {
        DisplaySnapshot snapshot;
        try
        {
            snapshot = await _displays.GetSnapshotAsync(_lifetime.Token);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { return false; }
        catch (Win32Exception error)
        {
            if (!_disposed)
            {
                _sessionSelections.Clear();
                _displayReadIssue = $"Display information is unavailable. {error.Message}";
                Status = _displayReadIssue;
                ClearPreview(_displayReadIssue);
            }
            return false;
        }

        if (_disposed)
            return false;

        if (snapshot.Revision > Snapshot.Revision)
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
        if (_displayReadIssue is { } issue && Status == issue)
            Status = "Ready.";
        _displayReadIssue = null;
    }

    private void UpdateDisplays()
    {
        var selected = SelectedDisplay?.Display.Id;
        DisplayChoices = [.. Snapshot.Displays.Select(display => new DisplayChoice(display))];
        SelectedDisplay = DisplayChoices.FirstOrDefault(choice => choice.Display.Id == selected) ??
            DisplayChoices.FirstOrDefault();
    }

    private void UpdateDraft()
    {
        var selectedBinding = SelectedBinding;
        var selectedPosition = SelectedPosition;
        BindingChoices = [.. Draft.Layout.Positions.Select(position => position.BindingId).Distinct()];
        SelectedBinding = selectedBinding is not null && BindingChoices.Contains(selectedBinding)
            ? selectedBinding
            : BindingChoices[0];
        PositionChoices = [.. Draft.Layout.Positions.Select(position => position.Id)];
        SelectedPosition = Math.Clamp(selectedPosition, 0, PositionChoices.Length - 1);
        EarlierCommand.NotifyCanExecuteChanged();
        LaterCommand.NotifyCanExecuteChanged();
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (_displayReadIssue is { } issue)
        {
            ClearPreview(issue);
            return;
        }
        if (string.IsNullOrWhiteSpace(Draft.Game.Executable))
        {
            ClearPreview("Enter a game executable to check fit.");
            return;
        }
        if (_gameAllowed is not null && !_gameAllowed(Draft.Game))
        {
            ClearPreview("This private build only supports the default EVE client executable and class.");
            return;
        }

        var usedBindings = Draft.MonitorBindings.Where(binding => BindingChoices.Contains(binding.Id)).ToImmutableArray();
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

        var constraints = _constraints(Draft.Game, Snapshot).Where(constraint =>
            constraint.Revision == Snapshot.Revision && Snapshot.Displays.Any(display =>
                display.Id == constraint.Display && display.Space == constraint.Space)).ToImmutableArray();
        _request = new(Draft.Layout, Snapshot, matches, constraints);
        var result = _layouts.Resolve(_request);
        if (result.SnapshotRevision != Snapshot.Revision || result.Targets.Any(target => !target.IsCurrent(Snapshot)))
        {
            ClearPreview("Display topology changed. Refresh the preview.");
            return;
        }

        var assignments = Draft.Layout.Positions.Select((position, index) =>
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
        if (_requireExplicitAssignment && !unresolved)
            status += " Current window sizes are checked when arranging; windows are not resized.";
        PreviewSummary = string.Join(Environment.NewLine, new[] { status }.Concat(findings).Concat(assignments).Concat(topology));
        UpdateActions();
    }

    private string DisplayLabel(DisplayId id) => DisplayChoices.Single(choice => choice.Display.Id == id).Label;

    private void ReplaceDraft(AppSettingsV1 settings)
    {
        _sessionSelections.Clear();
        Draft = settings;
        SyncPreset();
        UpdatePreview();
    }

    private void ClearPreview(string reason)
    {
        _request = null;
        Preview = null;
        PreviewSummary = reason;
        UpdateActions();
    }

    private void SyncPreset()
    {
        _syncingPreset = true;
        SelectedPreset = Presets.FirstOrDefault(preset => preset.Layout.PresetId == Draft.Layout.PresetId);
        _syncingPreset = false;
    }

    private void HandleShellRequest(AppShellRequest request)
    {
        switch (request)
        {
            case AppShellRequest.OpenPanel: ShowPanelRequested?.Invoke(); break;
            case AppShellRequest.ArrangeAll: ExecuteIfEnabled(ArrangeAllCommand); break;
            case AppShellRequest.ArrangeNew: ExecuteIfEnabled(ArrangeNewCommand); break;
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
        AssignDisplayCommand.NotifyCanExecuteChanged();
        ArrangeAllCommand.NotifyCanExecuteChanged();
        ArrangeNewCommand.NotifyCanExecuteChanged();
        CancelCommand.NotifyCanExecuteChanged();
    }

    private void UpdateSettingsActions()
    {
        SaveSettingsCommand.NotifyCanExecuteChanged();
        LoadSettingsCommand.NotifyCanExecuteChanged();
        ReviewImportCommand.NotifyCanExecuteChanged();
        UseImportCommand.NotifyCanExecuteChanged();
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

    private static string DescribeShortcut(ShortcutBinding binding)
    {
        var keys = new List<string>();
        if (binding.Modifiers.HasFlag(ShortcutModifiers.Control)) keys.Add("Ctrl");
        if (binding.Modifiers.HasFlag(ShortcutModifiers.Alt)) keys.Add("Alt");
        if (binding.Modifiers.HasFlag(ShortcutModifiers.Shift)) keys.Add("Shift");
        if (binding.Modifiers.HasFlag(ShortcutModifiers.Meta)) keys.Add("Meta");
        keys.Add(binding.Key);
        return $"{binding.Action}: {string.Join("+", keys)}";
    }

    private static string DescribeShell(OperationResult<string> result) =>
        $"{result.Evidence}: {result.Reason ?? result.Value ?? result.Status.ToString()}";

    private static string DescribeSettings(SettingsResult result, string success) =>
        result.Status == SettingsStatus.Valid ? success : $"{result.Status}. {string.Join(" ", result.Issues)}";

    private static string? BlankToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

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

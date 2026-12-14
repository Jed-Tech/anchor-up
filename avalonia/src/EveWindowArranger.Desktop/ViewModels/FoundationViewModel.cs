using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Desktop.ViewModels;

public sealed partial class FoundationViewModel : ObservableObject, IDisposable
{
    private readonly IArrangementEngine _engine;
    private readonly ImmutableArray<LayoutRequest> _requests;
    private readonly IDisposable _subscription;
    private readonly CancellationTokenSource _lifetime = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MonitorSummary))]
    [NotifyCanExecuteChangedFor(nameof(RunSampleCommand))]
    private int _selectedIndex;

    [ObservableProperty]
    private string _status = "Simulated: Ready";

    public FoundationViewModel(IArrangementEngine engine, ImmutableArray<LayoutRequest> requests)
    {
        _engine = engine;
        _requests = requests;
        _subscription = engine.Subscribe(
            progress => Status = $"Simulated: {progress.Status}",
            outcome => Status = Describe(outcome));
    }

    public string MonitorSummary => CanRunSample()
        ? $"Sample monitors: {_requests[SelectedIndex].Displays.Displays.Length}"
        : "Select a sample preset.";

    private bool CanRunSample() => SelectedIndex >= 0 && SelectedIndex < _requests.Length;
    private bool CanCancelSample() => _engine.ReadState().ActiveBatch is not null;

    [RelayCommand(CanExecute = nameof(CanRunSample))]
    private async Task RunSampleAsync()
    {
        try
        {
            var pending = _engine.StartAsync(new(ArrangeMode.All, _requests[SelectedIndex].ExplicitIntent()), _lifetime.Token);
            CancelSampleCommand.NotifyCanExecuteChanged();
            Status = Describe(await pending);
        }
        finally
        {
            CancelSampleCommand.NotifyCanExecuteChanged();
        }
    }

    [RelayCommand(CanExecute = nameof(CanCancelSample))]
    private async Task CancelSampleAsync()
    {
        if (_engine.ReadState().ActiveBatch is { } current)
            await _engine.CancelAsync(current.BatchId, _lifetime.Token);
    }

    private static string Describe(BatchOutcome outcome) => outcome.Reason is { } reason
        ? $"Simulated: {outcome.Status}. {reason}"
        : $"Simulated: {outcome.Status}";

    public void Dispose()
    {
        _subscription.Dispose();
        _lifetime.Cancel();
        _lifetime.Dispose();
    }
}

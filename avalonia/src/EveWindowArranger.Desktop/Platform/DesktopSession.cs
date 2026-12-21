using Avalonia.Controls;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Desktop.ViewModels;
using EveWindowArranger.Desktop.Views;

namespace EveWindowArranger.Desktop.Platform;

internal interface ITrayHost
{
    bool HasTray { get; }
    bool Notify(string message);
    Func<TrayAction> LeftClick { set; }
    Func<bool> CanArrange { set; }
    Func<bool> CanCancel { set; }
    event Action? Exit;
    event Action<ShortcutChord>? Shortcut;
}

// One session owns the view for its entire lifetime, even before the first
// visible activation. No command path needs to show the view to report errors.
internal sealed class DesktopSession(PrivateWindow view, WorkflowViewModel model, ITrayHost tray,
    LocalDiagnostics log, Action shutdown)
{
    private bool _exiting;

    public bool Start(bool quiet)
    {
        tray.LeftClick = () => model.Draft.Preferences.TrayAction;
        tray.CanArrange = () => model.ArrangeAllCommand.CanExecute(null);
        tray.CanCancel = () => model.CancelCommand.CanExecute(null);
        tray.Shortcut += async chord => await view.HandleShortcutAsync(chord);
        model.ShowPanelRequested += view.Restore;
        model.Finished += result => log.Record(result, model.Snapshot, model.Draft.Preferences.DetailedLogging);
        view.Failed += log.Error;
        model.DisplayError += () => log.Error(Failure.Display);
        model.Notice += _ => log.Error(Failure.Settings);
        model.Problem += message =>
        {
            log.Error(Failure.Command);
            if ((!view.IsVisible || view.WindowState == Avalonia.Controls.WindowState.Minimized) && !tray.Notify(message))
                log.Error(Failure.Notification);
        };
        view.Closing += (_, e) =>
        {
            if (_exiting || e.CloseReason is WindowCloseReason.ApplicationShutdown or WindowCloseReason.OSShutdown) return;
            e.Cancel = true;
            if (tray.HasTray) view.Hide();
            else Avalonia.Threading.Dispatcher.UIThread.Post(RequestExit);
        };
        tray.Exit += RequestExit;
        model.ActivateShellCommand.Execute(null);
        _ = LoadPreferencesAndCheckAsync();
        if (!tray.HasTray)
        {
            log.Error(Failure.Tray);
            model.PrivateFeedback = "Tray unavailable. Close to exit.";
        }
        return !quiet || !tray.HasTray;
    }

    private async Task LoadPreferencesAndCheckAsync()
    {
        await model.StartOverviewAsync();
        if (!_exiting) await view.CheckUpdatesAsync(startup: true);
    }

    private async void RequestExit()
    {
        if (_exiting || !await view.AllowExitAsync()) return;
        _exiting = true;
        shutdown();
    }
}

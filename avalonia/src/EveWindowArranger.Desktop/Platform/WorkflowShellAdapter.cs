using EveWindowArranger.Core.Contracts;

namespace EveWindowArranger.Desktop.Platform;

public interface IWorkflowShellHost
{
    // On failure the host releases any partial registration. A successful lease owns
    // all registered shortcuts and the tray handler and can be disposed on the UI thread.
    OperationResult<IDisposable> Register(AppSettingsV1 settings, Action onDefaultTrayAction,
        Action<AppShellRequest> onRequest);
    OperationResult<IDisposable> ShowDisplayLabels(DisplaySnapshot snapshot);
}

public sealed class WorkflowShellAdapter(IWorkflowShellHost host) : IAppShellAdapter
{
    private event Action<AppShellRequest>? Requested;
    private IDisposable? _registration;
    private IDisposable? _overlay;
    private OperationResult<string>? _activation;
    private bool _disposed;

    public Task<OperationResult<string>> ActivateAsync(AppSettingsV1 settings, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        if (_activation is { } active)
            return Task.FromResult(active);

        var trayRequest = settings.DefaultTrayAction switch
        {
            TrayAction.ArrangeAll => AppShellRequest.ArrangeAll,
            TrayAction.ArrangeNew => AppShellRequest.ArrangeNew,
            _ => AppShellRequest.OpenPanel
        };
        var result = host.Register(settings, () => Forward(trayRequest), Forward);
        var report = Describe(result, "Tray and shortcuts active.");
        if (report.Status == OperationStatus.Succeeded)
        {
            _registration = result.Value;
            _activation = report;
        }
        return Task.FromResult(report);
    }

    public Task<OperationResult<string>> IdentifyAsync(DisplaySnapshot snapshot, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        _overlay?.Dispose();
        _overlay = null;
        var result = host.ShowDisplayLabels(snapshot);
        var report = Describe(result, "Display labels shown.");
        if (report.Status == OperationStatus.Succeeded)
            _overlay = result.Value;
        return Task.FromResult(report);
    }

    public IDisposable Subscribe(Action<AppShellRequest> onRequest)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Requested += onRequest;
        return new Subscription(() => Requested -= onRequest);
    }

    private void Forward(AppShellRequest request)
    {
        if (_activation is not null && !_disposed)
            Requested?.Invoke(request);
    }

    private static OperationResult<string> Describe(OperationResult<IDisposable> result, string successMessage)
    {
        if (result.Status != OperationStatus.Succeeded)
        {
            result.Value?.Dispose();
            return new(result.Status, result.Evidence, null, result.Reason);
        }

        return result.Value is null
            ? new(OperationStatus.Failed, result.Evidence, null, "The shell host did not provide a cleanup lease.")
            : new(result.Status, result.Evidence, successMessage);
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        Requested = null;
        try { _overlay?.Dispose(); }
        finally { _registration?.Dispose(); }
    }

    private sealed class Subscription(Action unsubscribe) : IDisposable
    {
        private Action? _unsubscribe = unsubscribe;
        public void Dispose() => Interlocked.Exchange(ref _unsubscribe, null)?.Invoke();
    }
}

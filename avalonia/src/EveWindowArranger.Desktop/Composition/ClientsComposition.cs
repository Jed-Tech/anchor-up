using System.Collections.Immutable;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using EveWindowArranger.Core.Arrangement;
using EveWindowArranger.Core.Configuration;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;
using EveWindowArranger.Desktop.Platform;
using EveWindowArranger.Desktop.ViewModels;
using EveWindowArranger.Desktop.Views;
using EveWindowArranger.Windows.Displays;
using EveWindowArranger.Windows.WindowControl;

namespace EveWindowArranger.Desktop.Composition;

internal static class ClientsComposition
{
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    internal static void Start(IClassicDesktopStyleApplicationLifetime desktop, bool quiet, string? localRoot = null)
    {
        var displays = WindowsDisplaySource.CreateNative();
        var root = localRoot ?? JsonSettingsStore.DefaultRoot;
        var log = new LocalDiagnostics(root);
        DisplaySnapshot snapshot;
        try { snapshot = displays.GetSnapshotAsync(CancellationToken.None).GetAwaiter().GetResult(); }
        catch (Exception)
        {
            // Keep Retry available. No missing dates can be inferred before a valid read.
            log.Error(Failure.Display);
            snapshot = new(1, []);
        }
        var layout = new LayoutDefinition("defaults", ImmutableDictionary<string, double>.Empty,
            [new("Default monitors", "default", new(0, 0, 1, 1))],
            OverflowPolicy.RepeatAndStack, OverlapPolicy.Allow);
        var recipe = new WorkflowRecipe(layout, []);
        var backend = new WindowsWindowBackend();
        var bindings = new WindowsMonitorBindingResolver();
        var engine = new ArrangementEngine(displays, backend, bindings.ResolveSaved);
        var shell = new WindowsShell(allowStartupChanges: localRoot is null);
        var model = new WorkflowViewModel(AppSettingsV2.Default, recipe, snapshot, [new("Left and right", layout)], displays, bindings,
            null, _ => [], engine, new JsonSettingsStore(), root,
            new WorkflowShellAdapter(shell)) { Registrations = new(shell) };
        var view = new PrivateWindow(model, new WindowsClientCounter());
        shell.Attach(view);
        var session = new DesktopSession(view, model, shell, log, () => desktop.Shutdown());
        desktop.Exit += (_, _) =>
        {
            model.Dispose();
            shell.Dispose();
            engine.Dispose();
            backend.Dispose();
        };
        if (Program.Instance is { } instance)
            _ = instance.ListenAsync(() => Dispatcher.UIThread.Post(view.Restore));

        // The classic lifetime shows MainWindow automatically. Leave it unset
        // for a quiet launch so no window flashes before the tray is active.
        desktop.ShutdownMode = Avalonia.Controls.ShutdownMode.OnExplicitShutdown;
        if (session.Start(quiet)) desktop.MainWindow = view;
    }
}

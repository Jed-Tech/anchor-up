using System.Collections.Immutable;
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
    internal static PrivateWindow Create()
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("This private build requires Windows.");
        var displays = WindowsDisplaySource.CreateNative();
        var snapshot = displays.GetSnapshotAsync(CancellationToken.None).GetAwaiter().GetResult();
        var layout = new LayoutDefinition("defaults", ImmutableDictionary<string, double>.Empty,
            [new("Default monitors", "default", new(0, 0, 1, 1))],
            OverflowPolicy.RepeatAndStack, OverlapPolicy.Allow);
        var recipe = new WorkflowRecipe(layout, []);
        var backend = new WindowsWindowBackend();
        var bindings = new WindowsMonitorBindingResolver();
        var engine = new ArrangementEngine(displays, backend, bindings.ResolveSaved);
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AnchorUp", "PrivateWindows");
        var model = new WorkflowViewModel(AppSettingsV2.Default, recipe, snapshot, [new("Left and right", layout)], displays, bindings,
            null, _ => [], engine, new JsonSettingsStore(), root,
            new WorkflowShellAdapter(new DisabledShell()));
        var view = new PrivateWindow(model, new WindowsClientCounter());
        view.Closed += (_, _) => { engine.Dispose(); backend.Dispose(); };
        return view;
    }

    private sealed class DisabledShell : IWorkflowShellHost
    {
        public OperationResult<IDisposable> Register(AppPreferences settings, Action onDefaultTrayAction,
            Action<AppShellRequest> onRequest) => Unavailable();
        public OperationResult<IDisposable> ShowDisplayLabels(DisplaySnapshot snapshot) => Unavailable();
        private static OperationResult<IDisposable> Unavailable() => new(OperationStatus.Unavailable,
            EvidenceKind.Native, null, "Tray, shortcuts, and display labels are not available in this private build.");
    }
}

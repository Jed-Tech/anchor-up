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

internal static class WindowsPrivateComposition
{
    internal static PrivateWindow Create()
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("This private build requires Windows.");
        var displays = WindowsDisplaySource.CreateNative();
        var snapshot = displays.GetSnapshotAsync(CancellationToken.None).GetAwaiter().GetResult();
        var layout = new LayoutDefinition("move-only", ImmutableDictionary<string, double>.Empty,
            [new("first", "first display", new(0, 0, 1, 1)),
             new("second", "second display", new(0, 0, 1, 1))],
            OverflowPolicy.ReportCapacity, OverlapPolicy.Disallow);
        var recipe = new WorkflowRecipe(layout, [new("first display", new()), new("second display", new())]);
        var backend = new EveMoveOnlyBackend();
        var resolver = new MoveOnlyLayoutResolver();
        var engine = new ArrangementEngine(displays, backend, resolver, moveOnly: true);
        var bindings = new WindowsMonitorBindingResolver();
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AnchorUp", "PrivateWindows");
        var model = new WorkflowViewModel(AppSettingsV2.Default, recipe, snapshot, [new("Move only", layout)], displays, bindings,
            resolver, _ => [], engine, new JsonSettingsStore(), root,
            new WorkflowShellAdapter(new DisabledShell()), requireExplicitAssignment: true);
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

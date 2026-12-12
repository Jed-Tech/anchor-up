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
        var game = new GameMatch("exefile.exe", "trinityWindow", null);
        var settings = new AppSettingsV1(1, layout, [new("first display", new()), new("second display", new())], game, [],
            TrayAction.OpenPanel, DiagnosticPreference.Normal);
        var backend = new EveMoveOnlyBackend(displays);
        var resolver = new MoveOnlyLayoutResolver();
        var engine = new ArrangementEngine(displays, backend, resolver, moveOnly: true);
        var bindings = new WindowsMonitorBindingResolver();
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AnchorUp", "PrivateWindows");
        var model = new WorkflowViewModel(settings, snapshot, [new("Move only", layout)], displays, bindings,
            resolver, (_, _) => [], engine, new JsonSettingsStore(), new LegacyIniImporter(bindings), root,
            new WorkflowShellAdapter(new DisabledShell()), match => match == game, requireExplicitAssignment: true);
        var view = new PrivateWindow(model, new WindowsClientCounter());
        view.Closed += (_, _) => { engine.Dispose(); backend.Dispose(); };
        return view;
    }

    private sealed class DisabledShell : IWorkflowShellHost
    {
        public OperationResult<IDisposable> Register(AppSettingsV1 settings, Action onDefaultTrayAction,
            Action<AppShellRequest> onRequest) => Unavailable();
        public OperationResult<IDisposable> ShowDisplayLabels(DisplaySnapshot snapshot) => Unavailable();
        private static OperationResult<IDisposable> Unavailable() => new(OperationStatus.Unavailable,
            EvidenceKind.Native, null, "Tray, shortcuts, and display labels are not available in this private build.");
    }
}

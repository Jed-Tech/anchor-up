using System.Collections.Immutable;
using System.Text.Json;
using EveWindowArranger.Core.Arrangement;
using EveWindowArranger.Core.Configuration;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Core.Layouts;
using EveWindowArranger.Desktop.Platform;
using EveWindowArranger.Desktop.ViewModels;
using EveWindowArranger.Desktop.Views;
using EveWindowArranger.Windows.Displays;

namespace EveWindowArranger.Desktop.Composition;

internal static class WorkflowFixtureComposition
{
    internal const string Switch = "--workflow-fixture";

    internal static WorkflowWindow Create(string[] args)
    {
        if (args is not [Switch, "--data-root", var root] || !Path.IsPathFullyQualified(root) ||
            !string.Equals(Path.GetFullPath(root), Environment.GetEnvironmentVariable("EVE_FOUNDATION_TEST_ROOT"),
                StringComparison.OrdinalIgnoreCase) ||
            !Directory.Exists(root) || Directory.EnumerateFileSystemEntries(root).Any())
            throw new ArgumentException("Fixture workflows require a fresh data directory from the verification runner.");

        var game = new GameMatch("anchor-up-fixture.exe", "FixtureWindow", null);
        var space = CoordinateSpace.WindowsPhysicalPixels;
        var geometry = new WindowsDisplayGeometry("workflow-fixture", new(0, 0, 1920, 1080),
            new(0, 0, 1920, 1040), new(1920, 1080), 96, true);
        var identity = new WindowsDisplayIdentity(geometry.SourceKey, new(DevicePath: @"fixture\workflow"),
            "Fixture display");
        var displays = new WindowsDisplaySource(_ => new([geometry], [identity]));
        var snapshot = displays.GetSnapshotAsync(CancellationToken.None).GetAwaiter().GetResult();
        var display = snapshot.Displays.Single();
        var layout = new LayoutDefinition("fixture-full", ImmutableDictionary<string, double>.Empty,
            [new("fixture-position", "fixture-display", new(0, 0, 1, 1))],
            OverflowPolicy.ReportCapacity, OverlapPolicy.Disallow);
        var settings = new AppSettingsV1(1, layout, [new("fixture-display", new())], game,
            [], TrayAction.OpenPanel, DiagnosticPreference.Normal);
        var store = new JsonSettingsStore();
        var bindings = new WindowsMonitorBindingResolver();
        var resolver = new AdaptiveLayoutResolver();
        var settingsRoot = Path.Combine(root, "workflow-settings");
        var backend = new SimulatedFixtureWindow(new(30, 40, 1200, 850, space));
        var engine = new ArrangementEngine(displays, backend, resolver);
        var model = new WorkflowViewModel(settings, snapshot, [new("Full work area", layout)], displays, bindings,
            resolver, (filter, current) => filter == game && current.Revision == snapshot.Revision
                ? [new(ConstraintState.Known, new(1200, 850, space), display.Id, space, current.Revision,
                    ConstraintEvidenceSource.Simulated, "Workflow fixture size.")]
                : [],
            engine, store, new LegacyIniImporter(bindings), settingsRoot, new WorkflowShellAdapter(new DisabledShell()));

        void WriteEvidence()
        {
            var path = Path.Combine(root, "workflow-state.json");
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(new
            {
                model.Status,
                model.SettingsFeedback,
                Preview = model.Preview?.Status.ToString(),
                backend.Discoveries,
                backend.Moves,
                backend.Activations,
                SettingsSaved = File.Exists(Path.Combine(settingsRoot, JsonSettingsStore.FileName))
            }));
            File.Move(path + ".tmp", path, overwrite: true);
        }

        model.PropertyChanged += (_, _) => WriteEvidence();
        var view = new WorkflowWindow(model) { Title = "Anchor Up fixture workflows" };
        view.Closed += (_, _) => engine.Dispose();
        WriteEvidence();
        return view;
    }

    private sealed class DisabledShell : IWorkflowShellHost
    {
        public OperationResult<IDisposable> Register(AppSettingsV1 settings, Action onDefaultTrayAction,
            Action<AppShellRequest> onRequest) => Unavailable();
        public OperationResult<IDisposable> ShowDisplayLabels(DisplaySnapshot snapshot) => Unavailable();

        private static OperationResult<IDisposable> Unavailable() => new(OperationStatus.Unavailable,
            EvidenceKind.Simulated, null, "Native shell effects are disabled in fixture workflows.");
    }

    private sealed class SimulatedFixtureWindow(DesktopRect initial) : IWindowBackend
    {
        private readonly WindowIdentity _id = new("workflow-fixture-window");
        private DesktopRect _bounds = initial;
        private WindowState _state;
        internal int Discoveries { get; private set; }
        internal int Moves { get; private set; }
        internal int Activations { get; private set; }

        public Task<OperationResult<ImmutableArray<WindowDescriptor>>> DiscoverAsync(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Discoveries++;
            return Task.FromResult(new OperationResult<ImmutableArray<WindowDescriptor>>(OperationStatus.Succeeded,
                EvidenceKind.Simulated, [Descriptor()]));
        }

        public Task<OperationResult<WindowObservation>> MoveAsync(WindowIdentity identity, ResolvedTarget target,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Moves++;
            _bounds = target.Bounds;
            return ObserveAsync(identity, new(target.Display, target.Bounds.Space, target.SnapshotRevision), token);
        }

        public Task<OperationResult<WindowObservation>> ActivateAsync(WindowIdentity identity, WindowOperationContext context,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Activations++;
            _state = WindowState.Foreground;
            return ObserveAsync(identity, context, token);
        }

        public Task<OperationResult<WindowObservation>> RestoreAsync(WindowIdentity identity, WindowOperationContext context,
            CancellationToken token) => ObserveAsync(identity, context, token);

        public Task<OperationResult<WindowObservation>> ObserveAsync(WindowIdentity identity, WindowOperationContext context,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(new OperationResult<WindowObservation>(OperationStatus.Succeeded,
                EvidenceKind.Simulated, new(Descriptor(), context.SnapshotRevision)));
        }

        public Task<OperationResult<WindowConstraints>> GetConstraintsAsync(WindowIdentity identity,
            WindowOperationContext context, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(new OperationResult<WindowConstraints>(OperationStatus.Unavailable,
                EvidenceKind.Simulated, null, "Use the explicit workflow fixture constraints."));
        }

        public IDisposable Subscribe(Action<WindowEvent> onEvent) => new EmptySubscription();

        private sealed class EmptySubscription : IDisposable
        {
            public void Dispose() { }
        }

        private WindowDescriptor Descriptor() => new(_id, DateTimeOffset.UnixEpoch, _bounds, _state,
            WindowCapabilities.Observe | WindowCapabilities.Move | WindowCapabilities.Activate, WindowReadiness.Ready);
    }
}

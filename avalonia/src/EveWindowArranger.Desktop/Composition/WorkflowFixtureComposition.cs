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
    internal const string NativeSwitch = "--native-workflow-fixture";

    internal static WorkflowWindow Create(string[] args)
    {
        if (args is not [var mode, "--data-root", var root] || (mode != Switch && mode != NativeSwitch) ||
            !Path.IsPathFullyQualified(root) ||
            !string.Equals(Path.GetFullPath(root), Environment.GetEnvironmentVariable("EVE_FOUNDATION_TEST_ROOT"),
                StringComparison.OrdinalIgnoreCase) ||
            !Directory.Exists(root) || Directory.EnumerateFileSystemEntries(root).Any())
            throw new ArgumentException("Fixture workflows require a fresh data directory from the verification runner.");

        var useNative = mode == NativeSwitch;
        var space = CoordinateSpace.WindowsPhysicalPixels;
        var displays = useNative ? WindowsDisplaySource.CreateNative() : CreateSimulatedDisplay();
        var snapshot = displays.GetSnapshotAsync(CancellationToken.None).GetAwaiter().GetResult();
        var display = useNative
            ? snapshot.Displays.OrderByDescending(candidate => candidate.IsPrimary).FirstOrDefault(candidate =>
                candidate.Identity.DevicePath is not null && candidate.UiScale == 1 &&
                candidate.WorkArea.Width is >= 1240 and < 2400 && candidate.WorkArea.Height >= 880)
            : snapshot.Displays.Single();
        if (display is null)
        {
            const string reason = "No unambiguous 100% scale work area fits the verified synthetic fixture envelope.";
            File.WriteAllText(Path.Combine(root, "workflow-blocked.txt"), reason);
            throw new InvalidOperationException(reason);
        }

        var interpreter = Environment.GetEnvironmentVariable("EVE_NATIVE_WORKFLOW_INTERPRETER") ?? "";
        var script = Environment.GetEnvironmentVariable("EVE_NATIVE_WORKFLOW_SCRIPT") ?? "";
        var positions = useNative
            ? ImmutableArray.Create(new LayoutPosition("fixture-left", "fixture-display", new(0, 0, 0.5, 1)),
                new LayoutPosition("fixture-right", "fixture-display", new(0.5, 0, 0.5, 1)))
            : ImmutableArray.Create(new LayoutPosition("fixture-position", "fixture-display", new(0, 0, 1, 1)));
        var layout = new LayoutDefinition(useNative ? "fixture-halves" : "fixture-full", ImmutableDictionary<string, double>.Empty,
            positions, OverflowPolicy.ReportCapacity, useNative ? OverlapPolicy.Allow : OverlapPolicy.Disallow);
        var recipe = new WorkflowRecipe(layout, [new("fixture-display", new())]);
        var settings = new AppSettingsV2(null, AppPreferences.Default with { TrayAction = TrayAction.OpenPanel });
        var store = new JsonSettingsStore();
        var bindings = new WindowsMonitorBindingResolver();
        var settingsRoot = Path.Combine(root, "workflow-settings");

        var simulation = useNative ? null : new SimulatedFixtureWindow(new(30, 40, 1200, 850, space));
        var native = useNative ? NativeWorkflowFixtures.Start(root, interpreter, script) : null;
        ArrangementEngine? engine = null;
        WorkflowViewModel? model = null;
        IDisposable? evidenceSubscription = null;
        BatchOutcome? lastOutcome = null;
        try
        {
            IWindowBackend backend = native is null ? simulation! : native.Backend;
            engine = new ArrangementEngine(displays, backend, bindings.ResolveSaved);
            evidenceSubscription = engine.Subscribe(_ => { }, outcome => Volatile.Write(ref lastOutcome, outcome));
            model = new WorkflowViewModel(settings, recipe, snapshot, [new(useNative ? "Fixture halves" : "Full work area", layout)],
                displays, bindings, null, current => current.Revision == snapshot.Revision
                    ? [new(ConstraintState.Known, new(1200, 850, space), display.Id, space, current.Revision,
                        useNative ? ConstraintEvidenceSource.Measured : ConstraintEvidenceSource.Simulated,
                        "Fixture envelope for this display and revision.")]
                    : [],
                engine, store, settingsRoot, new WorkflowShellAdapter(new DisabledShell()));
            model.SelectedDisplay = model.DisplayChoices.Single(choice => choice.Display.Id == display.Id);

            var evidence = new WorkflowFixtureEvidence(root);
            void WriteEvidence()
            {
                evidence.Write(JsonSerializer.Serialize(new
                {
                    model.Status,
                    model.SettingsFeedback,
                    Preview = model.Preview?.Status.ToString(),
                    Findings = model.Preview?.Findings.Select(finding => finding.Kind.ToString()),
                    ActiveAssignments = engine.ReadState().Assignments.Length,
                    Outcome = Volatile.Read(ref lastOutcome),
                    Discoveries = simulation?.Discoveries,
                    Moves = simulation?.Moves,
                    Activations = simulation?.Activations,
                    SettingsSaved = File.Exists(Path.Combine(settingsRoot, JsonSettingsStore.FileName)),
                    FixtureFrame = native?.Capture(),
                    Displays = snapshot.Displays.Select(surface => new { surface.Bounds, surface.WorkArea, surface.UiScale }),
                    SelectedWorkArea = display.WorkArea,
                    MissedEvidenceWrites = evidence.MissedWrites
                }));
            }

            // Capture the frame after the engine's terminal evidence reaches the UI dispatcher.
            model.PropertyChanged += (_, _) => WriteEvidence();
            var view = new WorkflowWindow(model)
            {
                Title = useNative ? "Anchor Up native fixture workflows" : "Anchor Up fixture workflows"
            };
            view.Closed += (_, _) =>
            {
                evidenceSubscription.Dispose();
                try { engine.Dispose(); }
                finally { native?.Dispose(); }
            };
            WriteEvidence();
            return view;
        }
        catch
        {
            try { model?.Dispose(); }
            finally
            {
                evidenceSubscription?.Dispose();
                try { engine?.Dispose(); }
                finally { native?.Dispose(); }
            }
            throw;
        }
    }

    private static WindowsDisplaySource CreateSimulatedDisplay()
    {
        var geometry = new WindowsDisplayGeometry("workflow-fixture", new(0, 0, 1920, 1080),
            new(0, 0, 1920, 1040), new(1920, 1080), 96, true);
        var identity = new WindowsDisplayIdentity(geometry.SourceKey, new(DevicePath: @"fixture\workflow"), "Fixture display");
        return new(_ => new([geometry], [identity]));
    }

    private sealed class DisabledShell : IWorkflowShellHost
    {
        public OperationResult<IDisposable> Register(AppPreferences settings, Action onDefaultTrayAction,
            Action<AppShellRequest> onRequest) => Unavailable();
        public OperationResult<IDisposable> ShowDisplayLabels(DisplaySnapshot snapshot) => Unavailable();

        private static OperationResult<IDisposable> Unavailable() => new(OperationStatus.Unavailable,
            EvidenceKind.Simulated, null, "Native shell effects are disabled in fixture workflows.");
    }

    private sealed class SimulatedFixtureWindow(DesktopRect initial) : IWindowBackend, IBatchWindowBackend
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

        public Task<OperationResult<WindowObservation>> ResizeWithoutActivationOrReorderAsync(DisplaySnapshot capture,
            WindowIdentity identity, ResolvedTarget target, CancellationToken token) =>
            MoveAsync(identity, new(capture, target.Display), target, token);

        public Task<OperationResult<WindowObservation>> CorrectPositionAsync(DisplaySnapshot capture, WindowIdentity identity,
            ResolvedTarget target, DesktopRect source, CancellationToken token) =>
            MoveAsync(identity, new(capture, target.Display), target, token);

        public Task<OperationResult<StackObservation>> RestackWithinBandsAsync(DisplaySnapshot capture,
            ImmutableArray<StackEntry> order, CancellationToken token) =>
            ObserveStackAsync(capture, [.. order.Select(entry => entry.Identity)], token);

        public Task<OperationResult<StackObservation>> ObserveStackAsync(DisplaySnapshot capture,
            ImmutableArray<WindowIdentity> identities, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(new OperationResult<StackObservation>(OperationStatus.Succeeded, EvidenceKind.Simulated,
                new([new(_id, WindowBand.Normal)], _state.HasFlag(WindowState.Foreground) ? _id : null)));
        }

        public Task<OperationResult<WindowObservation>> MoveAsync(WindowIdentity identity, WindowOperationContext context, ResolvedTarget target,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Moves++;
            _bounds = target.Bounds;
            return ObserveAsync(identity, context, token);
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

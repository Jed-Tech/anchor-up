using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EveWindowArranger.Core.Configuration;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Desktop.Platform;
using EveWindowArranger.Desktop.ViewModels;
using EveWindowArranger.Desktop.Views;
using EveWindowArranger.TestSupport;
using EveWindowArranger.Windows.Displays;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Desktop.Tests.Workflows;

public class PrivateWindowTests
{
    [AvaloniaFact]
    public void NavigationAndCountNeverArrange()
    {
        using var f = new Fixture();
        for (var i = 0; i <= 3; i++)
        {
            f.Counter.Value = i;
            Click(f.Window, Find<Button>(f.Window, "WindowsTab"));
            Click(f.Window, Find<Button>(f.Window, "ClientsTab"));
            Assert.Equal($"{i} EVE {(i == 1 ? "client" : "clients")} open.", Find<TextBlock>(f.Window, "ClientCount").Text);
        }
        f.Counter.Fail = true;
        Click(f.Window, Find<Button>(f.Window, "WindowsTab"));
        Click(f.Window, Find<Button>(f.Window, "ClientsTab"));
        Assert.Equal("Client count unavailable.", Find<TextBlock>(f.Window, "ClientCount").Text);
        Assert.Equal(0, f.Engine.Starts);
        Assert.DoesNotContain(f.Window.GetVisualDescendants().OfType<Control>(), c => AutomationProperties.GetAutomationId(c) is "IdentifyDisplays" or "HideToTray" or "ActivateShell" or "DefaultTrayAction");
    }
    [AvaloniaFact]
    public void FocusedNavigationAndSettingsEnterDoNotArrange()
    {
        using var f = new Fixture();
        var windows = Find<Button>(f.Window, "WindowsTab");
        windows.Focus();
        Key(f.Window, PhysicalKey.Enter);
        Assert.Equal(0, f.Engine.Starts);
        var settings = Find<Button>(f.Window, "SettingsTab");
        settings.Focus();
        Key(f.Window, PhysicalKey.Enter);
        Find<CheckBox>(f.Window, "Diagnostics").Focus();
        Key(f.Window, PhysicalKey.Enter);
        Assert.Equal(0, f.Engine.Starts);
    }
    [AvaloniaFact]
    public async Task NavigationSelectionAndRefreshDoNotStartArrangement()
    {
        using var f = new Fixture();
        var clients = Find<ToggleButton>(f.Window, "ClientsTab");
        var windows = Find<ToggleButton>(f.Window, "WindowsTab");
        var settings = Find<ToggleButton>(f.Window, "SettingsTab");
        Assert.True(clients.IsChecked);
        windows.Focus(); Key(f.Window, PhysicalKey.Space);
        Assert.True(windows.IsChecked); Assert.False(clients.IsChecked);
        await f.Model.RefreshCommand.ExecuteAsync(null);
        settings.Focus(); Key(f.Window, PhysicalKey.Space);
        Assert.True(settings.IsChecked); Assert.False(windows.IsChecked);
        clients.Focus(); Key(f.Window, PhysicalKey.Space);
        Assert.True(clients.IsChecked); Assert.False(settings.IsChecked);
        Assert.Equal(0, f.Engine.Starts);
    }
    [AvaloniaFact]
    public void TabOrderAndPaneVisibilityFollowSelection()
    {
        using var f = new Fixture();
        var window = f.Window;
        var clients = Find<ToggleButton>(window, "ClientsTab");
        var windows = Find<ToggleButton>(window, "WindowsTab");
        var settings = Find<ToggleButton>(window, "SettingsTab");
        var all = Find<Button>(window, "ArrangeAll");
        var next = Find<Button>(window, "ArrangeNew");
        Assert.True(clients.Focus());
        foreach (var expected in new Control[] { windows, settings, all, next })
        {
            Key(window, PhysicalKey.Tab);
            Assert.Same(expected, window.FocusManager!.GetFocusedElement());
        }
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Control>(), c => AutomationProperties.GetAutomationId(c) is "DisplaySelection" or "Diagnostics" && c.IsEffectivelyVisible);
        Click(window, windows);
        Assert.True(windows.IsChecked);
        Assert.True(Find<ComboBox>(window, "DisplaySelection").IsEffectivelyVisible);
        Assert.True(Find<ComboBox>(window, "BindingSelection").IsEffectivelyVisible);
        Assert.True(Find<ComboBox>(window, "PresetSelection").IsEffectivelyVisible);
        Assert.True(Find<ComboBox>(window, "PositionSelection").IsEffectivelyVisible);
        Assert.True(Find<Button>(window, "AssignDisplay").IsEffectivelyVisible);
        Assert.True(Find<Button>(window, "RefreshDisplays").IsEffectivelyVisible);
        Assert.True(Find<Button>(window, "MoveEarlier").IsEffectivelyVisible);
        Assert.True(Find<Button>(window, "MoveLater").IsEffectivelyVisible);
        Assert.True(window.GetVisualDescendants().OfType<TopologyPreview>().Single().IsEffectivelyVisible);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Control>(), c => AutomationProperties.GetAutomationId(c) == "Diagnostics");
        Click(window, settings);
        Assert.True(settings.IsChecked);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<ComboBox>(), c => AutomationProperties.GetAutomationId(c) == "DisplaySelection" && c.IsEffectivelyVisible);
        Assert.True(Find<CheckBox>(window, "Diagnostics").IsEffectivelyVisible);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<TextBox>(), box => box.TemplatedParent is null);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<TextBlock>(), t => t.Text is "Shortcuts" or "Default tray action");
        Assert.Equal(0, f.Engine.Starts);
    }
    [AvaloniaFact]
    public void EnterOnPassiveWindowsSettingsAndFocusedClientsNavigationDoesNotArrange()
    {
        using var f = new Fixture();
        var window = f.Window;
        window.Focusable = true;
        Click(window, Find<ToggleButton>(window, "WindowsTab"));
        Assert.True(window.Focus()); Key(window, PhysicalKey.Enter);
        Click(window, Find<ToggleButton>(window, "SettingsTab"));
        Assert.True(window.Focus()); Key(window, PhysicalKey.Enter);
        var logging = Find<CheckBox>(window, "Diagnostics");
        Assert.True(logging.Focus()); Key(window, PhysicalKey.Enter);
        var clients = Find<ToggleButton>(window, "ClientsTab");
        Assert.True(clients.Focus()); Key(window, PhysicalKey.Enter);
        Assert.True(clients.IsChecked);
        Key(window, PhysicalKey.Enter);
        Assert.Equal(0, f.Engine.Starts);
    }
    [AvaloniaFact]
    public async Task RefreshAndActivationPreserveTerminalFeedbackWithoutStarting()
    {
        using var f = new Fixture();
        Assert.Equal(0, f.Engine.Starts);
        f.Window.Activate();
        await f.Model.RefreshCommand.ExecuteAsync(null);
        Assert.Equal(0, f.Engine.Starts);
        await f.Model.ArrangeAllCommand.ExecuteAsync(null);
        Assert.Equal("Arrangement complete.", f.Model.PrivateFeedback);
        f.Window.Activate();
        await f.Model.RefreshCommand.ExecuteAsync(null);
        Click(f.Window, Find<ToggleButton>(f.Window, "WindowsTab"));
        Click(f.Window, Find<ToggleButton>(f.Window, "ClientsTab"));
        Assert.Equal("Arrangement complete.", Find<TextBlock>(f.Window, "ArrangeStatus").Text);
        Assert.Equal(1, f.Engine.Starts);
    }
    [AvaloniaFact]
    public async Task FocusedNewRunsNewAndFeedbackSurvivesNavigation()
    {
        using var f = new Fixture();
        var next = Find<Button>(f.Window, "ArrangeNew");
        next.Focus(); Key(f.Window, PhysicalKey.Enter);
        await f.Model.ArrangeNewCommand.ExecutionTask!.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(ArrangeMode.New, f.Engine.LastRequest!.Mode);
        Assert.Equal("Arrangement complete.", f.Model.PrivateFeedback);
        Click(f.Window, Find<Button>(f.Window, "WindowsTab"));
        Click(f.Window, Find<Button>(f.Window, "ClientsTab"));
        Assert.Equal("Arrangement complete.", f.Model.PrivateFeedback);
    }
    [AvaloniaFact]
    public async Task PassiveClientsEnterRunsAll()
    {
        using var f = new Fixture();
        f.Window.Focus();
        Key(f.Window, PhysicalKey.Enter);
        await f.Model.ArrangeAllCommand.ExecutionTask!.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(ArrangeMode.All, f.Engine.LastRequest!.Mode);
    }
    [AvaloniaFact]
    public void PendingAssignmentsBlockEnter()
    {
        using var f = new Fixture(pending: true);
        f.Window.Focus();
        Key(f.Window, PhysicalKey.Enter);
        Assert.Equal(0, f.Engine.Starts);
    }
    [AvaloniaTheory]
    [InlineData(BatchStatus.Completed, "Arrangement complete.")]
    [InlineData(BatchStatus.Failed, "Could not arrange clients.")]
    [InlineData(BatchStatus.Cancelled, "Arrangement cancelled.")]
    public async Task TerminalFeedbackComesFromOutcome(BatchStatus status, string expected)
    {
        using var f = new Fixture(outcome: status switch { BatchStatus.Failed => S08Failed, BatchStatus.Cancelled => S08Cancelled, _ => S08Completed });
        await f.Model.ArrangeAllCommand.ExecuteAsync(null);
        Assert.Equal(expected, f.Model.PrivateFeedback);
        Assert.Equal(expected, Find<TextBlock>(f.Window, "ArrangeStatus").Text);
    }
    [AvaloniaFact]
    public async Task BusyShowsCancelAndBlocksSecondEnter()
    {
        using var f = new Fixture(waitForCancel: true);
        var running = f.Model.ArrangeAllCommand.ExecuteAsync(null);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Arranging clients…", f.Model.PrivateFeedback);
        Assert.True(Find<Button>(f.Window, "CancelArrangement").IsVisible);
        f.Window.Focus(); Key(f.Window, PhysicalKey.Enter);
        Assert.Equal(1, f.Engine.Starts);
        var cancel = Find<Button>(f.Window, "CancelArrangement");
        Assert.True(cancel.Focus()); Key(f.Window, PhysicalKey.Enter);
        await running.WaitAsync(TimeSpan.FromSeconds(3));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Arrangement cancelled.", f.Model.PrivateFeedback);
        Assert.False(Find<Button>(f.Window, "CancelArrangement").IsVisible);
    }
    [AvaloniaFact]
    public async Task EmptyOutcomeReportsNoClients()
    {
        using var f = new Fixture(outcome: S08Completed with { Counts = new(0, 0, 0, 0, 0), Windows = [] });
        await f.Model.ArrangeAllCommand.ExecuteAsync(null);
        Assert.Equal("No clients to arrange.", f.Model.PrivateFeedback);
    }
    private static T Find<T>(PrivateWindow window, string id) where T : Control => window.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == id);
    private static void Key(PrivateWindow window, PhysicalKey key) { window.KeyPressQwerty(key, RawInputModifiers.None); window.KeyReleaseQwerty(key, RawInputModifiers.None); Dispatcher.UIThread.RunJobs(); }
    private static void Click(PrivateWindow window, Control control) { var p = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value; window.MouseDown(p, MouseButton.Left); window.MouseUp(p, MouseButton.Left); Dispatcher.UIThread.RunJobs(); }
    private sealed class Counter : IClientCounter { public int Value; public bool Fail; public int Read() => Fail ? throw new InvalidOperationException() : Value; }
    private sealed class Fixture : IDisposable
    {
        public Counter Counter { get; } = new();
        public ScriptedEngine Engine { get; }
        public WorkflowViewModel Model { get; }
        public PrivateWindow Window { get; }
        public Fixture(bool pending = false, BatchOutcome? outcome = null, bool waitForCancel = false)
        {
            Engine = new(outcome ?? S08Completed, waitForCancel);
            var displays = new ScriptedDisplays(S01, []);
            var bindings = new Bindings();
            Model = new(S09, new(Compatibility, [new("m1", new()), new("m2", new())]), S01,
                [new("Compatibility", Compatibility)], displays, bindings,
                new ScriptedLayout(_ => S02Expected), _ => [InstallationMinimum], Engine, new JsonSettingsStore(),
                Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()), new WorkflowShellAdapter(new Host()), requireExplicitAssignment: pending);
            Window = new(Model, Counter); Window.Show(); Dispatcher.UIThread.RunJobs();
        }
        public void Dispose() => Window.Close();
    }
    private sealed class Bindings : IMonitorBindingResolver
    {
        public System.Collections.Immutable.ImmutableArray<MonitorMatchResult> Resolve(System.Collections.Immutable.ImmutableArray<EvidenceBinding> bindings, DisplaySnapshot snapshot) =>
            [.. bindings.Select(binding => new MonitorMatchResult(binding.Id, MonitorMatchStatus.Resolved, [binding.Id == "m1" ? Left : Right]))];
    }
    private sealed class Host : IWorkflowShellHost
    {
        public OperationResult<IDisposable> Register(AppPreferences settings, Action action, Action<AppShellRequest> request) => new(OperationStatus.Unavailable, EvidenceKind.Simulated, null);
        public OperationResult<IDisposable> ShowDisplayLabels(DisplaySnapshot snapshot) => new(OperationStatus.Unavailable, EvidenceKind.Simulated, null);
    }
}

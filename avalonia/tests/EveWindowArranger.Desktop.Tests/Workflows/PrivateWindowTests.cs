using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Automation.Peers;
using Avalonia.Media;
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
    public void CompiledShellRemainsAccessibleAcrossDpiAndContrastChanges()
    {
        using var f = new Fixture();
        var window = f.Window;
        void Check(params string[] ids)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            foreach (var id in ids)
            {
                var control = Find<Control>(window, id);
                Assert.True(control.IsEffectivelyVisible, id);
                var peer = ControlAutomationPeer.CreatePeerForElement(control);
                Assert.NotNull(peer);
                Assert.Equal(id, peer.GetAutomationId());
                Assert.False(string.IsNullOrWhiteSpace(peer.GetName()), id);
                Assert.True(control.Bounds.Width > 0 && control.Bounds.Height > 0, id);
            }
        }
        Check("ClientsTab", "WindowsTab", "SettingsTab", "AboutTab", "ArrangeAll", "ArrangeNew");
        window.ApplyContrast(true, Brushes.White, Brushes.Black, Brushes.Blue, Brushes.DimGray);
        Click(window, window.SettingsTab);
        Check("RecordAll", "RecordNew", "ClearAll", "ClearNew", "TrayChoice", "StartWithWindows", "StartupCheck",
            "Diagnostics", "OpenSettingsFolder", "ResetApp", "ResetLayouts");
        Assert.Equal(Avalonia.Styling.ThemeVariant.Light, window.ActualThemeVariant);
        Assert.Equal(Brushes.Black.Color, Assert.IsAssignableFrom<ISolidColorBrush>(window.TrayChoice.Foreground).Color);
        Click(window, window.AboutTab);
        Check("ProjectLink", "LicenseLink", "CheckUpdates");
        Click(window, window.WindowsTab);
        Find<Button>(window, "EditMonitor1").Focus();
        Check("EditMonitor1", "MonitorOrder1", "IdentifyMonitors");
        Click(window, Find<Button>(window, "EditMonitor1"));
        Find<ComboBox>(window, "EditorPreset").SelectedIndex = 7;
        var draft = f.Model.Editor!;
        var frames = draft.Outlines;
        foreach (var (scale, dark) in new[] { (1.0, false), (1.5, false), (2.0, true), (1.0, true) })
        {
            if (scale == 2) window.ApplyContrast(true, Brushes.Black, Brushes.White, Brushes.Yellow, Brushes.LightGray);
            window.SetRenderScaling(scale);
            Check("WidthSlider", "WidthPixels", "HeightSlider", "HeightPixels",
                "EditorPreset", "CountMinus", "CountPlus", "ResetSize", "SaveMonitor", "CancelMonitor");
            Assert.Equal(scale, window.RenderScaling);
            Assert.Equal(dark ? Avalonia.Styling.ThemeVariant.Dark : Avalonia.Styling.ThemeVariant.Light,
                window.ActualThemeVariant);
            Assert.Same(draft, f.Model.Editor);
            Assert.Equal(frames, draft.Outlines);
        }
        Assert.Equal(0, f.Engine.Starts);
    }

    [AvaloniaFact]
    public void KeyboardFocusUsesWarmComboHighlightAndInsetGlassRing()
    {
        using var f = new Fixture();
        var window = f.Window;
        void CheckCombo(ComboBox combo)
        {
            Assert.True(combo.Focus(NavigationMethod.Tab));
            Dispatcher.UIThread.RunJobs();
            var fill = combo.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "HighlightBackground");
            Assert.Equal(Color.Parse("#514137"), Assert.IsAssignableFrom<ISolidColorBrush>(fill.Background).Color);
            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            var selected = Assert.IsType<ComboBoxItem>(combo.ContainerFromIndex(combo.SelectedIndex));
            Assert.Contains(selected.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.ContentPresenter>(),
                p => p.Background is ISolidColorBrush brush && brush.Color == Color.Parse("#514137"));
            combo.IsDropDownOpen = false;
        }
        Click(window, window.SettingsTab);
        CheckCombo(window.TrayChoice);
        Click(window, window.WindowsTab);
        Assert.False(window.UnavailableSection.IsVisible);
        var card = window.GetVisualDescendants().OfType<MonitorCard>().First();
        Assert.True(card.Glass.Focus(NavigationMethod.Tab));
        Dispatcher.UIThread.RunJobs();
        Assert.True(card.GlassFocus.IsVisible);
        Assert.Equal(new Thickness(3), card.GlassFocus.Margin);
        Assert.True(card.Chip.ZIndex > card.GlassFocus.ZIndex);
        Assert.Equal(new Thickness(2), card.GlassFocus.BorderThickness);
        CheckCombo(card.Order);
        Assert.False(card.GlassFocus.IsVisible);
        Assert.Equal(0, f.Engine.Starts);
    }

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
        Assert.Equal("Arrange unhandled EVE clients while preserving existing window positions.", ToolTip.GetTip(next));
        Assert.Equal(AutomationProperties.GetHelpText(next), ToolTip.GetTip(next));
        Assert.True(clients.Focus());
        foreach (var expected in new Control[] { windows, settings, Find<Button>(window, "AboutTab"), all, next })
        {
            Key(window, PhysicalKey.Tab);
            Assert.Same(expected, window.FocusManager!.GetFocusedElement());
        }
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Control>(), c => AutomationProperties.GetAutomationId(c) is "DisplaySelection" or "Diagnostics" && c.IsEffectivelyVisible);
        Click(window, windows);
        Assert.True(windows.IsChecked);
        Assert.True(Find<Button>(window, "IdentifyMonitors").IsEffectivelyVisible);
        Assert.True(Find<Button>(window, "EditMonitor1").IsEffectivelyVisible);
        Assert.Equal(1, Find<ComboBox>(window, "MonitorOrder1").SelectedIndex);
        Assert.Equal(2, Find<ComboBox>(window, "MonitorOrder2").SelectedIndex);
        Assert.False(Find<ToggleButton>(window, "UnavailableMonitors").IsChecked);
        Assert.Equal(584, window.Width);
        Assert.Equal(278, window.Height);
        var cards = window.GetVisualDescendants().OfType<MonitorCard>().ToArray();
        Assert.Equal(2, cards.Length);
        Assert.All(cards, card => Assert.Equal(new Size(219, 123), card.Bounds.Size));
        Assert.True(cards[0].Bounds.Right < cards[1].Bounds.Left);
        var selected = 0;
        f.Model.EditMonitorRequested += tile => selected = tile.Surface.Number;
        Find<Button>(window, "EditMonitor2").Focus();
        Key(window, PhysicalKey.Enter);
        Assert.Equal(2, selected);
        Assert.False(windows.IsEffectivelyVisible);
        Click(window, Find<Button>(window, "CancelMonitor"));
        Assert.True(windows.IsEffectivelyVisible);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<Control>(), c => AutomationProperties.GetAutomationId(c) == "Diagnostics" && c.IsEffectivelyVisible);
        Click(window, settings);
        Assert.True(settings.IsChecked);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<ComboBox>(), c => AutomationProperties.GetAutomationId(c) == "MonitorOrder1" && c.IsEffectivelyVisible);
        Assert.True(Find<CheckBox>(window, "Diagnostics").IsEffectivelyVisible);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<TextBox>(), box => box.TemplatedParent is null);
        Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Default tray action");
        Assert.Equal(433, window.Height);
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
        Assert.Equal("Already arranging clients.", ToolTip.GetTip(f.Window.ArrangeAll));
        Assert.Equal("Stop arranging remaining clients. Windows already moved stay in place.", ToolTip.GetTip(cancel));
        Assert.Equal(AutomationProperties.GetHelpText(cancel), ToolTip.GetTip(cancel));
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
    [AvaloniaFact]
    public void OverviewCommitsReordersAndReviewsUnavailableWithoutMovingClients()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var engine = new ScriptedEngine(S08Completed);
        var displays = new ScriptedDisplays(S01, []);
        var missing = new MonitorSettings(new("missing", new(-1920, 0, 1920, 1080, Pixels)), false,
            MonitorPreset.Full, 1920, 1080, MissingSinceUtc: new DateOnly(2020, 1, 1));
        var store = new ScriptedSettings(root, SettingsJson.Write(new([missing], AppPreferences.Default)));
        using var model = new WorkflowViewModel(AppSettingsV2.Default, new(Compatibility, []), S01, [], displays,
            new WindowsMonitorBindingResolver(), null, _ => [], engine, store, root, new ScriptedShell());
        var window = new PrivateWindow(model, new Counter());
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            Click(window, Find<Button>(window, "WindowsTab"));
            Assert.Equal(0, Find<ComboBox>(window, "MonitorOrder2").SelectedIndex);
            Find<ComboBox>(window, "MonitorOrder2").SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, store.Saves);
            Assert.Equal(1, Find<ComboBox>(window, "MonitorOrder2").SelectedIndex);
            Assert.Equal(missing, model.Draft.Monitors!.Value[0]);
            var toggle = Find<ToggleButton>(window, "UnavailableMonitors");
            Assert.False(toggle.IsChecked);
            Click(window, toggle);
            Assert.True(Find<Button>(window, "ForgetMonitor-missing").IsEffectivelyVisible);
            Assert.True(Find<Button>(window, "ForgetOldMonitors").IsEffectivelyVisible);
            Assert.True(window.Height > 278);
            Click(window, Find<Button>(window, "ForgetOldMonitors"));
            var dialog = Assert.Single(window.OwnedWindows);
            Assert.Contains(dialog.GetVisualDescendants().OfType<TextBlock>(), text => text.Text?.Contains("2020-01-01") == true);
            dialog.Close(false);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, store.Saves);
            Click(window, toggle);
            Assert.Equal(278, window.Height);
            displays.Publish(new(2, [S01.Displays[0]]));
            Assert.Equal(2, model.Overview!.Missing.Length);
            Assert.Equal(2, store.Saves);
            Assert.Equal(0, engine.Starts);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void MixedAspectGridReservesSpaceForNarrowCaptions()
    {
        static DisplayDescriptor Screen(string id, int x, int y, int w, int h, int number)
        {
            var b = new DesktopRect(x, y, w, h, Pixels);
            return new(new(id), new(), b, b, new(w, h), 1, number == 1,
                "Wide monitor name with additional characters", number);
        }
        using var f = new Fixture();
        Click(f.Window, Find<Button>(f.Window, "WindowsTab"));
        f.Displays.Publish(new(2, [
            Screen(Left.Value, -1440, -2560, 1440, 2560, 1), Screen(Right.Value, 0, -1440, 3440, 1440, 2),
            Screen("c", -1920, 0, 1920, 1200, 3), Screen("d", 0, 0, 5120, 1440, 4)]));
        Dispatcher.UIThread.RunJobs();
        var cards = f.Window.GetVisualDescendants().OfType<MonitorCard>().ToArray();
        Assert.Equal([123d, 294, 197, 320], cards.Select(card => card.Width));
        Assert.Equal(219, cards[0].Height);
        Assert.True(cards[0].RightReserve > 0);
        Assert.True(cards[0].Bounds.Right + cards[0].RightReserve <= cards[1].Bounds.Left - 9);
        Assert.True(cards[0].Bounds.Bottom <= cards[2].Bounds.Top - 9);
        Assert.True(f.Window.Width > 584);
        Assert.Equal(511, f.Window.Height);
        f.Displays.Publish(new(3, [.. Enumerable.Range(0, 4).Select(i =>
            Screen(i == 0 ? Left.Value : i == 1 ? Right.Value : $"d{i}", i * 5120, 0, 5120, 1440, i + 1))]));
        Dispatcher.UIThread.RunJobs();
        var viewport = Find<ScrollViewer>(f.Window, "MonitorViewport");
        Assert.True(f.Window.Width <= 1120);
        Assert.True(viewport.Extent.Width > viewport.Viewport.Width);
        Assert.All(f.Window.GetVisualDescendants().OfType<MonitorCard>(), card => Assert.Equal(320, card.Bounds.Width));
    }

    [AvaloniaFact]
    public void EditorSliderTracksStayBrassOnPointerHover()
    {
        using var f = new Fixture();
        var window = f.Window;
        Click(window, window.WindowsTab);
        Click(window, Find<Button>(window, "EditMonitor1"));
        Find<ComboBox>(window, "EditorPreset").SelectedIndex = 7;
        Dispatcher.UIThread.RunJobs();
        foreach (var id in new[] { "WidthSlider", "HeightSlider" })
        {
            var slider = Find<Slider>(window, id);
            var point = slider.TranslatePoint(new Point(slider.Bounds.Width / 4, slider.Bounds.Height / 2), window)!.Value;
            window.MouseMove(point);
            Dispatcher.UIThread.RunJobs();
            Assert.True(slider.IsPointerOver);
            var filled = slider.GetVisualDescendants().OfType<RepeatButton>().Single(b => b.Name == "PART_DecreaseButton");
            var track = filled.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "TrackBackground");
            Assert.Equal(Color.Parse("#D4A15E"), Assert.IsAssignableFrom<ISolidColorBrush>(track.Background).Color);
        }
    }

    [AvaloniaFact]
    public void EditorSynchronizesControlsWithoutChangingTheWindowOrStartingArrangement()
    {
        using var f = new Fixture();
        var window = f.Window;
        Click(window, Find<Button>(window, "WindowsTab"));
        Click(window, Find<Button>(window, "EditMonitor1"));
        var editor = Assert.Single(window.GetVisualDescendants().OfType<MonitorEditor>());
        var height = window.Height;
        var slider = Find<Slider>(window, "WidthSlider");
        var pixels = Find<TextBox>(window, "WidthPixels");
        var preset = Find<ComboBox>(window, "EditorPreset");
        Assert.Equal(8, preset.ItemCount);
        Assert.False(editor.Stepper.IsVisible);
        Assert.True(editor.Reset.IsVisible);
        var resetCenter = editor.Reset.TranslatePoint(new Point(editor.Reset.Bounds.Width / 2, 0), window)!.Value;
        Assert.Equal(pixels.TranslatePoint(new Point(pixels.Bounds.Width / 2, 0), window)!.Value.X, resetCenter.X);
        Assert.Equal(8, editor.FooterDivider.TranslatePoint(default, window)!.Value.Y - resetCenter.Y - editor.Reset.Bounds.Height);
        Assert.Equal(8, editor.Save.TranslatePoint(default, editor.FooterDivider)!.Value.Y - editor.FooterDivider.Bounds.Height);
        preset.SelectedIndex = 0;
        Dispatcher.UIThread.RunJobs();
        Assert.False(editor.Reset.IsVisible);
        Assert.Equal(height, window.Height);
        preset.SelectedIndex = 2;
        Assert.True(editor.HeightAxis.Readout.IsVisible);
        preset.SelectedIndex = 7;
        Dispatcher.UIThread.RunJobs();
        Assert.True(editor.Stepper.IsVisible);
        Assert.Equal("# of clients per column", editor.CountLabel.Text);
        Click(window, editor.Plus);
        Assert.Equal(5, f.Model.Editor!.Value.Count);
        slider.Value = 1200;
        Assert.Equal("1200", pixels.Text);
        Assert.Same(slider, Find<Slider>(window, "WidthSlider"));
        Assert.True(pixels.Focus());
        pixels.Text = "1247";
        Key(window, PhysicalKey.Enter);
        Assert.Equal(1247, f.Model.Editor.Value.WidthPx);
        Assert.Equal(1247, slider.Value);
        Assert.True(editor.Dirty.IsVisible);
        Assert.Equal(height, window.Height);
        f.Model.Editor.SetCount(16);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(32, f.Model.Editor.Outlines.Length);
        preset.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(preset.IsDropDownOpen);
        preset.IsDropDownOpen = false;
        Click(window, editor.Reset);
        Assert.Equal(1040, f.Model.Editor.Value.WidthPx);
        Click(window, editor.Cancel);
        Assert.Null(f.Model.Editor);
        Assert.Null(f.Model.Draft.Monitors);
        Assert.Equal(0, f.Engine.Starts);
    }

    [AvaloniaFact]
    public void PreferredSizeSurvivesViewMinimumsAndSingleAxisResizing()
    {
        using var f = new Fixture();
        var window = f.Window;
        window.RememberUserSize(new Size(650, 200));
        Click(window, window.WindowsTab);
        Assert.Equal(new Size(650, 278), window.ClientSize);
        Assert.Equal(278, window.MinHeight);
        Click(window, Find<Button>(window, "EditMonitor1"));
        Assert.Equal(new Size(650, 725), window.ClientSize);
        Assert.Equal(725, window.MinHeight);
        Click(window, Find<Button>(window, "CancelMonitor"));
        Assert.Equal(new Size(650, 278), window.ClientSize);
        Click(window, window.SettingsTab);
        Assert.Equal(new Size(650, 433), window.ClientSize);
        Assert.Equal(433, window.MinHeight);
        window.RememberUserSize(new Size(700, 433));
        Click(window, window.AboutTab);
        Assert.Equal(new Size(700, 200), window.ClientSize);
        Assert.Equal("Mozilla Public License 2.0", Assert.IsType<TextBlock>(window.LicenseLink.Content).Text);
        Assert.Null(window.FindControl<Button>("NoticesLink"));
        Assert.True(window.Project.Bounds.Bottom <= window.AboutPane.Bounds.Height);
        Click(window, window.ClientsTab);
        Assert.Equal(new Size(700, 200), window.ClientSize);
        Assert.Equal(166, window.MinHeight);
        Assert.Equal(0, f.Engine.Starts);
    }

    [AvaloniaFact]
    public void WorkAreaTemporarilyClampsViewAndLargerUserPreference()
    {
        using var f = new Fixture();
        var window = f.Window;
        Click(window, window.SettingsTab);
        window.RememberUserSize(new Size(1200, 850));
        window.ApplyViewSize(new Size(510, 360));
        Assert.Equal(510, window.MinWidth);
        Assert.Equal(360, window.MinHeight);
        Assert.Equal(510, window.Width);
        Assert.Equal(360, window.Height);
        window.ApplyViewSize(new Size(1920, 1080));
        Assert.Equal(584, window.MinWidth);
        Assert.Equal(433, window.MinHeight);
        Assert.Equal(1200, window.Width);
        Assert.Equal(850, window.Height);
    }

    [AvaloniaFact]
    public void PortraitEditorLocksOnDisconnectAndScrollsWithFooterPinned()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var portrait = new DesktopRect(1920, 0, 1440, 2560, Pixels);
        var right = new DisplayDescriptor(Right, new(), portrait, portrait, new(1440, 2560), 1, false, "ASUS ProArt", 2);
        var source = new ScriptedDisplays(new(1, [S01.Displays[0], right]), []);
        var engine = new ScriptedEngine(S08Completed);
        var store = new ScriptedSettings(root);
        using var model = new WorkflowViewModel(AppSettingsV2.Default, new(Compatibility, []), source.Current, [], source,
            new WindowsMonitorBindingResolver(), null, _ => [], engine, store, root, new ScriptedShell());
        var window = new PrivateWindow(model, new Counter());
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            Click(window, Find<Button>(window, "WindowsTab"));
            Click(window, Find<Button>(window, "EditMonitor2"));
            var editor = Assert.Single(window.GetVisualDescendants().OfType<MonitorEditor>());
            editor.Preset.SelectedIndex = 6;
            Dispatcher.UIThread.RunJobs();
            Assert.True(editor.Stage.Height <= 452);
            Assert.Equal(1440d / 2560, editor.Stage.Width / editor.Stage.Height, 4);
            var frozen = model.Editor!.Outlines;
            source.Publish(S06);
            Dispatcher.UIThread.RunJobs();
            Assert.True(editor.Banner.IsVisible);
            Assert.Equal(frozen, model.Editor.Outlines);
            foreach (var control in new Control[] { editor.Save, editor.Preset, editor.WidthAxis.Scale,
                         editor.HeightAxis.Pixels, editor.Reset, editor.Plus, editor.Minus })
                Assert.False(control.IsEffectivelyEnabled);
            Assert.True(editor.Cancel.IsEffectivelyEnabled);
            window.ApplyViewSize(new Size(584, 400));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(180, editor.Stage.Height);
            Assert.True(editor.Middle.Extent.Height > editor.Middle.Viewport.Height);
            Assert.InRange(editor.Cancel.TranslatePoint(default, window)!.Value.Y, 0, 368);
            source.Publish(new(3, [S01.Displays[0], right]));
            Dispatcher.UIThread.RunJobs();
            Assert.False(editor.Banner.IsVisible);
            Assert.True(editor.Save.IsEffectivelyEnabled);
            Assert.Equal(0, store.Saves);
            Click(window, editor.Save);
            Assert.Null(model.Editor);
            Assert.Equal(1, store.Saves);
            Assert.Equal(MonitorPreset.DiagonalTiles, model.Draft.Monitors!.Value[1].Preset);
            Assert.True(Find<Button>(window, "WindowsTab").IsEffectivelyVisible);
            Assert.Equal(0, engine.Starts);
        }
        finally { window.Close(); }
    }

    private static T Find<T>(PrivateWindow window, string id) where T : Control => window.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == id);
    private static void Key(PrivateWindow window, PhysicalKey key) { window.KeyPressQwerty(key, RawInputModifiers.None); window.KeyReleaseQwerty(key, RawInputModifiers.None); Dispatcher.UIThread.RunJobs(); }
    private static void Click(PrivateWindow window, Control control) { var p = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value; window.MouseDown(p, MouseButton.Left); window.MouseUp(p, MouseButton.Left); Dispatcher.UIThread.RunJobs(); }
    private sealed class Counter : IClientCounter { public int Value; public bool Fail; public int Read() => Fail ? throw new InvalidOperationException() : Value; }
    private sealed class Fixture : IDisposable
    {
        public ScriptedDisplays Displays { get; } = new(S01, []);
        public Counter Counter { get; } = new();
        public ScriptedEngine Engine { get; }
        public WorkflowViewModel Model { get; }
        public PrivateWindow Window { get; }
        public Fixture(bool pending = false, BatchOutcome? outcome = null, bool waitForCancel = false)
        {
            Engine = new(outcome ?? S08Completed, waitForCancel);
            var displays = Displays;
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

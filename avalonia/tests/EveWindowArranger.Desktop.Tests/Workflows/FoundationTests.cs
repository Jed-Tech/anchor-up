using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Desktop.ViewModels;
using EveWindowArranger.Desktop.Views;
using EveWindowArranger.TestSupport;
using Xunit;
using static EveWindowArranger.TestSupport.Scenarios;

namespace EveWindowArranger.Desktop.Tests.Workflows;

public sealed class FoundationTests
{
    [AvaloniaFact]
    public void StartupAndSelectionLeaveTheEngineIdle()
    {
        var engine = new ScriptedEngine(S08Completed);
        using var model = new FoundationViewModel(engine, [S02, S02]);
        var window = Show(model);
        try
        {
            var presets = window.FindControl<ListBox>("SamplePresets")!;
            Assert.Equal(0, presets.SelectedIndex);
            Assert.Equal("Simulated: Ready", Status(window));
            Click(window, (ListBoxItem)presets.Items[1]!);
            Assert.Equal(1, model.SelectedIndex);
            Assert.Equal(0, engine.Starts);
            Assert.Null(engine.ReadState().ActiveBatch);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task ButtonsDispatchExplicitRunAndCancel()
    {
        var engine = new ScriptedEngine(S08Completed, waitForCancel: true);
        using var model = new FoundationViewModel(engine, [S02]);
        var window = Show(model);
        try
        {
            var run = window.FindControl<Button>("RunSample")!;
            var cancel = window.FindControl<Button>("CancelSample")!;
            Assert.False(cancel.IsEffectivelyEnabled);
            Click(window, run);
            Assert.Equal("Simulated: Busy", Status(window));
            Assert.Equal(ArrangeMode.All, engine.LastRequest!.Mode);
            Assert.True(cancel.IsEffectivelyEnabled);
            Click(window, cancel);
            await model.RunSampleCommand.ExecutionTask!.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.Equal("Simulated: Cancelled", Status(window));
            Assert.Equal(1, engine.Starts);
            Assert.Equal(1, engine.Cancels);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void FailureIsPresentedAsSimulated()
    {
        var engine = new ScriptedEngine(S08Failed);
        using var model = new FoundationViewModel(engine, [S02]);
        var window = Show(model);
        try
        {
            Click(window, window.FindControl<Button>("RunSample")!);
            Assert.Equal("Simulated: Failed. Synthetic batch failure.", Status(window));
        }
        finally
        {
            window.Close();
        }
    }

    private static FoundationWindow Show(FoundationViewModel model)
    {
        var window = new FoundationWindow { DataContext = model };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static string? Status(FoundationWindow window) => window.FindControl<TextBlock>("SampleStatus")!.Text;

    private static void Click(FoundationWindow window, Control control)
    {
        var center = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }
}

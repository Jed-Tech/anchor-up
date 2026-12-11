using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using EveWindowArranger.Desktop.ViewModels;

namespace EveWindowArranger.Desktop.Views;

public sealed partial class WorkflowWindow : Window
{
    public WorkflowWindow() => AvaloniaXamlLoader.Load(this);

    public WorkflowWindow(WorkflowViewModel model) : this()
    {
        DataContext = model;
        model.ShowPanelRequested += RestorePanel;
        model.HidePanelRequested += Hide;
        Closed += (_, _) =>
        {
            model.ShowPanelRequested -= RestorePanel;
            model.HidePanelRequested -= Hide;
            model.Dispose();
        };
    }

    private void RestorePanel()
    {
        if (!IsVisible)
            Show();
        Activate();
    }
}

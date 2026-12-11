using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using EveWindowArranger.Desktop.Composition;

namespace EveWindowArranger.Desktop;

public sealed class App : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var args = desktop.Args ?? [];
            desktop.MainWindow = args.Contains(WorkflowFixtureComposition.Switch, StringComparer.Ordinal)
                ? WorkflowFixtureComposition.Create(args)
                : FoundationComposition.Create(args);
        }

        base.OnFrameworkInitializationCompleted();
    }
}

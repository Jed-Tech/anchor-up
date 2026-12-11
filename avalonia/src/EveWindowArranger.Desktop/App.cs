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
            desktop.MainWindow = FoundationComposition.Create(desktop.Args ?? []);

        base.OnFrameworkInitializationCompleted();
    }
}

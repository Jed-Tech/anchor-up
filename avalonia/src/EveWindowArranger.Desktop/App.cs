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
            var fixture = args.Contains(WorkflowFixtureComposition.Switch, StringComparer.Ordinal);
#if DEBUG
            fixture |= args.Contains(WorkflowFixtureComposition.NativeSwitch, StringComparer.Ordinal);
#endif
            desktop.MainWindow = fixture ? WorkflowFixtureComposition.Create(args)
                : args.Contains("--data-root", StringComparer.Ordinal) ? FoundationComposition.Create(args)
                : WindowsPrivateComposition.Create();
        }

        base.OnFrameworkInitializationCompleted();
    }
}

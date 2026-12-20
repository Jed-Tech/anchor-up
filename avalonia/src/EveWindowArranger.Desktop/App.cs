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
            if (OperatingSystem.IsWindows() && args.Contains("--local", StringComparer.Ordinal))
            {
                if (args is not ["--data-root", var root, "--local"] ||
                    !Path.IsPathFullyQualified(root) || !Directory.Exists(root) ||
                    Directory.EnumerateFileSystemEntries(root).Any())
                    throw new ArgumentException("Local launch requires a fresh, absolute data directory.");
                ClientsComposition.Start(desktop, quiet: false, localRoot: root);
            }
            else if (fixture) desktop.MainWindow = WorkflowFixtureComposition.Create(args);
            else if (args.Contains("--data-root", StringComparer.Ordinal)) desktop.MainWindow = FoundationComposition.Create(args);
            else if (OperatingSystem.IsWindows()) ClientsComposition.Start(desktop, args.Contains("--startup"));
            else throw new PlatformNotSupportedException("Anchor Up requires Windows.");
        }

        base.OnFrameworkInitializationCompleted();
    }
}

using Avalonia;
using EveWindowArranger.Desktop.Composition;
using EveWindowArranger.Desktop.Platform;
using Velopack;

namespace EveWindowArranger.Desktop;

internal static class Program
{
    internal static SingleInstance? Instance { get; private set; }

    [STAThread]
    private static int Main(string[] args)
    {
        if (OperatingSystem.IsWindows())
        {
            VelopackApp.Build().SetAutoApplyOnStartup(false)
                .OnBeforeUninstallFastCallback(_ => StartupRegistration.Uninstall())
                .Run();
        }

        if (OperatingSystem.IsWindows() && !args.Contains("--data-root") && !args.Contains(WorkflowFixtureComposition.Switch)
#if DEBUG
            && !args.Contains(WorkflowFixtureComposition.NativeSwitch)
#endif
            )
        {
            var session = System.Diagnostics.Process.GetCurrentProcess().SessionId;
            Instance = SingleInstance.Acquire($"AnchorUp-EVE-{session}");
            if (Instance is null) return 0;
        }
        using var instance = Instance;
        return AppBuilder.Configure<App>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
    }
}

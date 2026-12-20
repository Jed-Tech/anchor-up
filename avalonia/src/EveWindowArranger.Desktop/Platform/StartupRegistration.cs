using System.Runtime.Versioning;
using Microsoft.Win32;
using Velopack.Locators;

namespace EveWindowArranger.Desktop.Platform;

internal static class StartupRegistration
{
    private const string AppId = "AnchorUp-EVE";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    internal static string? Command(string? installRoot, string? processPath, string assembly)
    {
        if (!string.IsNullOrWhiteSpace(installRoot))
            return $"\"{Path.Combine(installRoot, "Anchor Up.exe")}\" --startup";
        if (string.IsNullOrWhiteSpace(processPath)) return null;
        return Path.GetFileName(processPath).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase)
            ? $"\"{processPath}\" \"{assembly}\" --startup"
            : $"\"{processPath}\" --startup";
    }

    [SupportedOSPlatform("windows")]
    private static string? InstallRoot()
    {
        var locator = VelopackLocator.Current;
        return locator.AppId == AppId && !locator.IsPortable && locator.CurrentlyInstalledVersion != null
            ? locator.RootAppDir : null;
    }

    internal static void Uninstall()
    {
        if (!OperatingSystem.IsWindows()) return;
        // The uninstall callback runs before Avalonia or the tray exists.
        if (InstallRoot() is { } root && !Set(false, Command(root, null, "")))
            throw new IOException("Could not remove Anchor Up sign-in registration.");
    }

    [SupportedOSPlatform("windows")]
    internal static bool Set(bool enabled, string? onlyIfMatching = null)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key is null) return !enabled;
            if (!enabled)
            {
                if (onlyIfMatching is null ||
                    string.Equals(key.GetValue(AppId) as string, onlyIfMatching, StringComparison.OrdinalIgnoreCase))
                    key.DeleteValue(AppId, false);
                return true;
            }
            var command = Command(InstallRoot(), Environment.ProcessPath, typeof(WindowsShell).Assembly.Location);
            if (command is null) return false;
            key.SetValue(AppId, command);
            return true;
        }
        catch (Exception e) when (e is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            return false;
        }
    }
}

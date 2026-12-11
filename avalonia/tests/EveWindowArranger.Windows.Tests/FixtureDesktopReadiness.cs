using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace EveWindowArranger.Windows.Tests;

internal static class FixtureDesktopReadiness
{
    internal static string? GetBlockReason(int minimumIdleSeconds)
    {
        using var process = Process.GetCurrentProcess();
        if ((uint)process.SessionId != WTSGetActiveConsoleSessionId())
            return "The fixture process is outside the active local console session.";

        const uint readDesktopObjects = 1;
        var desktop = OpenInputDesktop(0, false, readDesktopObjects);
        if (desktop == 0)
            return "The input desktop is inaccessible or locked.";
        try
        {
            var name = new StringBuilder(256);
            const int objectName = 2;
            if (!GetUserObjectInformation(desktop, objectName, name, name.Capacity * sizeof(char), out _) ||
                !string.Equals(name.ToString(), "Default", StringComparison.OrdinalIgnoreCase))
                return "The normal desktop is not receiving input.";
        }
        finally
        {
            CloseDesktop(desktop);
        }

        var input = new LastInput { Size = (uint)Marshal.SizeOf<LastInput>() };
        if (!GetLastInputInfo(ref input))
            return "The last input time is unavailable.";
        var idleMilliseconds = unchecked((uint)Environment.TickCount - input.Tick);
        return idleMilliseconds < minimumIdleSeconds * 1000u
            ? $"The console received input in the last {minimumIdleSeconds} seconds."
            : null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInput
    {
        public uint Size;
        public uint Tick;
    }

    [DllImport("kernel32.dll")]
    private static extern uint WTSGetActiveConsoleSessionId();

    [DllImport("user32.dll")]
    private static extern nint OpenInputDesktop(uint flags, bool inherit, uint access);

    [DllImport("user32.dll")]
    private static extern bool CloseDesktop(nint desktop);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetUserObjectInformation(nint handle, int index, StringBuilder value, int length,
        out int needed);

    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LastInput input);
}

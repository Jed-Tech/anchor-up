using System.Collections.Immutable;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using EveWindowArranger.Core.Contracts;
using Microsoft.Win32.SafeHandles;
using static EveWindowArranger.Windows.WindowControl.FixtureNativeMethods;

namespace EveWindowArranger.Windows.WindowControl;

internal sealed class Win32FixtureDesktop : IFixtureDesktop
{
    private const int StyleIndex = -16;
    private const int ExtendedStyleIndex = -20;
    private const uint Topmost = 0x8;
    private const uint ToolWindow = 0x80;
    private const uint Resizable = 0x40000;
    private const uint Owner = 4;
    private const uint NextInStack = 2;
    private const int ShowWithoutActivation = 4;
    private const int ExtendedFrame = 9;
    private const nint MarkerValue = 1;
    private const uint AsyncNoActivate = 0x4000 | 0x200 | 0x10;
    private const uint NoMoveOrSize = 0x2 | 0x1;
    private const uint NoZOrder = 0x4;
    private readonly Dictionary<nint, PinnedWindow> _pins = [];

    private Win32FixtureDesktop() { }

    internal ImmutableArray<FixtureWindowRegistration> Registrations => [.. _pins.Values.Select(pin => pin.Window)];

    internal static Win32FixtureDesktop Attach(Guid runId, string autoHotkeyPath, IEnumerable<FixtureLaunch> launched)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("The synthetic desktop fixture requires Windows.");
        if (runId == Guid.Empty)
            throw new ArgumentException("A fixture run ID is required.", nameof(runId));
        ArgumentException.ThrowIfNullOrWhiteSpace(autoHotkeyPath);
        autoHotkeyPath = Path.GetFullPath(autoHotkeyPath);
        var executable = Path.GetFileName(autoHotkeyPath);
        if (!executable.Equals("AutoHotkey64.exe", StringComparison.OrdinalIgnoreCase) &&
            !executable.Equals("AutoHotkey32.exe", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The fixture uses the AutoHotkey v2 interpreter.", nameof(autoHotkeyPath));

        var desktop = new Win32FixtureDesktop();
        var numbers = new HashSet<int>();
        var processes = new HashSet<int>();
        try
        {
            foreach (var launch in launched)
            {
                if (!numbers.Add(launch.Number) || !processes.Add(launch.Process.Id))
                    throw new ArgumentException("Each fixture must have its own process and number.", nameof(launched));
                desktop.Pin(runId, launch, autoHotkeyPath);
            }
            if (desktop._pins.Count == 0)
                throw new ArgumentException("Supply at least one fixture handshake.", nameof(launched));
            return desktop;
        }
        catch
        {
            desktop.Dispose();
            throw;
        }
    }

    private void Pin(Guid runId, FixtureLaunch launch, string interpreterPath)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(launch.Number);
        var pid = launch.Process.Id;
        var expectedStart = launch.Process.StartTime.ToUniversalTime().ToFileTimeUtc();
        var hwnd = launch.HandshakeWindow;
        var thread = GetWindowThreadProcessId(hwnd, out var ownerPid);
        if (thread == 0 || ownerPid != (uint)pid || _pins.ContainsKey(hwnd))
            throw new InvalidOperationException("The handshake window is not owned by the launched fixture.");

        const uint queryAndSynchronize = 0x1000 | 0x00100000;
        var process = OpenProcess(queryAndSynchronize, false, (uint)pid);
        try
        {
            var executablePath = new StringBuilder(32768);
            var length = executablePath.Capacity;
            var title = new StringBuilder(128);
            var className = new StringBuilder(128);
            var expectedTitle = "EWD process fixture " + launch.Number.ToString(CultureInfo.InvariantCulture);
            if (process.IsInvalid || !QueryFullProcessImageName(process, 0, executablePath, ref length) ||
                !string.Equals(executablePath.ToString(), interpreterPath, StringComparison.OrdinalIgnoreCase) ||
                GetWindowText(hwnd, title, title.Capacity) == 0 || title.ToString() != expectedTitle ||
                GetClassName(hwnd, className, className.Capacity) == 0 || className.ToString() != "AutoHotkeyGUI" ||
                !IsEligibleFixtureWindow(hwnd))
                throw new InvalidOperationException("The handshake window did not match the expected synthetic fixture.");

            var token = new WindowIdentity(Guid.NewGuid().ToString("N"));
            var key = new FixtureWindowKey(runId, pid, DateTimeOffset.FromFileTime(expectedStart).ToUniversalTime(), token);
            var window = new FixtureWindowRegistration(key, hwnd, thread);
            var pin = new PinnedWindow(window, process, expectedStart, interpreterPath, className.ToString(),
                $"AnchorUp.Fixture.{runId:N}.{token.Token}");
            if (!HasExpectedOwner(pin) || !SetProp(hwnd, pin.Marker, MarkerValue))
                throw new InvalidOperationException("The fixture identity changed or its generation marker could not be installed.");
            try { _pins.Add(hwnd, pin); }
            catch
            {
                RemoveMarker(pin);
                throw;
            }
            if (!IsCurrent(window))
            {
                _pins.Remove(hwnd);
                RemoveMarker(pin);
                throw new InvalidOperationException("The fixture identity changed during registration.");
            }
        }
        catch
        {
            process.Dispose();
            throw;
        }
    }

    public bool IsCurrent(FixtureWindowRegistration window) =>
        _pins.TryGetValue(window.Handle, out var pin) && pin.Window == window &&
        HasExpectedOwner(pin) && GetProp(window.Handle, pin.Marker) == MarkerValue;

    public FixtureWindowSnapshot? ReadWindow(FixtureWindowRegistration window)
    {
        if (!IsCurrent(window))
            return null;
        var hwnd = window.Handle;
        var pin = _pins[hwnd];
        var style = unchecked((uint)GetWindowLong(hwnd, StyleIndex));
        var extended = unchecked((uint)GetWindowLong(hwnd, ExtendedStyleIndex));
        var isVisible = IsWindowVisible(hwnd);
        var owned = GetWindow(hwnd, Owner) != 0;
        var state = WindowState.Normal;
        if (IsIconic(hwnd))
            state |= WindowState.Minimized;
        if (IsZoomed(hwnd))
            state |= WindowState.Maximized;
        if (GetForegroundWindow() == hwnd)
            state |= WindowState.Foreground;
        var outer = ReadOuterBounds(hwnd);
        var visible = ReadVisibleBounds(hwnd);
        var ready = (state & (WindowState.Minimized | WindowState.Maximized)) != 0 || (outer is not null && visible is not null);
        return IsCurrent(window) ? new(window.Key, Path.GetFileName(pin.Path), pin.ClassName, pin.Path,
            isVisible, owned, style, extended, (extended & Topmost) != 0, outer, visible, state,
            ready ? WindowReadiness.Ready : WindowReadiness.Busy) : null;
    }

    public DesktopRect? ReadVisibleBounds(nint handle) =>
        _pins.TryGetValue(handle, out var pin) && IsCurrent(pin.Window) &&
        DwmGetWindowAttribute(handle, ExtendedFrame, out var rect, Marshal.SizeOf<NativeRect>()) == 0
            ? ToDesktopRect(rect) : null;

    public nint ReadForeground() => GetForegroundWindow();

    public ImmutableArray<nint> ReadZOrder()
    {
        var seen = new HashSet<nint>();
        var order = ImmutableArray.CreateBuilder<nint>();
        for (var hwnd = GetTopWindow(0); hwnd != 0; hwnd = GetWindow(hwnd, NextInStack))
        {
            if (!seen.Add(hwnd) || seen.Count > 32768)
                return default;
            order.Add(hwnd);
        }
        return order.Count == 0 ? default : order.ToImmutable();
    }

    public bool Restore(FixtureWindowRegistration window) =>
        IsEligibleFixtureWindow(window.Handle) && IsCurrent(window) && ShowWindowAsync(window.Handle, ShowWithoutActivation);

    public bool Move(FixtureWindowRegistration window, DesktopRect outerBounds) => Position(window, outerBounds, 0);

    public bool Correct(FixtureWindowRegistration window, DesktopRect outerBounds) => Position(window, outerBounds, 1);

    private bool Position(FixtureWindowRegistration window, DesktopRect outerBounds, uint flags)
    {
        var previous = SetThreadDpiAwarenessContext(-4);
        if (previous == 0)
            return false;
        try
        {
            var hwnd = window.Handle;
            if (!IsEligibleFixtureWindow(hwnd) || IsIconic(hwnd) || IsZoomed(hwnd) || !IsCurrent(window))
                return false;
            return SetWindowPos(hwnd, 0, checked((int)outerBounds.X), checked((int)outerBounds.Y),
                checked((int)outerBounds.Width), checked((int)outerBounds.Height), AsyncNoActivate | NoZOrder | flags);
        }
        finally { SetThreadDpiAwarenessContext(previous); }
    }

    public bool PlaceBehind(FixtureWindowRegistration window, FixtureWindowRegistration higher,
        bool topmost, CancellationToken token)
    {
        bool Valid(FixtureWindowRegistration item) =>
            IsEligibleFixtureWindow(item.Handle) && !IsIconic(item.Handle) && !IsZoomed(item.Handle) &&
            ((unchecked((uint)GetWindowLong(item.Handle, ExtendedStyleIndex)) & Topmost) != 0) == topmost &&
            IsCurrent(item);

        return window.Handle != higher.Handle && Valid(higher) && Valid(window) && !token.IsCancellationRequested &&
            SetWindowPos(window.Handle, higher.Handle, 0, 0, 0, 0, AsyncNoActivate | NoMoveOrSize);
    }

    public bool Activate(FixtureWindowRegistration window, bool preserveTopmost)
    {
        var hwnd = window.Handle;
        if (!CanRaise())
            return false;
        if (GetForegroundWindow() != hwnd)
        {
            if (!IsCurrent(window) || !SetForegroundWindow(hwnd))
                return false;
        }
        return CanRaise() && SetWindowPos(hwnd, preserveTopmost ? -1 : 0, 0, 0, 0, 0,
            AsyncNoActivate | NoMoveOrSize);

        bool CanRaise() => IsEligibleFixtureWindow(hwnd) && !IsIconic(hwnd) && !IsZoomed(hwnd) &&
            ((unchecked((uint)GetWindowLong(hwnd, ExtendedStyleIndex)) & Topmost) != 0) == preserveTopmost &&
            IsCurrent(window);
    }

    public IDisposable Subscribe(Action<FixtureDesktopEvent> onEvent) =>
        new FixtureWinEventSubscription(Registrations, onEvent);

    public void Dispose()
    {
        foreach (var pin in _pins.Values)
        {
            RemoveMarker(pin);
            pin.Process.Dispose();
        }
        _pins.Clear();
    }

    private static bool IsEligibleFixtureWindow(nint hwnd) =>
        IsWindowVisible(hwnd) && GetWindow(hwnd, Owner) == 0 &&
        (unchecked((uint)GetWindowLong(hwnd, StyleIndex)) & Resizable) != 0 &&
        (unchecked((uint)GetWindowLong(hwnd, ExtendedStyleIndex)) & ToolWindow) == 0;

    private static bool HasExpectedOwner(PinnedWindow pin)
    {
        const uint waitTimeout = 258;
        return GetWindowThreadProcessId(pin.Window.Handle, out var pid) == pin.Window.ThreadId &&
            pid == (uint)pin.Window.Key.ProcessId && WaitForSingleObject(pin.Process, 0) == waitTimeout &&
            GetProcessTimes(pin.Process, out var start, out _, out _, out _) && start == pin.CreationTime;
    }

    private static void RemoveMarker(PinnedWindow pin)
    {
        if (HasExpectedOwner(pin) && GetProp(pin.Window.Handle, pin.Marker) == MarkerValue)
            RemoveProp(pin.Window.Handle, pin.Marker);
    }

    private static DesktopRect? ReadOuterBounds(nint hwnd)
    {
        var previous = SetThreadDpiAwarenessContext(-4);
        if (previous == 0)
            return null;
        try { return GetWindowRect(hwnd, out var rect) ? ToDesktopRect(rect) : null; }
        finally { SetThreadDpiAwarenessContext(previous); }
    }

    private static DesktopRect? ToDesktopRect(NativeRect rect) =>
        rect.Right > rect.Left && rect.Bottom > rect.Top
            ? new(rect.Left, rect.Top, (long)rect.Right - rect.Left, (long)rect.Bottom - rect.Top,
                CoordinateSpace.WindowsPhysicalPixels)
            : null;

    private sealed record PinnedWindow(FixtureWindowRegistration Window, SafeProcessHandle Process, long CreationTime,
        string Path, string ClassName, string Marker);
}

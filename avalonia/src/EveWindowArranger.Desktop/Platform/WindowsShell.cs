using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using EveWindowArranger.Core.Contracts;
using EveWindowArranger.Windows.Displays;
using Microsoft.Win32;

namespace EveWindowArranger.Desktop.Platform;

[SupportedOSPlatform("windows")]
internal sealed class WindowsShell(bool allowStartupChanges = true) : IWorkflowShellHost, ITrayHost, ISystemBindings, IDisposable
{
    private const uint TrayMessage = 0x8001, Hotkey = 0x0312;
    private readonly uint _taskbarCreated = RegisterWindowMessage("TaskbarCreated");
    private readonly Dictionary<int, ShortcutChord> _keys = [];
    private int _next = 1;
    private Window _window = null!;
    private IconData _icon;
    private Action<AppShellRequest>? _request;
    private bool _disposed, _ownsIcon;
    public Func<TrayAction> LeftClick { get; set; } = () => TrayAction.OpenPanel;
    public Func<bool> CanArrange { get; set; } = () => false;
    public Func<bool> CanCancel { get; set; } = () => false;
    public event Action? Exit;
    public event Action<ShortcutChord>? Shortcut;
    public bool HasTray { get; private set; }

    public void Attach(Window window)
    {
        _window = window;
        _icon = new IconData
        {
            Size = Marshal.SizeOf<IconData>(), Window = window.TryGetPlatformHandle()!.Handle,
            Id = 1, Message = TrayMessage, Tip = "Anchor Up", Icon = ExtractIcon(0, Environment.ProcessPath!, 0)
        };
        _ownsIcon = _icon.Icon > 1;
        if (!_ownsIcon) _icon.Icon = LoadIcon(0, 32512);
        Win32Properties.AddWndProcHookCallback(window, WndProc);
    }

    public OperationResult<IDisposable> ShowDisplayLabels(DisplaySnapshot snapshot) => DisplayLabels.Show(snapshot);

    public OperationResult<IDisposable> Register(AppPreferences settings, Action onDefaultTrayAction,
        Action<AppShellRequest> onRequest)
    {
        _request = onRequest;
        AddIcon();
        return HasTray ? new(OperationStatus.Succeeded, EvidenceKind.Native, this)
            : new(OperationStatus.Unavailable, EvidenceKind.Native, null, "Tray icon unavailable. Keep Anchor Up open.");
    }

    private void AddIcon()
    {
        _icon.Flags = 1 | 2 | 4;
        HasTray = Shell_NotifyIcon(0, ref _icon);
    }

    public bool Notify(string message)
    {
        _icon.Flags = 16;
        _icon.InfoTitle = "Anchor Up";
        _icon.Info = message[..Math.Min(250, message.Length)];
        _icon.InfoFlags = 2;
        return HasTray && Shell_NotifyIcon(1, ref _icon);
    }

    private nint WndProc(nint hwnd, uint msg, nint wParam, nint lParam, ref bool handled)
    {
        if (_disposed) return 0;
        if (msg == _taskbarCreated && msg != 0)
        {
            AddIcon();
            if (!HasTray) Dispatch(4);
        }
        if (msg == Hotkey && _keys.TryGetValue((int)wParam, out var key))
        {
            handled = true;
            Shortcut?.Invoke(key);
        }
        if (msg == TrayMessage)
        {
            handled = true;
            if ((int)lParam == 0x202)
                Dispatch(LeftClick() switch { TrayAction.ArrangeAll => 1, TrayAction.ArrangeNew => 2, _ => 4 });
            if ((int)lParam == 0x205) ShowMenu();
        }
        return 0;
    }

    private void ShowMenu()
    {
        var menu = CreatePopupMenu();
        if (menu == 0) return;
        try
        {
            var flags = CanArrange() ? 0u : 1u;
            AppendMenu(menu, flags, 1, "Arrange all");
            AppendMenu(menu, flags, 2, "Arrange new");
            AppendMenu(menu, CanCancel() ? 0u : 1u, 3, "Cancel arrangement");
            AppendMenu(menu, 0x800, 0, "");
            AppendMenu(menu, 0, 4, "Open Anchor Up App");
            AppendMenu(menu, 0, 5, "Exit");
            GetCursorPos(out var point);
            SetForegroundWindow(_icon.Window);
            var choice = TrackPopupMenu(menu, 0x102, point.X, point.Y, 0, _icon.Window, 0);
            PostMessage(_icon.Window, 0, 0, 0);
            if (choice != 0) Dispatch(choice);
        }
        finally { DestroyMenu(menu); }
    }

    private void Dispatch(int choice) => Dispatcher.UIThread.Post(() =>
    {
        if (_disposed) return;
        if (choice == 5) Exit?.Invoke();
        else _request?.Invoke(choice switch
        {
            1 => AppShellRequest.ArrangeAll, 2 => AppShellRequest.ArrangeNew,
            3 => AppShellRequest.Cancel, _ => AppShellRequest.OpenPanel
        });
    });

    public bool Register(ShortcutChord chord)
    {
        var mods = 0x4000u; // MOD_NOREPEAT
        if (chord.Modifiers.HasFlag(ShortcutModifiers.Control)) mods |= 2;
        if (chord.Modifiers.HasFlag(ShortcutModifiers.Alt)) mods |= 1;
        if (chord.Modifiers.HasFlag(ShortcutModifiers.Shift)) mods |= 4;
        var key = chord.Key switch
        {
            "LEFT" => 37, "RIGHT" => 39, "UP" => 38, "DOWN" => 40, "HOME" => 36, "END" => 35,
            "PAGEUP" => 33, "PAGEDOWN" => 34, "INSERT" => 45, "DELETE" => 46, "BACKSPACE" => 8,
            "TAB" => 9, "ENTER" => 13, "SPACE" => 32,
            { Length: 1 } k when char.IsAsciiLetterOrDigit(k[0]) => (int)k[0],
            { Length: 1 } k => VkKeyScan(k[0]),
            _ => 111 + int.Parse(chord.Key.AsSpan(1))
        };
        if (key < 0) return false;
        if ((key & 256) != 0) mods |= 4;
        if ((key & 512) != 0) mods |= 2;
        if ((key & 1024) != 0) mods |= 1;
        var id = _next++;
        if (!RegisterHotKey(_icon.Window, id, mods, (uint)key & 255)) return false;
        _keys.Add(id, chord);
        return true;
    }

    public bool Release(ShortcutChord chord)
    {
        var id = _keys.FirstOrDefault(p => p.Value == chord).Key;
        return id == 0 || UnregisterHotKey(_icon.Window, id) && _keys.Remove(id);
    }

    public bool SetStartup(bool enabled)
    {
        if (!allowStartupChanges) return false;
        try
        {
            const string path = @"Software\Microsoft\Windows\CurrentVersion\Run";
            const string name = "AnchorUp-EVE";
            using var key = Registry.CurrentUser.OpenSubKey(path, writable: true);
            if (key is null) return !enabled;
            if (!enabled) key.DeleteValue(name, false);
            else
            {
                var executable = Environment.ProcessPath;
                if (string.IsNullOrWhiteSpace(executable)) return false;
                var command = $"\"{executable}\"";
                if (Path.GetFileName(executable).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase))
                    command += $" \"{typeof(WindowsShell).Assembly.Location}\"";
                key.SetValue(name, command + " --startup");
            }
            return true;
        }
        catch (Exception e) when (e is UnauthorizedAccessException or IOException or System.Security.SecurityException) { return false; }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        foreach (var id in _keys.Keys) UnregisterHotKey(_icon.Window, id);
        if (HasTray) Shell_NotifyIcon(2, ref _icon);
        Win32Properties.RemoveWndProcHookCallback(_window, WndProc);
        if (_ownsIcon) DestroyIcon(_icon.Icon);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct IconData
    {
        public int Size;
        public nint Window;
        public uint Id, Flags, Message;
        public nint Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip;
        public uint State, StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info;
        public uint Timeout;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string InfoTitle;
        public uint InfoFlags;
        public Guid Guid;
        public nint BalloonIcon;
    }
    [StructLayout(LayoutKind.Sequential)] private struct Point { public int X, Y; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern bool Shell_NotifyIcon(uint action, ref IconData data);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern nint ExtractIcon(nint instance, string file, int index);
    [DllImport("user32.dll")] private static extern nint LoadIcon(nint instance, nint id);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(nint icon);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterWindowMessage(string message);
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(nint hwnd, int id, uint mods, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(nint hwnd, int id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern short VkKeyScan(char key);
    [DllImport("user32.dll")] private static extern nint CreatePopupMenu();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool AppendMenu(nint menu, uint flags, nuint id, string text);
    [DllImport("user32.dll")] private static extern bool DestroyMenu(nint menu);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point p);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint hwnd);
    [DllImport("user32.dll")] private static extern int TrackPopupMenu(nint menu, uint flags, int x, int y, int reserved, nint hwnd, nint rect);
    [DllImport("user32.dll")] private static extern bool PostMessage(nint hwnd, uint message, nint w, nint l);
}

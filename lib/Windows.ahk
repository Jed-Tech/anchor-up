; Native window operations. All rectangles here are physical screen pixels.
class Desktop {
    static EnterDpi() {
        old := DllCall("SetThreadDpiAwarenessContext", "ptr", -4, "ptr") ; PMv2
        if !old
            throw OSError(, , "Per-monitor DPI awareness requires Windows 10 1703 or later.")
        return old
    }

    static Monitors() {
        old := this.EnterDpi()
        try {
            items := []
            loop MonitorGetCount() {
                MonitorGet(A_Index, &l, &t, &r, &b)
                MonitorGetWorkArea(A_Index, &wl, &wt, &wr, &wb)
                items.Push({Name: MonitorGetName(A_Index), Left: l, Top: t,
                    Right: r, Bottom: b, Work: {Left: wl, Top: wt, Right: wr, Bottom: wb}})
            }
            return items
        } finally DllCall("SetThreadDpiAwarenessContext", "ptr", old, "ptr")
    }

    static Rect(buffer) {
        return {Left: NumGet(buffer, 0, "int"), Top: NumGet(buffer, 4, "int"),
            Right: NumGet(buffer, 8, "int"), Bottom: NumGet(buffer, 12, "int")}
    }

    static Bounds(hwnd) {
        old := this.EnterDpi()
        try {
            raw := Buffer(16), frame := Buffer(16)
            if !DllCall("GetWindowRect", "ptr", hwnd, "ptr", raw)
                throw OSError()
            outer := this.Rect(raw)
            if DllCall("dwmapi\DwmGetWindowAttribute", "ptr", hwnd, "uint", 9,
                "ptr", frame, "uint", 16, "int") != 0
                throw Error("Windows could not report the visible window frame.")
            visible := this.Rect(frame)
            return {Outer: outer, Visible: visible,
                Insets: {Left: visible.Left - outer.Left, Top: visible.Top - outer.Top,
                    Right: outer.Right - visible.Right, Bottom: outer.Bottom - visible.Bottom}}
        } finally DllCall("SetThreadDpiAwarenessContext", "ptr", old, "ptr")
    }

    static Target(work, slot, minimum) {
        half := Floor((work.Right - work.Left) / 2)
        rightSide := Mod(slot, 2) = 0
        width := Max(rightSide ? work.Right - work.Left - half : half, minimum.Width)
        height := work.Bottom - work.Top
        if width > work.Right - work.Left || minimum.Height > height
            throw Error("EVE's minimum size exceeds this monitor's available work area.")
        ; Windows Snap on the observed EVE client treats its minimum tracking
        ; width as the visible width (1040 px at 96 DPI), not just half the screen.
        return {Left: rightSide ? work.Right - width : work.Left, Top: work.Top,
            Right: rightSide ? work.Right : work.Left + width, Bottom: work.Bottom}
    }

    static Move(hwnd, target) {
        old := this.EnterDpi()
        try {
            bounds := this.Bounds(hwnd)
            inset := bounds.Insets
            ; Retain permission in the controller across this user-requested
            ; batch. Granting each target instead revokes our previous grant.
            permission := DllCall("AllowSetForegroundWindow", "uint", DllCall("GetCurrentProcessId"))
            permissionError := permission ? 0 : A_LastError
            anchor := this.StackAnchor(hwnd)
            if !DllCall("SetWindowPos", "ptr", hwnd, "ptr", anchor,
                "int", target.Left - inset.Left, "int", target.Top - inset.Top,
                "int", target.Right - target.Left + inset.Left + inset.Right,
                "int", target.Bottom - target.Top + inset.Top + inset.Bottom,
                "uint", 0x4210) ; ASYNCWINDOWPOS | NOOWNERZORDER | NOACTIVATE
                throw OSError()
            return {Permission: permission, PermissionError: permissionError,
                Before: bounds.Visible, Anchor: anchor}
        } finally DllCall("SetThreadDpiAwarenessContext", "ptr", old, "ptr")
    }

    static StackAnchor(hwnd) {
        ; Preserve an intentional always-on-top setting. For a normal window,
        ; explicitly insert behind the foreground window instead of relying on
        ; HWND_TOP, which did not reliably raise the observed EVE clients.
        if WinGetExStyle(hwnd) & 8
            return -1 ; HWND_TOPMOST, preserving existing state
        foreground := DllCall("GetForegroundWindow", "ptr")
        if foreground && foreground != hwnd && DllCall("IsWindow", "ptr", foreground)
            && !(WinGetExStyle(foreground) & 8)
            return foreground
        return 0 ; HWND_TOP fallback; never demote or activate a window
    }

    static Raise(hwnd) {
        ; Activate using native window management only. WinActivate may send Alt
        ; as a fallback, so deliberately do not use it for game windows.
        DllCall("SetForegroundWindow", "ptr", hwnd)
        anchor := WinGetExStyle(hwnd) & 8 ? -1 : 0
        if !DllCall("SetWindowPos", "ptr", hwnd, "ptr", anchor,
            "int", 0, "int", 0, "int", 0, "int", 0, "uint", 0x4213)
            throw OSError()
        return DllCall("GetForegroundWindow", "ptr") = hwnd
    }

    static Near(a, b, tolerance := 2) {
        return Abs(a.Left - b.Left) <= tolerance && Abs(a.Top - b.Top) <= tolerance
            && Abs(a.Right - b.Right) <= tolerance && Abs(a.Bottom - b.Bottom) <= tolerance
    }

    static ProcessIdentity(pid) {
        process := DllCall("OpenProcess", "uint", 0x1000, "int", false, "uint", pid, "ptr")
        if !process
            throw OSError(, , "Cannot inspect the EVE process. Run both applications at the same privilege level.")
        try {
            created := Buffer(8), exited := Buffer(8), kernel := Buffer(8), user := Buffer(8)
            if !DllCall("GetProcessTimes", "ptr", process, "ptr", created,
                "ptr", exited, "ptr", kernel, "ptr", user)
                throw OSError()
            return pid ":" NumGet(created, 0, "int64")
        } finally DllCall("CloseHandle", "ptr", process)
    }

    static IsGameWindow(hwnd, profile) {
        return DllCall("IsWindowVisible", "ptr", hwnd)
            && !DllCall("GetWindow", "ptr", hwnd, "uint", 4, "ptr") ; no owned dialogs
            && !(WinGetExStyle(hwnd) & 0x80) ; no tool windows
            && (WinGetStyle(hwnd) & 0x40000) ; ordinary resizable game window
            && StrLower(WinGetProcessName(hwnd)) = StrLower(profile.Executable)
            && WinGetClass(hwnd) = profile.Class
            && (profile.Path = "" || StrLower(WinGetProcessPath(hwnd)) = StrLower(profile.Path))
    }
}


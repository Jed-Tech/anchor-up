#Requires AutoHotkey v2.0
#SingleInstance Off
DetectHiddenWindows True
oldDpi := DllCall("SetThreadDpiAwarenessContext", "ptr", -4, "ptr")
try {
    FileAppend("OS=" A_OSVersion " AHK=" A_AhkVersion "`n", "*")
    loop MonitorGetCount() {
        MonitorGet(A_Index, &l, &t, &r, &b)
        MonitorGetWorkArea(A_Index, &wl, &wt, &wr, &wb)
        FileAppend(Format("Monitor {} {} bounds={},{},{},{} work={},{},{},{}`n",
            A_Index, MonitorGetName(A_Index), l,t,r,b,wl,wt,wr,wb), "*")
    }
    for hwnd in WinGetList() {
        try {
            exe := WinGetProcessName(hwnd)
            if !RegExMatch(exe, "i)^(exefile|eve-online|eve_crashmon)\.exe$")
                continue
            if A_Args.Length && A_Args[1] = "--game-only"
                && !(exe = "exefile.exe" && WinGetClass(hwnd) = "trinityWindow")
                continue
            rect := Buffer(16)
            DllCall("GetWindowRect", "ptr", hwnd, "ptr", rect)
            frame := Buffer(16)
            hr := DllCall("dwmapi\DwmGetWindowAttribute", "ptr", hwnd, "uint", 9,
                "ptr", frame, "uint", 16, "int")
            FileAppend(Format("hwnd={} pid={} visible={} state={} class={} title={} path={}`n  rect={},{},{},{} frame(hr={})={},{},{},{} dpi={} style=0x{:X} exstyle=0x{:X} above={}`n",
                hwnd, WinGetPID(hwnd), DllCall("IsWindowVisible", "ptr", hwnd),
                WinGetMinMax(hwnd), WinGetClass(hwnd), WinGetTitle(hwnd), WinGetProcessPath(hwnd),
                NumGet(rect,0,"int"), NumGet(rect,4,"int"), NumGet(rect,8,"int"), NumGet(rect,12,"int"),
                hr, NumGet(frame,0,"int"), NumGet(frame,4,"int"), NumGet(frame,8,"int"), NumGet(frame,12,"int"),
                DllCall("GetDpiForWindow", "ptr", hwnd, "uint"), WinGetStyle(hwnd),
                WinGetExStyle(hwnd), DllCall("GetWindow", "ptr", hwnd, "uint", 3, "ptr")), "*")
            if exe = "exefile.exe" && WinGetClass(hwnd) = "trinityWindow" {
                limits := Buffer(40, 0)
                ok := DllCall("SendMessageTimeoutW", "ptr", hwnd, "uint", 0x24,
                    "ptr", 0, "ptr", limits, "uint", 2, "uint", 150, "ptr*", &result := 0, "ptr")
                FileAppend(Format("  WM_GETMINMAXINFO ok={} minTrack={},{} maxTrack={},{} (window-manager sizing message)`n",
                    ok, NumGet(limits,24,"int"), NumGet(limits,28,"int"),
                    NumGet(limits,32,"int"), NumGet(limits,36,"int")), "*")
            }
        }
    }
} finally DllCall("SetThreadDpiAwarenessContext", "ptr", oldDpi, "ptr")
ExitApp

#Requires AutoHotkey v2.0
#SingleInstance Off
#Include ..\lib\Windows.ahk

; Runs only against a copied EXE, temporary per-user settings, and six synthetic
; clients. Never points the app at EVE or changes the user's real Local AppData.
children := [], appPid := 0, appIdentity := "", passed := 0, failure := ""
previousData := EnvGet("LOCALAPPDATA")
DetectHiddenWindows True
try {
    sourceExe := A_Args.Length ? A_Args[1] : A_ScriptDir "\..\dist\EveWindowArranger.exe"
    root := A_ScriptDir "\..\.tools\compiled-test-" DllCall("GetCurrentProcessId")
    DirCreate root "\standalone"
    testExe := root "\standalone\EveWindowArranger.exe"
    FileCopy sourceExe, testExe
    EnvSet "LOCALAPPDATA", root "\user-data"
    settingsFolder := EnvGet("LOCALAPPDATA") "\Eve Window Arranger"
    DirCreate settingsFolder
    settings := settingsFolder "\settings.ini"
    monitors := Desktop.Monitors()
    Assert(monitors.Length >= 2, "Two active displays are available")
    IniWrite monitors[1].Name, settings, "Monitors", "First"
    IniWrite monitors[2].Name, settings, "Monitors", "Second"
    SplitPath A_AhkPath, &runtimeName
    IniWrite runtimeName, settings, "Game", "Executable"
    IniWrite "AutoHotkeyGUI", settings, "Game", "Class"
    IniWrite A_AhkPath, settings, "Game", "Path"
    IniWrite "", settings, "Hotkeys", "ArrangeNew"
    IniWrite "", settings, "Hotkeys", "ArrangeAll"
    IniWrite "new", settings, "Preferences", "DefaultAction"
    loop 6 {
        ready := root "\fixture-" A_Index ".txt"
        Run '"' A_AhkPath '" /ErrorStdOut "' A_ScriptDir '\Fixture.ahk" "' ready '" ' A_Index,,, &pid
        child := {Pid: pid, Identity: Desktop.ProcessIdentity(pid), Hwnd: 0}
        children.Push(child)
        WaitFor(() => FileExist(ready), "Fixture startup")
        child.Hwnd := Integer(FileRead(ready))
        child.Before := Desktop.Bounds(child.Hwnd).Visible
    }
    StartApp()
    panel := GetPanel()
    Assert(ControlGetText("Static1", panel) = "6 EVE clients open.", "Standalone EXE discovers six fixture clients")
    Assert(ControlGetIndex("ComboBox1", panel) = 1, "Initial default is Arrange new")
    for child in children
        Assert(Desktop.Near(Desktop.Bounds(child.Hwnd).Visible, child.Before), "EXE startup does not arrange existing clients")
    for kind in [0, 1]
        Assert(SendMessage(0x7F, kind, 0, panel) != 0, "Compiled GUI inherits embedded icon " kind)
    Assert(!FileExist(root "\standalone\assets"), "No external assets are beside the EXE")

    ControlClick "Settings", panel
    WaitFor(() => DllCall("IsWindowVisible", "ptr", ControlGetHwnd("ComboBox1", panel)), "Settings tab")
    ChooseAction(2, panel)
    Assert(IniRead(settings, "Preferences", "DefaultAction") = "all", "Compiled dropdown persists Arrange all")
    ControlClick "Clients", panel
    WaitFor(() => DllCall("IsWindowVisible", "ptr", ControlGetHwnd("Static1", panel)), "Clients tab")
    Assert(DllCall("GetForegroundWindow", "ptr") = panel, "Compiled controller has actual foreground focus")
    ; Pinned AHK v2.0.30 reserves 11,000 GUI IDs; custom tray IDs start at 11003.
    ; Exercise its real menu callback; no mouse/gameplay input is synthesized.
    TrayCommand(1)
    logPath := settingsFolder "\arranger.log"
    WaitFor(() => FileExist(logPath) && InStr(FileRead(logPath), "Batch completed in"), "Compiled six-client arrangement", 12000)
    output := FileRead(logPath)
    Assert(InStr(output, "6 arranged, 0 released to you, 0 unsuccessful."), "Compiled batch completes without failures")
    for index, child in children {
        slot := Mod(index - 1, 4) + 1
        target := Desktop.Target(monitors[slot <= 2 ? 1 : 2].Work, slot, {Width: 1040, Height: 739})
        Assert(Desktop.Near(Desktop.Bounds(child.Hwnd).Visible, target), "Compiled placement matches slot " slot)
    }
    Assert(DllCall("GetForegroundWindow", "ptr") = children[6].Hwnd, "Final fixture remains active")
    ranks := Map()
    for index, hwnd in WinGetList("ahk_exe " runtimeName)
        ranks[hwnd] := index
    Assert(ranks[children[5].Hwnd] < ranks[children[1].Hwnd]
        && ranks[children[6].Hwnd] < ranks[children[2].Hwnd], "Compiled later clients stack above earlier occupants")
    if RegExMatch(output, "Batch completed in (\d+) ms", &timing)
        FileAppend "TIMING: compiled six-fixture batch " timing[1] " ms.`n", "*"

    StopApp()
    IniWrite 1, settings, "Diagnostics", "Enabled"
    StartApp("--tray")
    Assert(!VisiblePanel(), "Compiled --tray startup keeps controls hidden")
    TrayCommand(2)
    panel := GetPanel()
    Assert(ControlGetIndex("ComboBox1", panel) = 2, "Saved default survives compiled restart")
    Assert(ControlGetText("Static1", panel) = "6 EVE clients open.", "Diagnostics never adds Clients page statistics")
    oldPid := appPid
    StartApp("--tray")
    WaitFor(() => !ProcessExist(oldPid), "Single-instance replacement")
    Assert(ProcessExist(appPid) && !ProcessExist(oldPid), "A second EXE launch replaces the first instance")
    Assert(!VisiblePanel(), "Replacement respects --tray")
    StopApp()
    Assert(!appPid, "Tray Exit shuts down the compiled app")
    FileAppend "PASS: " passed " compiled EXE assertions (standalone assets, settings, tray callbacks, six placements, restart, single instance, exit).`n", "*"
} catch as err {
    failure := err.Message "`n" err.Stack
} finally {
    try StopApp()
    if appPid && ProcessExist(appPid) {
        try {
            if Desktop.ProcessIdentity(appPid) = appIdentity
                ProcessClose appPid
        }
    }
    for child in children {
        try {
            if Desktop.ProcessIdentity(child.Pid) = child.Identity
                ProcessClose child.Pid
        }
    }
    EnvSet "LOCALAPPDATA", previousData
}
if failure != "" {
    FileAppend "FAIL: " failure "`n", "**"
    ExitApp 1
}
ExitApp 0

Assert(condition, message) {
    global passed
    if !condition
        throw Error(message)
    passed += 1
}

WaitFor(predicate, label, timeout := 6000) {
    deadline := A_TickCount + timeout
    while A_TickCount < deadline {
        try {
            if predicate.Call()
                return
        } catch OSError as err {
            ; The app briefly holds its log while appending a startup/progress line.
            if err.Number != 32
                throw err
        }
        Sleep 40
    }
    throw Error(label " timed out.")
}

StartApp(argument := "") {
    global testExe, root, appPid, appIdentity, settingsFolder
    startupLog := settingsFolder "\arranger.log"
    previousStarts := FileExist(startupLog) ? RegExMatchCount(FileRead(startupLog), "Started;") : 0
    Run '"' testExe '" ' argument, root "\standalone",, &appPid
    appIdentity := Desktop.ProcessIdentity(appPid)
    WaitFor(() => WinExist("ahk_class AutoHotkey ahk_pid " appPid), "Compiled process startup")
    WaitFor(() => FileExist(startupLog) && RegExMatchCount(FileRead(startupLog), "Started;") > previousStarts,
        "Compiled app initialization")
}

RegExMatchCount(text, needle) {
    StrReplace(text, needle, "", true, &count)
    return count
}

GetPanel() {
    global appPid
    hwnd := WinWait("Eve Window Arranger ahk_class AutoHotkeyGUI ahk_pid " appPid,, 6)
    if !hwnd
        throw Error("Compiled control panel did not appear.")
    return hwnd
}

VisiblePanel() {
    global appPid
    for hwnd in WinGetList("ahk_class AutoHotkeyGUI ahk_pid " appPid) {
        if DllCall("IsWindowVisible", "ptr", hwnd)
            return hwnd
    }
    return 0
}

ChooseAction(index, panel) {
    combo := ControlGetHwnd("ComboBox1", panel)
    SendMessage 0x14E, index - 1, 0, combo ; CB_SETCURSEL
    id := DllCall("GetDlgCtrlID", "ptr", combo)
    PostMessage 0x111, (1 << 16) | id, combo,, panel ; CBN_SELCHANGE
    WaitFor(() => ControlGetIndex("ComboBox1", panel) = index, "Default action selection")
    Sleep 120
}

TrayCommand(position) {
    global appPid
    main := WinExist("ahk_class AutoHotkey ahk_pid " appPid)
    if !main
        throw Error("Compiled script window was not found.")
    PostMessage 0x111, 11002 + position, 0,, main
}

StopApp() {
    global appPid, appIdentity
    if !appPid || !ProcessExist(appPid) {
        appPid := 0
        return
    }
    if Desktop.ProcessIdentity(appPid) != appIdentity
        throw Error("Compiled process identity changed; refusing to close it.")
    TrayCommand(3)
    WaitFor(() => !ProcessExist(appPid), "Compiled tray Exit", 3000)
    appPid := 0
}

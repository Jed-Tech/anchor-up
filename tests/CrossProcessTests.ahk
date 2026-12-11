#Requires AutoHotkey v2.0
#SingleInstance Off
#Include ..\lib\Windows.ahk
#Include ..\lib\Distributor.ahk
#Include TestDistributor.ahk

children := [], engine := 0, failure := "", panel := 0
observed := [], watched := Map(), locationHook := 0, locationCallback := 0
trace := [], started := false, foregroundReady := false
activations := [], foregroundHook := 0, foregroundCallback := 0
interactive := A_Args.Length && A_Args[1] = "--interactive"
try {
    monitors := Desktop.Monitors()
    if monitors.Length < 2
        throw Error("Two monitors are required for this test.")
    SplitPath A_AhkPath, &exe
    engine := TestDistributor({Executable: exe, Class: "AutoHotkeyGUI", Path: A_AhkPath},
        [monitors[1].Name, monitors[2].Name], (message) => trace.Push(message))
    folder := A_ScriptDir "\..\.tools\cross-process-" DllCall("GetCurrentProcessId")
    DirCreate folder
    loop 6 {
        readyFile := folder "\" A_Index ".txt"
        Run '"' A_AhkPath '" /ErrorStdOut "' A_ScriptDir '\Fixture.ahk" "' readyFile '" ' A_Index, , , &pid
        child := {Pid: pid, Hwnd: 0, Identity: Desktop.ProcessIdentity(pid)}
        children.Push(child)
        deadline := A_TickCount + 7000
        while !FileExist(readyFile) && A_TickCount < deadline
            Sleep 40
        if !FileExist(readyFile)
            throw Error("Fixture did not become ready: " pid)
        child.Hwnd := Integer(FileRead(readyFile))
        if WinGetPID(child.Hwnd) != pid
            throw Error("Unexpected fixture identity.")
    }
    ; Discover existing clients as a batch. Enumeration/Z-order must not decide
    ; which process gets M1L: launch time must, even when discovery is reversed.
    engine.Scan()
    ; Match an explicit user action from the utility's foreground control panel.
    panel := Gui(, "EWD cross-process test controller")
    if interactive {
        panel.AddText("w400", "Click Run test, then avoid interacting until it finishes.`nSix synthetic windows will be arranged, activated in order, and closed automatically.")
        panel.AddButton("w120 Default", "Run test").OnEvent("Click", StartTest)
    }
    panel.Show("w420 h150")
    if interactive {
        FileAppend "READY: Click Run test in the EWD cross-process test controller.`n", "*"
        deadline := A_TickCount + 120000
        while !started && A_TickCount < deadline
            Sleep 40
        if !started
            throw Error("Interactive test was not started within two minutes.")
    }
    Sleep 150
    for index, child in children {
        slot := Mod(index - 1, 4) + 1
        watched[child.Hwnd] := {Seen: false,
            Target: Desktop.Target(monitors[slot <= 2 ? 1 : 2].Work, slot, {Width: 1040, Height: 739})}
    }
    locationCallback := CallbackCreate(ObservePlacement, "", 7)
    locationHook := DllCall("SetWinEventHook", "uint", 0x800B, "uint", 0x800B,
        "ptr", 0, "ptr", locationCallback, "uint", 0, "uint", 0, "uint", 0, "ptr")
    if !locationHook
        throw OSError()
    focusBefore := DllCall("GetForegroundWindow", "ptr")
    foregroundReady := focusBefore = panel.Hwnd
        && DllCall("AllowSetForegroundWindow", "uint", DllCall("GetCurrentProcessId"))
    trace.Push("Controller=" panel.Hwnd "; foreground=" focusBefore "; permission-ready=" foregroundReady)
    if interactive && !foregroundReady
        throw Error("The controller does not have foreground permission. Run on the interactive desktop and click its Run test button.")
    engine.VerifyForeground := foregroundReady
    foregroundCallback := CallbackCreate(ObserveForeground, "", 7)
    foregroundHook := DllCall("SetWinEventHook", "uint", 3, "uint", 3,
        "ptr", 0, "ptr", foregroundCallback, "uint", 0, "uint", 0, "uint", 0, "ptr")
    if !foregroundHook
        throw OSError()
    arrangementStarted := A_TickCount
    if engine.Arrange() != 6
        throw Error("Expected exactly six independent fixture windows.")
    deadline := A_TickCount + 15000
    while engine.Jobs.Count && A_TickCount < deadline {
        engine.Tick()
        Sleep 40
    }
    if engine.Jobs.Count
        throw Error("Arrangement did not complete.")
    arrangementElapsed := A_TickCount - arrangementStarted
    Sleep 80
    if foregroundReady {
        if DllCall("GetForegroundWindow", "ptr") != children[6].Hwnd
            throw Error("The last arranged client did not remain foreground.")
        if activations.Length != 6
            throw Error("Expected six native foreground events; got " activations.Length)
        for index, child in children {
            if activations[index] != child.Hwnd
                throw Error("Foreground order did not follow launch order at " index)
        }
    }
    if observed.Length != 6
        throw Error("Expected six observed native placements; got " observed.Length)
    for index, child in children {
        if observed[index] != child.Hwnd
            throw Error("Native placement order did not follow the left-first cycle at position " index)
        record := engine.Records[child.Hwnd]
        if record.Status != "arranged" || record.Slot != Mod(index - 1, 4) + 1
            throw Error("Incorrect placement for fixture " index)
    }
    ranks := Map()
    for index, hwnd in WinGetList("ahk_exe " exe)
        ranks[hwnd] := index
    nativeOrder := "", nativeWindow := DllCall("GetTopWindow", "ptr", 0, "ptr"), seen := Map()
    while nativeWindow && !seen.Has(nativeWindow) {
        seen[nativeWindow] := true
        if watched.Has(nativeWindow)
            nativeOrder .= nativeWindow ","
        nativeWindow := DllCall("GetWindow", "ptr", nativeWindow, "uint", 2, "ptr")
    }
    trace.Push("Native GetWindow chain=" nativeOrder)
    if foregroundReady && (ranks[children[5].Hwnd] >= ranks[children[1].Hwnd]
        || ranks[children[6].Hwnd] >= ranks[children[2].Hwnd])
        throw Error(Format("Later clients did not stack above earlier clients: ranks 5/1={}/{}, 6/2={}/{}.",
            ranks[children[5].Hwnd], ranks[children[1].Hwnd], ranks[children[6].Hwnd], ranks[children[2].Hwnd]))
} catch as err {
    failure := err.Message "`n" err.Stack
} finally {
    if foregroundHook
        DllCall("UnhookWinEvent", "ptr", foregroundHook)
    if foregroundCallback
        CallbackFree(foregroundCallback)
    if locationHook
        DllCall("UnhookWinEvent", "ptr", locationHook)
    if locationCallback
        CallbackFree(locationCallback)
    if IsObject(engine)
        engine.Close()
    if IsObject(panel)
        panel.Destroy()
    for child in children {
        try {
            if Desktop.ProcessIdentity(child.Pid) != child.Identity
                continue
            if child.Hwnd
                WinClose child.Hwnd
            else
                ProcessClose child.Pid
        }
    }
}
if failure != "" {
    for entry in trace
        FileAppend entry "`n", "**"
    FileAppend "FAIL: " failure "`n", "**"
    ExitApp 1
}
FileAppend "PASS: six independent processes, consecutive slots, delayed asynchronous moves, and left-first native placement.`n", "*"
FileAppend "TIMING: six-process arrangement completed in " arrangementElapsed " ms.`n", "*"
if foregroundReady
    FileAppend "PASS: controlled native stack order and six foreground activations in launch order.`n", "*"
else
    FileAppend "SKIP: foreground-dependent stack/focus assertions; no focused controller with foreground permission. Use --interactive on the real desktop.`n", "*"
ExitApp 0

StartTest(*) {
    global started
    started := true
}

ObserveForeground(hook, event, hwnd, objectId, childId, threadId, eventTime) {
    global watched, activations
    if watched.Has(hwnd)
        activations.Push(hwnd)
}

ObservePlacement(hook, event, hwnd, objectId, childId, threadId, eventTime) {
    global watched, observed
    if objectId != 0 || childId != 0 || !watched.Has(hwnd) || watched[hwnd].Seen
        return
    try {
        if Desktop.Near(Desktop.Bounds(hwnd).Visible, watched[hwnd].Target) {
            watched[hwnd].Seen := true
            observed.Push(hwnd)
        }
    }
}

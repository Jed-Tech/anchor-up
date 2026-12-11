#Requires AutoHotkey v2.0
#SingleInstance Off
#Include ..\lib\Windows.ahk
#Include ..\lib\Distributor.ahk
#Include TestDistributor.ahk

; Integration fixtures are our own windows, never EVE windows.
global fixtures := [], fixtureHwnds := Map(), engine := 0, passed := 0
OnMessage(0x24, FixtureMinimum)
try {
    RunTests()
    FileAppend "PASS: " passed " assertions (synthetic native windows, not live EVE).`n", "*"
    ExitApp 0
} catch as err {
    FileAppend "FAIL: " err.Message "`n" err.Stack "`n", "**"
    ExitApp 1
} finally {
    if IsObject(engine)
        engine.Close()
    for fixture in fixtures {
        try fixture.Destroy()
    }
}

Assert(condition, message) {
    global passed
    if !condition
        throw Error(message)
    passed += 1
}

FixtureMinimum(wParam, lParam, message, hwnd) {
    if fixtureHwnds.Has(hwnd) {
        NumPut("int", 1040, "int", 739, lParam, 24)
        return 0
    }
}

NewFixture(number, visible := true, options := "+Resize -DPIScale") {
    fixture := Gui(options, "EWD test fixture " number)
    fixtures.Push(fixture)
    fixtureHwnds[fixture.Hwnd] := true
    fixture.AddText(, "Synthetic window " number)
    if visible
        fixture.Show("NoActivate x120 y140 w1100 h800")
    return fixture
}

Pump(milliseconds) {
    deadline := A_TickCount + milliseconds
    while A_TickCount < deadline {
        engine.Tick()
        Sleep 40
    }
}

Complete() {
    deadline := A_TickCount + Max(7200, engine.Jobs.Count * 6500)
    while engine.Jobs.Count && A_TickCount < deadline {
        engine.Tick()
        Sleep 40
    }
    Assert(engine.Jobs.Count = 0, "Arrangement exceeded its bounded deadline")
}

OrderedRecords() {
    records := []
    for hwnd, record in engine.Records {
        i := 1
        while i <= records.Length && records[i].Serial < record.Serial
            i += 1
        records.InsertAt(i, record)
    }
    return records
}

RunTests() {
    global engine
    work := {Left: -1921, Top: -180, Right: 0, Bottom: 860}
    minimum := {Width: 100, Height: 100}
    left := Desktop.Target(work, 1, minimum), right := Desktop.Target(work, 2, minimum)
    Assert(left.Left = -1921 && left.Right = -961, "Negative monitor coordinates and odd left width")
    Assert(right.Left = -961 && right.Right = 0, "Odd extra pixel belongs to right half")
    Assert(left.Top = -180 && left.Bottom = 860, "Uses supplied taskbar-adjusted work area")
    overlap := Desktop.Target(work, 2, {Width: 1040, Height: 739})
    Assert(overlap.Left = -1040 && overlap.Right = 0, "Minimum width remains anchored to the right edge")
    rejected := false
    try Desktop.Target(work, 1, {Width: 2000, Height: 739})
    catch
        rejected := true
    Assert(rejected, "Rejects a monitor smaller than the game minimum")

    monitors := Desktop.Monitors()
    Assert(monitors.Length >= 2, "Integration test requires two active monitors")
    before := Map()
    loop 6 {
        fixture := NewFixture(A_Index)
        before[fixture.Hwnd] := Desktop.Bounds(fixture.Hwnd).Visible
    }
    Sleep 150
    hidden := NewFixture("hidden", false)
    tool := NewFixture("tool", true, "+Resize +ToolWindow -DPIScale")
    fixed := NewFixture("fixed", true, "-Resize -DPIScale")
    SplitPath A_AhkPath, &exe
    profile := {Executable: exe, Class: "AutoHotkeyGUI", Path: A_AhkPath}
    engine := TestDistributor(profile, [monitors[1].Name, monitors[2].Name])
    if !engine.VerifyForeground
        FileAppend "SKIP: foreground activation unavailable on this desktop; geometry tests use the test-only adapter.`n", "*"
    engine.Scan()
    Assert(engine.Records.Count = 6, "Only visible main resizable windows match")
    for hwnd, original in before
        Assert(Desktop.Near(Desktop.Bounds(hwnd).Visible, original), "Startup leaves existing windows untouched")

    initial := OrderedRecords()
    WinMinimize initial[1].Hwnd
    WinMaximize initial[2].Hwnd
    Sleep 120
    Assert(engine.Arrange() = 6, "Six simultaneous clients receive reservations")
    records := OrderedRecords()
    for index, record in records
        Assert(record.Slot = Mod(index - 1, 4) + 1, "Distinct successive slot reservation " index)
    engine.Tick()
    loop records.Length - 1
        Assert(!engine.Jobs[records[A_Index + 1].Hwnd].Restored,
            "Later slots wait for the first slot instead of moving concurrently")
    Complete()
    for record in records {
        Assert(record.Status = "arranged", "Placement confirmed " record.Hwnd)
        Assert(!(WinGetExStyle(record.Hwnd) & 8), "Placement preserves normal non-topmost state")
        Assert(WinGetMinMax(record.Hwnd) = 0, "Explicit arrangement restores minimized and maximized candidates")
        monitor := monitors[record.Slot <= 2 ? 1 : 2]
        target := Desktop.Target(monitor.Work, record.Slot, {Width: 1040, Height: 739})
        Assert(Desktop.Near(Desktop.Bounds(record.Hwnd).Visible, target), "Native visible bounds match snap-like target")
    }
    Assert(engine.NextSlot = 3, "Six clients leave next slot at Monitor 2 left")
    ; The last client assigned a position must be above the earlier occupant.
    zorder := WinGetList("ahk_exe " exe), ranks := Map()
    for index, hwnd in zorder
        ranks[hwnd] := index
    Assert(ranks[records[5].Hwnd] < ranks[records[1].Hwnd], "Client five stacks above client one")
    Assert(ranks[records[6].Hwnd] < ranks[records[2].Hwnd], "Client six stacks above client two")

    manual := {Left: 220, Top: 170, Right: 1320, Bottom: 970}
    Desktop.Move(records[1].Hwnd, manual)
    Sleep 120
    Pump(700)
    Assert(Desktop.Near(Desktop.Bounds(records[1].Hwnd).Visible, manual), "Idle utility leaves manual move and resize alone")
    Assert(engine.Arrange() = 0, "Arrange new skips all arranged windows")
    Assert(Desktop.Near(Desktop.Bounds(records[1].Hwnd).Visible, manual), "Arrange new preserves manual arrangement")
    WinMinimize records[2].Hwnd
    Pump(200)
    Assert(engine.Arrange() = 0 && WinGetMinMax(records[2].Hwnd) = -1, "Minimized arranged window stays minimized")
    WinRestore records[2].Hwnd
    Sleep 150

    closedHwnd := records[2].Hwnd
    for fixture in fixtures {
        try {
            if fixture.Hwnd = closedHwnd {
                fixture.Destroy()
                break
            }
        }
    }
    Pump(650)
    Assert(!engine.Records.Has(closedHwnd), "Closed window record is removed")
    Assert(engine.NextSlot = 3, "Closing does not advance or rewind rotation")
    seventh := NewFixture(7)
    engine.Scan()
    Assert(engine.Arrange() = 1 && engine.Records[seventh.Hwnd].Slot = 3, "Next client takes slot three, without filling the closed slot")
    Complete()
    Assert(Desktop.Near(Desktop.Bounds(records[1].Hwnd).Visible, manual), "Adding a client does not disturb manually moved clients")

    topmostHwnd := records[3].Hwnd
    WinSetAlwaysOnTop 1, topmostHwnd
    Assert(engine.Arrange(true) = 6, "Arrange all includes previously arranged and manually moved clients")
    Complete()
    records := OrderedRecords()
    for index, record in records
        Assert(record.Slot = Mod(index - 1, 4) + 1 && record.Status = "arranged", "Arrange all restarts the complete layout from slot one")
    Assert(WinGetExStyle(topmostHwnd) & 8, "Explicit arrangement preserves an intentional always-on-top setting")
    WinSetAlwaysOnTop 0, topmostHwnd

    ; Override one startup placement once and verify a bounded retry corrects it.
    eighth := NewFixture(8)
    engine.Scan(), engine.Arrange(), engine.Tick()
    Sleep 150
    Desktop.Move(eighth.Hwnd, manual)
    Complete()
    Assert(engine.Records[eighth.Hwnd].Status = "arranged", "Retries a startup position override")

    ninth := NewFixture(9)
    engine.Scan(), engine.Arrange()
    ; Notify the same native event Windows emits when a user starts dragging.
    DllCall("NotifyWinEvent", "uint", 0xA, "ptr", ninth.Hwnd, "int", 0, "int", 0)
    Pump(180)
    Assert(engine.Records[ninth.Hwnd].Status = "released", "Manual drag event releases a pending window")
    Assert(engine.Arrange() = 0, "Arrange new respects manually released windows")

    tenth := NewFixture(10)
    engine.Scan(), engine.Arrange(), engine.Tick()
    Sleep 120
    WinMinimize tenth.Hwnd
    Pump(200)
    Assert(engine.Records[tenth.Hwnd].Status = "released", "Minimizing during placement prevents retries")

    eleventh := NewFixture(11)
    engine.Scan(), engine.Arrange()
    engine.Cancel()
    Assert(engine.Jobs.Count = 0 && engine.Records[eleventh.Hwnd].Status = "released", "Cancel relinquishes queued windows")

    twelfth := NewFixture(12)
    engine.Scan(), engine.Arrange()
    reserved := engine.Records[twelfth.Hwnd].Slot, next := engine.NextSlot
    ; Keep moving this fixture away, simulating a client that rejects placement.
    deadline := A_TickCount + 6500
    while engine.Jobs.Count && A_TickCount < deadline {
        engine.Tick()
        Desktop.Move(twelfth.Hwnd, manual)
        Sleep 50
    }
    Assert(engine.Jobs.Count = 0 && engine.Records[twelfth.Hwnd].Status = "failed", "Non-settling client exhausts its bounded placement deadline")
    Assert(engine.Arrange() = 1 && engine.Records[twelfth.Hwnd].Slot = reserved && engine.NextSlot = next,
        "Explicit retry retains its reserved slot and does not consume another")
    Complete()

    originalNames := engine.MonitorNames
    engine.MonitorNames := ["missing-display", monitors[2].Name]
    rejected := false
    try engine.Arrange(true)
    catch
        rejected := true
    Assert(rejected && engine.Jobs.Count = 0, "Missing configured display prevents all movement")
    engine.MonitorNames := originalNames

    denied := NewFixture("foreground-denied")
    engine.DenyForeground := true
    engine.Scan(), engine.Arrange()
    Complete()
    Assert(engine.Records[denied.Hwnd].Status = "failed", "Denied activation cannot report successful arrangement")
    engine.DenyForeground := false
    Assert(engine.Arrange() = 1, "Denied activation can be explicitly retried")
    Complete()
    Assert(engine.Records[denied.Hwnd].Status = "arranged", "Explicit retry completes after foreground permission is available")
}

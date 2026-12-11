#Requires AutoHotkey v2.0
#SingleInstance Off
#Include ..\lib\Windows.ahk
#Include ..\lib\Distributor.ahk
#Include ..\lib\Settings.ahk
#Include ..\lib\App.ahk
#Include TestDistributor.ahk

fixtures := [], controller := 0, passed := 0
try {
    monitors := Desktop.Monitors()
    if monitors.Length < 2
        throw Error("Two monitors are required for this test.")
    SplitPath A_AhkPath, &exe
    controller := TimerTestApp({Executable: exe, Class: "AutoHotkeyGUI", Path: A_AhkPath},
        [monitors[1].Name, monitors[2].Name])
    if !controller.Engine.VerifyForeground
        FileAppend "SKIP: foreground activation unavailable; app timer tests use the test-only adapter.`n", "*"
    controller.ShowPanel()
    Assert(!controller.CancelButton.Visible, "Cancel is hidden while idle")
    Assert(controller.Feedback.Text = "Ready.", "Initial concise feedback is Ready")
    Assert(controller.ActivePage = "Clients" && controller.Navigation["Clients"].Value,
        "Clients is initially selected as a native checked navigation control")
    Assert((SendMessage(0x87, 13, 0, controller.Navigation["Clients"].Hwnd) & 4) != 0,
        "Navigation claims Enter instead of invoking the page's arrangement default")
    Assert(!controller.MonitorsButton.Visible && !controller.DefaultActionControl.Visible,
        "Clients hides both configuration controls")
    controller.SelectPage("Windows")
    Assert(controller.MonitorsButton.Visible && !controller.ArrangeAllButton.Visible
        && !controller.DefaultActionControl.Visible, "Windows contains the existing Monitors control")
    Assert((SendMessage(0x400, 0, 0, controller.Panel.Hwnd) & 0xFFFF) = 0,
        "Windows has no hidden Clients default action")
    controller.SelectPage("Settings")
    Assert(controller.DefaultActionControl.Visible && !controller.MonitorsButton.Visible
        && !controller.ArrangeAllButton.Visible, "Settings contains only the existing default-action preference")
    controller.SelectPage("Clients")
    Assert(!controller.Engine.Jobs.Count && !controller.TimerRunning, "Navigating pages never arranges clients")
    controller.HidePanel()
    Assert(!controller.TimerRunning, "Opening controls does not start polling")
    baseline := controller.Engine.ScanCalls
    first := NewTimerFixture()
    Sleep 700
    Assert(controller.Engine.ScanCalls = baseline && controller.Engine.TickCalls = 0,
        "No scans or processing ticks run while idle")
    Assert(!controller.Engine.Records.Has(first.Hwnd), "New idle window waits for on-demand discovery")
    controller.ShowPanel()
    Assert(controller.Engine.Records.Has(first.Hwnd), "Reopening controls discovers the new window")
    Assert(controller.Status.Text = "1 EVE client open.", "Count has correct singular, EVE casing, and punctuation")
    Assert(!InStr(A_IconTip, "pending"), "Normal tray tooltip hides pending count")
    controller.DiagnosticsEnabled := true
    controller.RefreshStatus()
    Assert(controller.Status.Text = "1 EVE client open.", "Diagnostics never adds Clients page statistics")
    Assert(InStr(A_IconTip, "pending"), "Diagnostics enables detailed tray tooltip")
    controller.DiagnosticsEnabled := false
    controller.RefreshStatus()
    Assert(controller.Status.Text = "1 EVE client open.", "Disabling diagnostics preserves the concise count")
    controller.SaveDefaultAction("all")
    Assert(controller.DefaultAction = "all" && controller.DefaultActionControl.Value = 2,
        "Control panel saves and displays Arrange all as the default")
    Assert((SendMessage(0x400, 0, 0, controller.Panel.Hwnd) & 0xFFFF)
        = DllCall("GetDlgCtrlID", "ptr", controller.ArrangeAllButton.Hwnd),
        "Arrange all remains the dialog default action")
    Assert(AppSettings(controller.Settings.Directory, controller.Settings.Directory).DefaultAction = "all",
        "Control panel preference survives reload")
    controller.SaveDefaultAction("new")
    Assert(controller.DefaultAction = "new" && controller.DefaultActionControl.Value = 1,
        "Control panel can restore Arrange new as the default")
    Assert((SendMessage(0x400, 0, 0, controller.Panel.Hwnd) & 0xFFFF)
        = DllCall("GetDlgCtrlID", "ptr", controller.ArrangeAllButton.Hwnd),
        "Saved tray preference never changes the Clients default button")
    controller.HidePanel()

    controller.Arrange(false)
    Assert(controller.TimerRunning, "Arrange starts the processing timer")
    Assert(controller.CancelButton.Visible, "Cancel appears during an active batch")
    Assert(controller.Feedback.Text = "Arranging clients…" && !controller.ArrangeAllButton.Enabled
        && !controller.ArrangeNewButton.Enabled, "Busy state disables both arrangement actions")
    controller.HideButton.GetPos(&hideX, &hideY)
    controller.HidePanel()
    Assert(controller.TimerRunning, "Hide to tray keeps the current batch running")
    WaitForIdle()
    Assert(!controller.CancelButton.Visible, "Cancel disappears on completion")
    Assert(controller.Engine.Records[first.Hwnd].Status = "arranged", "Timer-driven arrangement completes")
    Assert(controller.Feedback.Text = "Arrangement complete." && controller.ArrangeAllButton.Enabled,
        "Confirmed engine completion restores actions and success feedback")
    controller.HideButton.GetPos(&afterX, &afterY)
    Assert(hideX = afterX && hideY = afterY, "Cancel never moves Hide to tray")
    controller.Engine.Scan()
    controller.RefreshStatus()
    Assert(controller.Feedback.Text = "Arrangement complete.", "Count refresh preserves final feedback")
    baseline := controller.Engine.ScanCalls, ticks := controller.Engine.TickCalls
    Sleep 700
    Assert(controller.Engine.ScanCalls = baseline && controller.Engine.TickCalls = ticks,
        "Completion disables the actual timer and idle scans")

    manual := {Left: 200, Top: 170, Right: 1300, Bottom: 970}
    Desktop.Move(first.Hwnd, manual)
    Sleep 100
    controller.Arrange(false)
    Assert(!controller.TimerRunning && controller.Engine.Jobs.Count = 0,
        "Arrange with no eligible clients leaves the timer stopped")
    Assert(Desktop.Near(Desktop.Bounds(first.Hwnd).Visible, manual), "No-op arrange preserves manual changes")
    Assert(controller.Feedback.Text = "No clients to arrange.", "Empty arrangement gives concise feedback")

    second := NewTimerFixture()
    controller.Arrange(false)
    Assert(controller.TimerRunning && controller.Engine.Records.Has(second.Hwnd),
        "Arrange itself discovers clients without reopening controls")
    controller.Cancel()
    Assert(!controller.TimerRunning && controller.Engine.Records[second.Hwnd].Status = "released",
        "Cancel immediately stops the timer")
    Assert(!controller.CancelButton.Visible, "Cancelling hides the Cancel button")
    Assert(controller.Feedback.Text = "Arrangement cancelled.", "Explicit cancellation is not reported as success")

    third := NewTimerFixture()
    controller.Engine.DenyForeground := true
    controller.Arrange(false)
    WaitForIdle()
    Assert(controller.Engine.Records[third.Hwnd].Status = "failed", "Bounded activation failure stops processing")
    Assert(!controller.CancelButton.Visible, "Cancel disappears after a failed batch")
    Assert(controller.Feedback.Text = "Could not arrange clients." && controller.FeedbackError,
        "Engine failure produces error feedback")
    controller.Engine.DenyForeground := false

    controller.Engine.ThrowOnTick := true
    controller.Arrange(false)
    WaitForIdle()
    Assert(controller.Engine.Records[third.Hwnd].Status = "released", "Unexpected processing error cancels the batch")
    Assert(controller.Feedback.Text = "Could not arrange clients.", "Unexpected errors retain failure rather than cancellation feedback")
    baseline := controller.Engine.TickCalls
    Sleep 700
    Assert(controller.Engine.TickCalls = baseline, "Error path leaves the actual timer disabled")

    ; Exercise real one-second timers with deterministic focus on headless desktops.
    controller.FocusOverride := 1
    controller.ShowPanel()
    controller.WindowActivation(1, 0, 0x6, controller.Panel.Hwnd)
    Assert(controller.CountTimerRunning && !controller.TimerRunning, "Focused idle panel starts only the count timer")
    baseline := controller.Engine.ScanCalls
    fourth := NewTimerFixture()
    Sleep 1200
    Assert(controller.Engine.Records.Has(fourth.Hwnd), "Focused idle polling discovers a newly opened client")
    Assert(controller.Engine.ScanCalls > baseline && controller.Engine.ScanCalls <= baseline + 3,
        "Focused idle polling runs at the one-second cadence")
    controller.Engine.ThrowOnTick := false
    controller.Arrange(false)
    Assert(controller.TimerRunning && !controller.CountTimerRunning,
        "Active arrangement suspends the focused count timer")
    controller.Cancel()
    Assert(!controller.TimerRunning && controller.CountTimerRunning,
        "Cancelling resumes count polling when the panel is still focused")
    controller.FocusOverride := 0
    controller.WindowActivation(0, 0, 0x6, controller.Panel.Hwnd)
    baseline := controller.Engine.ScanCalls
    Sleep 1200
    Assert(!controller.CountTimerRunning && controller.Engine.ScanCalls = baseline,
        "Focus loss stops idle scans immediately")
    fifth := NewTimerFixture()
    controller.FocusOverride := 1
    controller.WindowActivation(1, 0, 0x6, controller.Panel.Hwnd)
    Assert(controller.Engine.Records.Has(fifth.Hwnd), "Focus regain refreshes count immediately")
    controller.HidePanel()
    baseline := controller.Engine.ScanCalls
    Sleep 1200
    Assert(!controller.CountTimerRunning && controller.Engine.ScanCalls = baseline,
        "Hidden controls do not poll")
    if DllCall("GetForegroundWindow", "ptr") {
        controller.FocusOverride := -1
        controller.ShowPanel()
        Sleep 100
        Assert(controller.CountTimerRunning, "Native panel activation starts count polling")
        fifth.Show()
        Sleep 100
        Assert(!controller.CountTimerRunning, "Native activation of another window stops count polling")
        controller.ShowPanel()
        Sleep 100
        Assert(controller.CountTimerRunning, "Native focus regain restarts count polling")
        controller.HidePanel()
    } else
        FileAppend "SKIP: native focus transitions require the interactive desktop; deterministic focus timer checks passed.`n", "*"
    FileAppend "PASS: " passed " app timer assertions (real timer lifecycle with synthetic windows).`n", "*"
} catch as err {
    FileAppend "FAIL: " err.Message "`n" err.Stack "`n", "**"
    ExitApp 1
} finally {
    if IsObject(controller) {
        controller.Close()
        if controller.Panel
            controller.Panel.Destroy()
    }
    for fixture in fixtures
        fixture.Destroy()
}
ExitApp 0

Assert(condition, message) {
    global passed
    if !condition
        throw Error(message)
    passed += 1
}

NewTimerFixture() {
    global fixtures
    fixture := Gui("+Resize -DPIScale", "EWD app timer fixture")
    fixtures.Push(fixture)
    fixture.Show("NoActivate x140 y160 w1100 h800")
    return fixture
}

WaitForIdle() {
    global controller
    deadline := A_TickCount + 7500
    ; The app's real SetTimer drives progress; never call Engine.Tick here.
    while controller.TimerRunning && A_TickCount < deadline
        Sleep 25
    Assert(!controller.TimerRunning && controller.Engine.Jobs.Count = 0, "Processing returns to idle")
}

class CountingDistributor extends TestDistributor {
    ScanCalls := 0
    TickCalls := 0
    ThrowOnTick := false

    Scan() {
        this.ScanCalls += 1
        super.Scan()
        ; Resizable development panels share this interpreter/class, unlike EVE.
        ; Only this suite's explicitly named fixtures are test clients.
        for hwnd in this.Records.Clone() {
            if WinGetTitle(hwnd) != "EWD app timer fixture"
                this.Records.Delete(hwnd)
        }
    }

    Tick() {
        this.TickCalls += 1
        if this.ThrowOnTick
            throw Error("Synthetic timer failure")
        super.Tick()
    }
}

class TimerTestApp extends DistributorApp {
    __New(profile, monitorNames) {
        ; Exercise production app methods with fixture discovery and no settings,
        ; hotkey registration, or replacement of the user's running utility.
        this.Engine := CountingDistributor(profile, monitorNames)
        this.Settings := AppSettings(A_ScriptDir "\..\.tools\app-settings-" DllCall("GetCurrentProcessId"),
            A_ScriptDir "\..\.tools\no-legacy-settings")
        this.Panel := 0
        this.Overlays := []
        this.FocusOverride := -1
        this.InitializeTimers()
    }

    IsPanelFocused() {
        return this.FocusOverride = -1 ? super.IsPanelFocused() : this.FocusOverride
    }

    Log(message) {
    }
}

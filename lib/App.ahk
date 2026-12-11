#Include PanelTheme.ahk

class DistributorApp {
    Title := "Eve Window Arranger"
    DefaultAction := "all"
    DiagnosticsEnabled := false
    ActivePage := "Clients"
    FeedbackText := "Ready."
    FeedbackError := false
    BatchOutcomeOverride := ""

    __New() {
        this.Settings := AppSettings()
        this.ConfigPath := this.Settings.Path
        this.DataDirectory := this.Settings.Directory
        this.DefaultAction := this.Settings.DefaultAction
        this.DiagnosticsEnabled := this.Settings.DiagnosticsEnabled
        this.LogPath := this.DataDirectory "\arranger.log"
        this.Profile := {
            Executable: IniRead(this.ConfigPath, "Game", "Executable", "exefile.exe"),
            Class: IniRead(this.ConfigPath, "Game", "Class", "trinityWindow"),
            Path: IniRead(this.ConfigPath, "Game", "Path", "")}
        names := [IniRead(this.ConfigPath, "Monitors", "First", ""),
            IniRead(this.ConfigPath, "Monitors", "Second", "")]
        this.Engine := Distributor(this.Profile, names, ObjBindMethod(this, "Log"))
        this.Overlays := []
        this.SettingsGui := 0
        this.Panel := 0
        this.BuildMenu()
        this.RegisterHotkey("ArrangeNew", "^!F11", (*) => this.Arrange(false))
        this.RegisterHotkey("ArrangeAll", "^!F12", (*) => this.Arrange(true))
        this.InitializeTimers()
        OnExit((*) => this.Close())
        A_IconTip := this.Title " - on demand"
        if this.Settings.MigratedFrom != ""
            this.Log("Migrated settings from " this.Settings.MigratedFrom)
        this.Log("Started; existing windows are eligible, but nothing moves until requested.")
        if names[1] = "" || names[2] = ""
            TrayTip "Open Control Panel, then Windows > Monitors before arranging.", this.Title
        if !A_Args.Length || A_Args[1] != "--tray"
            this.ShowPanel()
    }

    BuildMenu() {
        tray := A_TrayMenu
        tray.Delete()
        tray.Add("Arrange Clients", (*) => this.ArrangeDefault())
        tray.Add("Control Panel", (*) => this.ShowPanel())
        tray.Add("Exit", (*) => ExitApp())
        tray.Default := "Arrange Clients"
        tray.ClickCount := 1
    }

    ArrangeDefault() {
        if !this.Engine.Jobs.Count
            this.Arrange(this.DefaultAction = "all")
    }

    SaveDefaultAction(action) {
        try {
            this.Settings.SaveDefaultAction(action)
            this.DefaultAction := this.Settings.DefaultAction
        } catch as err {
            MsgBox "Could not save the default action: " err.Message, this.Title, "Icon!"
        }
        this.DefaultActionControl.Choose(this.DefaultAction = "all" ? 2 : 1)
        this.RefreshStatus()
    }

    InitializeTimers() {
        this.Timer := ObjBindMethod(this, "Tick")
        this.TimerRunning := false
        this.CountTimer := ObjBindMethod(this, "CountTick")
        this.CountTimerRunning := false
        this.FocusHandler := ObjBindMethod(this, "WindowActivation")
        OnMessage(0x6, this.FocusHandler) ; WM_ACTIVATE, event-driven timer start/stop
    }

    IsPanelFocused() {
        return this.Panel && DllCall("IsWindowVisible", "ptr", this.Panel.Hwnd)
            && !DllCall("IsIconic", "ptr", this.Panel.Hwnd)
            && DllCall("GetForegroundWindow", "ptr") = this.Panel.Hwnd
    }

    SetCountTimer(running) {
        if running = this.CountTimerRunning
            return
        this.CountTimerRunning := running
        SetTimer this.CountTimer, running ? 1000 : 0
    }

    WindowActivation(wParam, lParam, message, hwnd) {
        if !this.Panel || hwnd != this.Panel.Hwnd
            return
        active := (wParam & 0xFFFF) != 0 && !(wParam >> 16)
        if active && !this.Engine.Jobs.Count {
            this.Engine.Scan()
            this.RefreshStatus()
        }
        this.SetCountTimer(active && !this.Engine.Jobs.Count)
    }

    CountTick() {
        if !this.IsPanelFocused() || this.Engine.Jobs.Count {
            this.SetCountTimer(false)
            return
        }
        this.Engine.Scan()
        this.RefreshStatus()
    }

    RegisterHotkey(key, defaultKey, callback) {
        binding := IniRead(this.ConfigPath, "Hotkeys", key, defaultKey)
        if binding = ""
            return
        try Hotkey binding, callback
        catch as err
            MsgBox "Could not register " key " shortcut: " binding "`n" err.Message,
                this.Title, "Icon!"
    }

    Log(message) {
        try {
            if FileExist(this.LogPath) && FileGetSize(this.LogPath) > 262144
                FileMove this.LogPath, this.LogPath ".old", true
            FileAppend FormatTime(, "yyyy-MM-dd HH:mm:ss") " " message "`n", this.LogPath, "UTF-8"
        }
    }

    Tick() {
        try {
            this.Engine.Tick()
        } catch as err {
            this.BatchOutcomeOverride := "Could not arrange clients."
            this.Engine.Cancel()
            this.Log("Error: " err.Message)
            this.SetFeedback("Could not arrange clients.")
        }
        this.SyncTimer()
        this.RefreshStatus()
    }

    SyncTimer() {
        running := this.Engine.Jobs.Count > 0
        this.SetCountTimer(!running && this.IsPanelFocused())
        if running = this.TimerRunning
            return
        this.TimerRunning := running
        SetTimer this.Timer, running ? 50 : 0
        this.Log("Arrangement timer " (running ? "started" : "stopped; idle"))
    }

    RefreshStatus() {
        if this.Engine.LastSummary != "" {
            outcome := this.BatchOutcomeOverride != "" ? this.BatchOutcomeOverride
                : (this.Engine.Failed ? "Could not arrange clients."
                    : (this.Engine.Released ? "Arrangement cancelled."
                        : (this.Engine.Completed ? "Arrangement complete." : "Could not arrange clients.")))
            this.SetFeedback(outcome)
            this.Engine.LastSummary := ""
            this.BatchOutcomeOverride := ""
        }
        A_IconTip := this.Title " - " (this.DefaultAction = "all" ? "Arrange all clients" : "Arrange new clients")
            . (this.DiagnosticsEnabled ? "; " this.Engine.Jobs.Count " pending" : "")
        if this.Panel {
            running := this.Engine.Jobs.Count > 0
            this.PanelBusy := running
            this.CancelButton.Visible := running && this.ActivePage = "Clients"
            this.ArrangeAllButton.Enabled := !running
            this.ArrangeNewButton.Enabled := !running
            this.MonitorsButton.Enabled := !running
            count := this.Engine.Records.Count
            text := count " EVE " (count = 1 ? "client" : "clients") " open."
            if this.Status.Text != text
                this.Status.Text := text
        }
    }

    SetFeedback(text) {
        this.FeedbackText := text
        this.FeedbackError := text = "Could not arrange clients."
        if this.Panel && this.Feedback.Text != text {
            this.Feedback.Text := text
            this.Theme.Invalidate()
        }
    }

    Cancel() {
        if !this.Engine.Jobs.Count
            return
        this.BatchOutcomeOverride := "Arrangement cancelled."
        this.Engine.Cancel()
        this.SyncTimer()
        this.RefreshStatus()
    }

    ShowPanel() {
        if !this.Panel {
            old := Desktop.EnterDpi()
            try this.BuildPanel()
            finally DllCall("SetThreadDpiAwarenessContext", "ptr", old, "ptr")
            this.Engine.Scan()
            this.RefreshStatus()
            this.Panel.Show("w" this.Theme.S(584) " h" this.Theme.S(166))
            this.ArrangeAllButton.Focus()
        } else {
            this.Engine.Scan()
            this.RefreshStatus()
            this.Panel.Show()
        }
        this.SyncTimer()
    }

    BuildPanel() {
        panel := Gui("+Resize -DPIScale", this.Title)
        panel.MarginX := 0, panel.MarginY := 0
        this.Theme := theme := PanelTheme(this, panel)
        this.Navigation := Map()
        for index, name in ["Clients", "Windows", "Settings"] {
            button := theme.Add(panel.AddRadio((index = 1 ? "Group " : "")
                "x0 y0 w1 h1 +0x1000", name), "nav", 11) ; native push-like radio group
            button.OnEvent("Click", ObjBindMethod(this, "Navigate", name))
            this.Navigation[name] := button
        }
        this.Status := theme.Add(panel.AddText("x0 y0 w1 h1 +0x200 BackgroundTrans", "0 EVE clients open."), "count", 12)
        this.ArrangeAllButton := theme.Add(panel.AddButton("Group Default x0 y0 w1 h1", "Arrange all clients"), "primary", 11)
        this.ArrangeAllButton.OnEvent("Click", (*) => this.Arrange(true))
        this.ArrangeNewButton := theme.Add(panel.AddButton("x0 y0 w1 h1", "Arrange new clients"), "secondary", 11)
        this.ArrangeNewButton.OnEvent("Click", (*) => this.Arrange(false))
        this.Feedback := theme.Add(panel.AddText("x0 y0 w1 h1 +0x200 BackgroundTrans", this.FeedbackText), "feedback", 10)
        this.CancelButton := theme.Add(panel.AddButton("Hidden x0 y0 w1 h1", "Cancel"), "secondary", 10)
        this.CancelButton.OnEvent("Click", (*) => this.Cancel())
        this.HideButton := theme.Add(panel.AddButton("x0 y0 w1 h1", "Hide to tray"), "secondary", 10)
        this.HideButton.OnEvent("Click", (*) => this.HidePanel())
        this.MonitorsButton := theme.Add(panel.AddButton("Hidden x0 y0 w1 h1", "Monitors..."), "secondary", 11)
        this.MonitorsButton.OnEvent("Click", (*) => this.MonitorSettings())
        this.DefaultActionLabel := theme.Add(panel.AddText("Hidden x0 y0 w1 h1 BackgroundTrans", "Tray default action:"), "label", 11)
        this.DefaultActionControl := theme.Add(panel.AddDropDownList("Hidden x0 y0 w1 +0x210",
            ["Arrange new clients", "Arrange all clients"]), "combo", 11)
        this.DefaultActionControl.Choose(this.DefaultAction = "all" ? 2 : 1)
        this.DefaultActionControl.OnEvent("Change", (*) =>
            this.SaveDefaultAction(this.DefaultActionControl.Value = 2 ? "all" : "new"))
        this.PageControls := Map("Clients", [this.Status, this.ArrangeAllButton, this.ArrangeNewButton, this.Feedback],
            "Windows", [this.MonitorsButton], "Settings", [this.DefaultActionLabel, this.DefaultActionControl])
        this.PanelBusy := false
        this.Panel := panel
        panel.OnEvent("Close", (*) => this.HidePanel())
        panel.OnEvent("Size", (gui, state, width, height) => state != -1 ? this.LayoutPanel(width, height) : 0)
        this.SelectPage("Clients")
        this.LayoutPanel(theme.S(584), theme.S(166))
    }

    Navigate(name, *) {
        this.SelectPage(name)
    }

    SelectPage(name) {
        if !this.PageControls.Has(name)
            return
        this.ActivePage := name
        for page, controls in this.PageControls {
            this.Navigation[page].Value := page = name
            for control in controls
                control.Visible := page = name
        }
        this.ArrangeAllButton.Opt(name = "Clients" ? "+Default" : "-Default")
        if name != "Clients"
            SendMessage 0x401, 0, 0, this.Panel.Hwnd ; DM_SETDEFID: no hidden Clients default
        this.RefreshStatus()
        this.Theme.Invalidate()
    }

    LayoutPanel(width, height) {
        t := this.Theme, s := ObjBindMethod(t, "S")
        available := width - s(132), first := Floor((available - s(10)) / 2)
        secondX := s(116) + first + s(10)
        for index, name in ["Clients", "Windows", "Settings"]
            this.Navigation[name].Move(0, s(6 + (index - 1) * 39), s(99), s(39))
        this.Status.Move(s(116), s(24), available, Max(s(22), t.Controls[this.Status.Hwnd].FontHeight))
        this.ArrangeAllButton.Move(s(116), s(57), first, s(38))
        this.ArrangeNewButton.Move(secondX, s(57), available - first - s(10), s(38))
        this.Feedback.Move(s(116), height - s(36), first, s(20))
        this.CancelButton.Move(secondX, height - s(41), s(70), s(28))
        this.HideButton.Move(width - s(114), height - s(41), s(98), s(28))
        this.MonitorsButton.Move(s(116), s(24), s(222), s(38))
        this.DefaultActionLabel.Move(s(116), s(24), available, s(22))
        this.DefaultActionControl.Move(s(116), s(57), Min(available, s(300)))
        this.Theme.Invalidate()
    }

    HidePanel() {
        this.SetCountTimer(false)
        this.Panel.Hide()
    }

    Arrange(all) {
        if this.Engine.Jobs.Count
            return
        this.BatchOutcomeOverride := ""
        try {
            count := this.Engine.Arrange(all)
            this.SetFeedback(count ? "Arranging clients…" : "No clients to arrange.")
            this.SyncTimer()
            this.RefreshStatus()
        } catch as err {
            this.Log("Arrangement error: " err.Message)
            this.SetFeedback("Could not arrange clients.")
            this.SyncTimer()
            this.RefreshStatus()
        }
    }

    MonitorSettings() {
        if this.Engine.Jobs.Count
            return
        if this.SettingsGui {
            this.SettingsGui.Show()
            return
        }
        monitors := Desktop.Monitors(), labels := []
        if monitors.Length < 2 {
            MsgBox "Two active monitors are required.", this.Title, "Icon!"
            return
        }
        for monitor in monitors
            labels.Push(monitor.Name "  (" monitor.Left ", " monitor.Top ")  "
                (monitor.Right - monitor.Left) " x " (monitor.Bottom - monitor.Top))
        settings := Gui(, "EVE monitor assignments")
        settings.SetFont("s10", "Segoe UI")
        settings.AddText("w540", "Choose the displays used for the four-position cycle.`nThese device names are not Windows Display Settings numbers.")
        settings.AddText(, "Monitor 1: slots 1 (left) and 2 (right)")
        first := settings.AddDropDownList("w540", labels)
        settings.AddText(, "Monitor 2: slots 3 (left) and 4 (right)")
        second := settings.AddDropDownList("w540", labels)
        first.Choose(1), second.Choose(2)
        for index, monitor in monitors {
            if monitor.Name = this.Engine.MonitorNames[1]
                first.Choose(index)
            if monitor.Name = this.Engine.MonitorNames[2]
                second.Choose(index)
        }
        settings.AddButton("w150", "Identify displays").OnEvent("Click", (*) => this.Identify(monitors))
        settings.AddButton("x+10 w110 Default", "Save").OnEvent("Click",
            (*) => this.SaveMonitors(settings, monitors, first.Value, second.Value))
        settings.OnEvent("Close", (*) => this.CloseSettings(settings))
        this.SettingsGui := settings
        settings.Show()
    }

    SaveMonitors(settings, monitors, first, second) {
        if first = second {
            MsgBox "Choose two different displays.", this.Title, "Icon!"
            return
        }
        try {
            names := [monitors[first].Name, monitors[second].Name]
            IniWrite names[1], this.ConfigPath, "Monitors", "First"
            IniWrite names[2], this.ConfigPath, "Monitors", "Second"
            this.Engine.MonitorNames := names
            this.CloseSettings(settings)
            this.Log("Monitor assignments: " names[1] ", " names[2])
        } catch as err
            MsgBox "Could not save settings: " err.Message, this.Title, "Icon!"
    }

    CloseSettings(settings) {
        settings.Destroy()
        this.SettingsGui := 0
        this.HideOverlays()
    }

    Identify(monitors) {
        this.HideOverlays()
        old := Desktop.EnterDpi()
        try {
            for monitor in monitors {
                overlay := Gui("+AlwaysOnTop -Caption +ToolWindow -DPIScale")
                overlay.BackColor := "202830"
                overlay.SetFont("s24 cFFFFFF", "Segoe UI")
                overlay.AddText("Center w440 h90", monitor.Name "`n(" monitor.Left ", " monitor.Top ")")
                overlay.Show("NoActivate x" (monitor.Left + 60) " y" (monitor.Top + 60))
                this.Overlays.Push(overlay)
            }
        } finally DllCall("SetThreadDpiAwarenessContext", "ptr", old, "ptr")
        SetTimer (*) => this.HideOverlays(), -4000
    }

    HideOverlays() {
        for overlay in this.Overlays
            overlay.Destroy()
        this.Overlays := []
    }

    Close() {
        SetTimer this.Timer, 0
        this.SetCountTimer(false)
        OnMessage(0x6, this.FocusHandler, 0)
        this.Engine.Close()
        this.HideOverlays()
        if this.HasOwnProp("Theme")
            this.Theme.Close()
    }
}

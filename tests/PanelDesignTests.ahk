#Requires AutoHotkey v2.0
#SingleInstance Off
#Include ..\lib\Windows.ahk
#Include ..\lib\Distributor.ahk
#Include ..\lib\Settings.ahk
#Include ..\lib\App.ahk
#Include ..\tools\PanelCapture.ahk
TraySetIcon A_ScriptDir "\..\assets\eve-window-arranger.ico"

; Tests the real native fonts/layout at simulated scales. This does not change
; display settings or establish mixed-DPI hardware behavior. --capture optionally
; saves PrintWindow renders of this process's own GUI for visual review.
passed := 0, failure := "", controller := 0
capture := A_Args.Length && A_Args[1] = "--capture"
try {
    controller := DesignTestApp()
    controller.ShowPanel()
    Assert(controller.Status.Text = "0 EVE clients open.", "Zero-client copy matches the handoff")
    Assert(controller.Engine.Jobs.Count = 0, "Rendering never starts arrangement")
    for dpi in [96, 120, 144, 192] {
        theme := controller.Theme
        theme.ApplyDpi(dpi)
        controller.Panel.Show("w" theme.S(584) " h" theme.S(166))
        controller.LayoutPanel(theme.S(584), theme.S(166))
        for hwnd, item in theme.Controls {
            if item.Kind = "combo"
                continue
            dc := DllCall("GetDC", "ptr", hwnd, "ptr")
            font := SendMessage(0x31, 0, 0, hwnd)
            previous := DllCall("SelectObject", "ptr", dc, "ptr", font, "ptr")
            size := Buffer(8)
            DllCall("GetTextExtentPoint32W", "ptr", dc, "str", item.Control.Text,
                "int", StrLen(item.Control.Text), "ptr", size)
            DllCall("SelectObject", "ptr", dc, "ptr", previous)
            DllCall("ReleaseDC", "ptr", hwnd, "ptr", dc)
            item.Control.GetPos(, , &width, &height)
            padding := theme.S(item.Kind = "nav" ? 22 : 8)
            Assert(NumGet(size, 0, "int") <= width - padding && NumGet(size, 4, "int") <= height,
                "Text fits at " dpi " DPI: " item.Control.Text " (text=" NumGet(size, 0, "int") "x"
                    NumGet(size, 4, "int") ", box=" width "x" height ")")
        }
        if capture {
            Sleep 75
            CapturePanel(controller.Panel, "clients-" dpi)
        }
    }
    controller.Theme.ApplyDpi(96)
    controller.Panel.Show("w584 h166")
    controller.LayoutPanel(584, 166)
    controller.SelectPage("Windows")
    Assert(controller.MonitorsButton.Visible && !controller.DefaultActionControl.Visible,
        "Only Monitors is exposed in Windows")
    if capture
        CapturePanel(controller.Panel, "windows")
    controller.SelectPage("Settings")
    Assert(controller.DefaultActionControl.Visible && !controller.ArrangeAllButton.Visible,
        "Only the existing preference is exposed in Settings")
    if capture
        CapturePanel(controller.Panel, "settings")
    controller.SelectPage("Clients")
    controller.Panel.Show("w800 h320")
    controller.LayoutPanel(800, 320)
    controller.HideButton.GetPos(&x, &y)
    Assert(x = 686 && y = 279, "Resized footer stays anchored with fixed button dimensions")
    controller.ArrangeAllButton.GetPos(, , &allWidth)
    controller.ArrangeNewButton.GetPos(, , &newWidth)
    Assert(Abs(allWidth - newWidth) <= 1, "Resized arrangement actions split available width")
    if capture
        CapturePanel(controller.Panel, "clients-enlarged")
    FileAppend "PASS: " passed " panel design assertions (native font metrics at simulated 100/125/150/200% scales).`n", "*"
} catch as err {
    failure := err.Message "`n" err.Stack
} finally {
    if IsObject(controller) {
        controller.Close()
        controller.Panel.Destroy()
    }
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

class DesignTestApp extends DistributorApp {
    __New() {
        this.Settings := AppSettings(A_ScriptDir "\..\.tools\design-test-" DllCall("GetCurrentProcessId"),
            A_ScriptDir "\..\.tools\no-legacy")
        this.DefaultAction := this.Settings.DefaultAction
        ; Never matches EVE, another development panel, or fixture clients.
        this.Engine := Distributor({Executable: "ewa-design-test-no-client.exe", Class: "trinityWindow", Path: ""}, ["", ""])
        this.Panel := 0, this.Overlays := []
        this.InitializeTimers()
    }
    Log(message) {
    }
}

CapturePanel(panel, name) {
    folder := A_ScriptDir "\..\output\clients-concepts\implemented"
    DirCreate folder
    SavePanelCapture(panel, folder "\" name ".png")
}

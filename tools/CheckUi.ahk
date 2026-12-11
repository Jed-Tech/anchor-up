#Requires AutoHotkey v2.0
#SingleInstance Off
#NoTrayIcon
#Include ..\lib\Windows.ahk
#Include ..\lib\Distributor.ahk
#Include ..\lib\Settings.ahk
#Include ..\lib\App.ahk
#Include PreviewApp.ahk

; Count actual calls, including attempts that cannot create jobs with zero clients.
class UiCheckDistributor extends Distributor {
    ArrangeCalls := 0
    Arrange(all := false) {
        this.ArrangeCalls += 1
        return super.Arrange(all)
    }
}
class UiCheckApp extends PreviewApp {
    ArrangeCalls := 0
    __New(directory) {
        super.__New(directory)
        this.Engine.Close()
        this.Engine := UiCheckDistributor({Executable: "ewa-preview-no-clients.exe", Class: "trinityWindow", Path: ""}, ["", ""])
        this.Title := "Eve Window Arranger - UI smoke check"
    }
    Arrange(all) {
        this.ArrangeCalls += 1
        return super.Arrange(all)
    }
    SelectPage(name) {
        super.SelectPage(name)
        ; Write after the real navigation callback, not from an independent timer.
        report := FileOpen(this.Settings.Directory "\state.txt", "w", "UTF-8")
        report.Write(this.ArrangeCalls "`n" this.Engine.ArrangeCalls "`n" this.Engine.Jobs.Count
            "`n" (this.TimerRunning ? 1 : 0) "`n" this.ActivePage)
        report.Close()
    }
}

try {
    if A_Args.Length != 1
        throw Error("Run tools/CheckUi.ps1.")
    directory := A_Args[1]
    TraySetIcon A_ScriptDir "\..\assets\eve-window-arranger.ico"
    app := UiCheckApp(directory)
    OnExit((*) => app.Close())
    app.ShowPanel()
    SetTimer (*) => ExitApp(1), -60000
} catch as err {
    FileAppend "FAIL: " err.Message "`n", "**"
    ExitApp 1
}


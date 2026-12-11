#Requires AutoHotkey v2.0
#SingleInstance Off
#NoTrayIcon
#Include ..\lib\Windows.ahk
#Include ..\lib\Distributor.ahk
#Include ..\lib\Settings.ahk
#Include ..\lib\App.ahk
#Include PanelCapture.ahk

#Include PreviewApp.ahk

app := 0, failure := ""
try {
    if A_Args.Length != 2 || !InStr("|Clients|Windows|Settings|", "|" A_Args[1] "|")
        throw Error("Use Preview.ps1 -Page Clients, Windows, or Settings.")
    SplitPath A_Args[2], , &directory
    TraySetIcon A_ScriptDir "\..\assets\eve-window-arranger.ico"
    app := PreviewApp(directory)
    app.ShowPanel()
    app.SelectPage(A_Args[1])
    Sleep 100
    SavePanelCapture(app.Panel, A_Args[2])
} catch as err {
    failure := err.Message "`n" err.Stack
} finally {
    if IsObject(app) {
        app.Close()
        if app.Panel
            app.Panel.Destroy()
    }
}
if failure != "" {
    FileAppend "FAIL: " failure "`n", "**"
    ExitApp 1
}
ExitApp 0


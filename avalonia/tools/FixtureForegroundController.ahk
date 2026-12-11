#Requires AutoHotkey v2.0
#SingleInstance Off

if A_Args.Length != 2
    ExitApp 2

placementPid := Integer(A_Args[1])
responsePath := A_Args[2]
if placementPid <= 0
    ExitApp 2

; Hold the exact test host open for identity checks through the confirmation.
placementProcess := DllCall("OpenProcess", "uint", 0x00100000, "int", false, "uint", placementPid, "ptr")
if !placementProcess
    ExitApp 3
OnExit((*) => DllCall("CloseHandle", "ptr", placementProcess))

controller := Gui(, "Anchor Up fixture controller")
status := controller.AddText("w420 r3", "Click Run focus check to test activation of the two synthetic fixture windows.")
runButton := controller.AddButton("Default w150", "Run focus check")
runButton.OnEvent("Click", GrantForeground)
controller.OnEvent("Close", (*) => ExitApp())
controller.Show()

GrantForeground(*) {
    if DllCall("GetForegroundWindow", "ptr") != controller.Hwnd {
        status.Text := "Select this controller window, then click Run focus check."
        return
    }
    if DllCall("WaitForSingleObject", "ptr", placementProcess, "uint", 0, "uint") != 258
        ExitApp 3

    granted := DllCall("AllowSetForegroundWindow", "uint", placementPid, "int")
    FileAppend granted ? "Granted" : "Denied", responsePath, "UTF-8-RAW"
    runButton.Enabled := false
    status.Text := granted ? "Focus check running. Leave the fixture windows alone until it finishes."
        : "Windows denied the foreground grant. The fixture run will record a blocked check."
}

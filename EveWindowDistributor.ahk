#Requires AutoHotkey v2.0
#SingleInstance Force
; Compatibility launcher for existing shortcuts. Use EveWindowArranger.ahk for packaging.
trayArgument := A_Args.Length && A_Args[1] = "--tray" ? " --tray" : ""
Run '"' A_AhkPath '" "' A_ScriptDir '\EveWindowArranger.ahk"' trayArgument
ExitApp
#Requires AutoHotkey v2.0
#SingleInstance Force
;@Ahk2Exe-SetMainIcon assets\eve-window-arranger.ico
;@Ahk2Exe-SetName Eve Window Arranger
;@Ahk2Exe-SetDescription Arrange EVE Online client windows
;@Ahk2Exe-SetVersion 0.2.0.1
;@Ahk2Exe-SetOrigFilename EveWindowArranger.exe
#Include lib\Windows.ahk
#Include lib\Distributor.ahk
#Include lib\Settings.ahk
#Include lib\App.ahk

; Set before creating any GUI so controls and dialogs inherit the app icon.
; Compiled builds use the embedded main icon and need no external icon file.
if !A_IsCompiled
    TraySetIcon A_ScriptDir "\assets\eve-window-arranger.ico"

Persistent
app := DistributorApp()


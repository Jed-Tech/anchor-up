#Requires AutoHotkey v2.0
#SingleInstance Off
; Separate-process fixture for asynchronous placement and stack-order tests.
if A_Args.Length != 2
    ExitApp 2
fixtureNumber := Integer(A_Args[2])
fixture := Gui("+Resize -DPIScale", "EWD process fixture " fixtureNumber)
fixture.AddText(, "Synthetic fixture " fixtureNumber)
fixture.OnEvent("Close", (*) => ExitApp())
OnMessage(0x24, MinimumSize)
; Make earlier occupants slower, exposing cross-process ordering races.
OnMessage(0x83, (*) => Sleep(fixtureNumber <= 4 ? 180 : 10)) ; WM_NCCALCSIZE
fixture.Show("NoActivate x140 y160 w1100 h800")
Sleep 150
FileAppend fixture.Hwnd, A_Args[1]

MinimumSize(wParam, lParam, *) {
    NumPut("int", 1040, "int", 739, lParam, 24)
    return 0
}


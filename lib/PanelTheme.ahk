; Native controls retain dialog navigation, accessible names, and checked state.
; Only their surfaces are custom drawn. Geometry and fonts scale once, in pixels.
class PanelTheme {
    __New(app, panel) {
        this.App := app
        this.Panel := panel
        this.Controls := Map()
        this.Fonts := []
        this.NavCallback := CallbackCreate(ObjBindMethod(this, "NavigationKey"), , 6)
        this.ComboCallback := CallbackCreate(ObjBindMethod(this, "ComboMessage"), , 6)
        this.ComboBrush := DllCall("CreateSolidBrush", "uint", this.Color("2F2926"), "ptr")
        this.ComboBorderBrush := DllCall("CreateSolidBrush", "uint", this.Color("8D6746"), "ptr")
        this.ComboLists := Map()
        this.Dpi := DllCall("GetDpiForWindow", "ptr", panel.Hwnd, "uint")
        this.Handlers := Map()
        for pair in [[0x4E, "Notify"], [0x14, "Erase"], [0x138, "StaticColor"],
            [0x2E0, "DpiChanged"], [0x24, "MinimumSize"], [0x1A, "SystemChanged"], [0x2B, "ComboItem"]] {
            handler := ObjBindMethod(this, pair[2])
            this.Handlers[pair[1]] := handler
            OnMessage(pair[1], handler)
        }
        this.UpdateSystemColors()
    }

    S(value) => Round(value * this.Dpi / 96)

    Color(hex) {
        value := Integer("0x" hex)
        return ((value & 0xFF) << 16) | (value & 0xFF00) | (value >> 16)
    }

    UpdateSystemColors() {
        contrast := Buffer(A_PtrSize = 8 ? 16 : 12, 0)
        NumPut("uint", contrast.Size, contrast)
        DllCall("SystemParametersInfoW", "uint", 0x42, "uint", contrast.Size, "ptr", contrast, "uint", 0)
        this.HighContrast := (NumGet(contrast, 4, "uint") & 1) != 0
        this.Panel.BackColor := this.HighContrast
            ? Format("{:06X}", this.Color(Format("{:06X}", DllCall("GetSysColor", "int", 15, "uint")))) : "2D2825"
        ; Native frame, caption controls, system menu, and DWM shadow stay intact.
        dark := Buffer(4, 0), caption := Buffer(4, 0)
        NumPut("int", !this.HighContrast, dark)
        NumPut("uint", this.HighContrast ? 0xFFFFFFFF : this.Color("332D2A"), caption)
        DllCall("dwmapi\DwmSetWindowAttribute", "ptr", this.Panel.Hwnd, "uint", 20, "ptr", dark, "uint", 4)
        DllCall("dwmapi\DwmSetWindowAttribute", "ptr", this.Panel.Hwnd, "uint", 35, "ptr", caption, "uint", 4)
    }

    Add(control, kind, points) {
        this.Controls[control.Hwnd] := {Control: control, Kind: kind, Points: points}
        this.SetFont(control, points)
        if kind = "nav"
            DllCall("comctl32\SetWindowSubclass", "ptr", control.Hwnd, "ptr", this.NavCallback, "uptr", 1, "uptr", 0)
        if kind = "combo" {
            control.Opt("-E0x200 -0x800000")
            DllCall("comctl32\SetWindowSubclass", "ptr", control.Hwnd, "ptr", this.ComboCallback, "uptr", 1, "uptr", 0)
            info := Buffer(A_PtrSize = 8 ? 64 : 52, 0)
            NumPut("uint", info.Size, info)
            DllCall("GetComboBoxInfo", "ptr", control.Hwnd, "ptr", info)
            list := NumGet(info, A_PtrSize = 8 ? 56 : 48, "ptr")
            this.ComboLists[list] := control.Hwnd
            DllCall("comctl32\SetWindowSubclass", "ptr", list, "ptr", this.ComboCallback, "uptr", 1, "uptr", 0)
        }
        return control
    }

    NavigationKey(hwnd, message, wParam, lParam, id, data) {
        ; Only navigation rows claim Enter. Other controls retain native dialog
        ; defaults, Space activation, arrow navigation, and editable-field keys.
        if message = 0x87 && wParam = 13 ; WM_GETDLGCODE, VK_RETURN
            return DllCall("comctl32\DefSubclassProc", "ptr", hwnd, "uint", message,
                "uptr", wParam, "ptr", lParam, "ptr") | 4 ; DLGC_WANTMESSAGE
        if (message = 0x100 || message = 0x101) && wParam = 13 {
            if message = 0x100
                this.App.SelectPage(this.Controls[hwnd].Control.Text)
            return 0
        }
        return DllCall("comctl32\DefSubclassProc", "ptr", hwnd, "uint", message,
            "uptr", wParam, "ptr", lParam, "ptr")
    }

    ApplyDpi(dpi) {
        this.Dpi := dpi
        oldFonts := this.Fonts, this.Fonts := []
        for hwnd, item in this.Controls
            this.SetFont(item.Control, item.Points)
        for font in oldFonts
            DllCall("DeleteObject", "ptr", font)
    }

    SetFont(control, points) {
        font := DllCall("CreateFontW", "int", -Round(points * this.Dpi / 72), "int", 0,
            "int", 0, "int", 0, "int", 400, "uint", 0, "uint", 0, "uint", 0,
            "uint", 1, "uint", 0, "uint", 0, "uint", 5, "uint", 0, "str", "Segoe UI", "ptr")
        this.Fonts.Push(font)
        SendMessage 0x30, font, 1, control.Hwnd ; WM_SETFONT
        dc := DllCall("GetDC", "ptr", control.Hwnd, "ptr")
        previous := DllCall("SelectObject", "ptr", dc, "ptr", font, "ptr")
        metrics := Buffer(60, 0)
        DllCall("GetTextMetricsW", "ptr", dc, "ptr", metrics)
        this.Controls[control.Hwnd].FontHeight := NumGet(metrics, 0, "int")
        DllCall("SelectObject", "ptr", dc, "ptr", previous)
        DllCall("ReleaseDC", "ptr", control.Hwnd, "ptr", dc)
        if this.Controls[control.Hwnd].Kind = "combo" {
            height := Max(this.S(28), this.Controls[control.Hwnd].FontHeight + this.S(8))
            SendMessage 0x153, 0, height, control.Hwnd ; CB_SETITEMHEIGHT, option rows
            SendMessage 0x153, -1, height, control.Hwnd ; selected field
        }
    }

    ComboMessage(hwnd, message, wParam, lParam, id, data) {
        if this.ComboLists.Has(hwnd) {
            result := DllCall("comctl32\DefSubclassProc", "ptr", hwnd, "uint", message,
                "uptr", wParam, "ptr", lParam, "ptr")
            if !this.HighContrast && (message = 0x85 || message = 0x317) { ; nonclient border / WM_PRINT
                dc := message = 0x317 ? wParam : DllCall("GetWindowDC", "ptr", hwnd, "ptr")
                rect := Buffer(16)
                DllCall("GetWindowRect", "ptr", hwnd, "ptr", rect)
                border := this.Rect(0, 0, NumGet(rect, 8, "int") - NumGet(rect, 0, "int"),
                    NumGet(rect, 12, "int") - NumGet(rect, 4, "int"))
                DllCall("FrameRect", "ptr", dc, "ptr", border, "ptr", this.ComboBorderBrush)
                if message = 0x85
                    DllCall("ReleaseDC", "ptr", hwnd, "ptr", dc)
            }
            return result
        }
        if message = 0x200 || message = 0x2A3 { ; mouse move / leave
            item := this.Controls[hwnd], hot := message = 0x200
            if !item.HasOwnProp("Hot") || item.Hot != hot {
                item.Hot := hot
                if hot {
                    track := Buffer(A_PtrSize = 8 ? 24 : 16, 0)
                    NumPut("uint", track.Size, "uint", 2, "ptr", hwnd, track)
                    DllCall("TrackMouseEvent", "ptr", track)
                }
                DllCall("InvalidateRect", "ptr", hwnd, "ptr", 0, "int", false)
            }
        }
        if message = 0x134 && !this.HighContrast { ; WM_CTLCOLORLISTBOX
            DllCall("SetTextColor", "ptr", wParam, "uint", this.Color("F2EFEB"))
            DllCall("SetBkColor", "ptr", wParam, "uint", this.Color("2F2926"))
            return this.ComboBrush
        }
        result := DllCall("comctl32\DefSubclassProc", "ptr", hwnd, "uint", message,
            "uptr", wParam, "ptr", lParam, "ptr")
        if !this.HighContrast && (message = 0xF || message = 0x318) { ; WM_PAINT / WM_PRINTCLIENT
            dc := message = 0x318 ? wParam : DllCall("GetDC", "ptr", hwnd, "ptr")
            try this.DrawCombo(dc, this.Controls[hwnd])
            finally {
                if message = 0xF
                    DllCall("ReleaseDC", "ptr", hwnd, "ptr", dc)
            }
        }
        return result
    }

    DrawCombo(dc, item) {
        control := item.Control, rect := Buffer(16)
        DllCall("GetClientRect", "ptr", control.Hwnd, "ptr", rect)
        width := NumGet(rect, 8, "int"), height := NumGet(rect, 12, "int")
        open := SendMessage(0x157, 0, 0, control.Hwnd) ; CB_GETDROPPEDSTATE
        this.DrawButton(dc, item, width, height, open ? 1 : (item.HasOwnProp("Hot") && item.Hot ? 0x40 : 0), "")
        saved := DllCall("SaveDC", "ptr", dc)
        try {
            DllCall("SelectObject", "ptr", dc, "ptr", SendMessage(0x31, 0, 0, control.Hwnd))
            DllCall("SetBkMode", "ptr", dc, "int", 1)
            color := this.Color(control.Enabled ? "F2EFEB" : "A99E94")
            DllCall("SetTextColor", "ptr", dc, "uint", color)
            textRect := this.Rect(this.S(10), 0, width - this.S(44), height)
            DllCall("DrawTextW", "ptr", dc, "str", control.Text, "int", -1, "ptr", textRect, "uint", 0x8824)
            pen := DllCall("CreatePen", "int", 0, "int", Max(1, this.S(1)), "uint", color, "ptr")
            previous := DllCall("SelectObject", "ptr", dc, "ptr", pen, "ptr")
            x := width - this.S(17), y := Floor(height / 2)
            DllCall("MoveToEx", "ptr", dc, "int", x - this.S(4), "int", y - this.S(2), "ptr", 0)
            DllCall("LineTo", "ptr", dc, "int", x, "int", y + this.S(2))
            DllCall("LineTo", "ptr", dc, "int", x + this.S(4), "int", y - this.S(2))
            DllCall("SelectObject", "ptr", dc, "ptr", previous)
            DllCall("DeleteObject", "ptr", pen)
            if DllCall("GetFocus", "ptr") = control.Hwnd && !(SendMessage(0x129, 0, 0, control.Hwnd) & 1) {
                focus := this.Rect(this.S(4), this.S(4), width - this.S(8), height - this.S(8))
                DllCall("SetTextColor", "ptr", dc, "uint", this.Color("BDA78B"))
                DllCall("DrawFocusRect", "ptr", dc, "ptr", focus)
            }
        } finally DllCall("RestoreDC", "ptr", dc, "int", saved)
    }

    ComboItem(wParam, lParam, message, hwnd) {
        if hwnd != this.Panel.Hwnd || NumGet(lParam, 0, "uint") != 3 ; ODT_COMBOBOX
            return
        handleOffset := A_PtrSize = 8 ? 24 : 20
        controlHwnd := NumGet(lParam, handleOffset, "ptr")
        if !this.Controls.Has(controlHwnd) || this.Controls[controlHwnd].Kind != "combo"
            return
        dc := NumGet(lParam, handleOffset + A_PtrSize, "ptr")
        rect := lParam + handleOffset + 2 * A_PtrSize
        selected := NumGet(lParam, 16, "uint") & 1
        saved := DllCall("SaveDC", "ptr", dc)
        try {
            if this.HighContrast {
                DllCall("FillRect", "ptr", dc, "ptr", rect,
                    "ptr", DllCall("GetSysColorBrush", "int", selected ? 13 : 5, "ptr"))
                color := DllCall("GetSysColor", "int", selected ? 14 : 8, "uint")
            } else {
                this.Fill(dc, rect, selected ? "40362D" : "2F2926")
                color := this.Color("F2EFEB")
            }
            index := NumGet(lParam, 8, "uint")
            if index != 0xFFFFFFFF {
                length := SendMessage(0x149, index, 0, controlHwnd)
                text := Buffer((length + 1) * 2, 0)
                SendMessage 0x148, index, text.Ptr, controlHwnd ; CB_GETLBTEXT
                DllCall("SelectObject", "ptr", dc, "ptr", SendMessage(0x31, 0, 0, controlHwnd))
                DllCall("SetBkMode", "ptr", dc, "int", 1)
                DllCall("SetTextColor", "ptr", dc, "uint", color)
                bounds := Desktop.Rect(rect)
                textRect := this.Rect(bounds.Left + this.S(10), bounds.Top,
                    bounds.Right - bounds.Left - this.S(20), bounds.Bottom - bounds.Top)
                DllCall("DrawTextW", "ptr", dc, "ptr", text, "int", -1, "ptr", textRect, "uint", 0x8824)
                if (NumGet(lParam, 16, "uint") & 0x10) && !(SendMessage(0x129, 0, 0, controlHwnd) & 1)
                    DllCall("DrawFocusRect", "ptr", dc, "ptr", rect)
            }
        } finally DllCall("RestoreDC", "ptr", dc, "int", saved)
        return 1
    }

    SystemChanged(wParam, lParam, message, hwnd) {
        if hwnd = this.Panel.Hwnd {
            this.UpdateSystemColors()
            this.Invalidate()
        }
    }

    DpiChanged(wParam, lParam, message, hwnd) {
        if hwnd != this.Panel.Hwnd
            return
        this.ApplyDpi(wParam & 0xFFFF)
        rect := Desktop.Rect(lParam)
        DllCall("SetWindowPos", "ptr", hwnd, "ptr", 0, "int", rect.Left, "int", rect.Top,
            "int", rect.Right - rect.Left, "int", rect.Bottom - rect.Top, "uint", 0x14)
        client := Buffer(16)
        DllCall("GetClientRect", "ptr", hwnd, "ptr", client)
        this.App.LayoutPanel(NumGet(client, 8, "int"), NumGet(client, 12, "int"))
        this.Invalidate()
        return 0
    }

    MinimumSize(wParam, lParam, message, hwnd) {
        if hwnd != this.Panel.Hwnd
            return
        rect := Buffer(16, 0)
        NumPut("int", this.S(584), "int", this.S(166), rect, 8)
        DllCall("AdjustWindowRectExForDpi", "ptr", rect, "uint", WinGetStyle(hwnd),
            "int", false, "uint", WinGetExStyle(hwnd), "uint", this.Dpi)
        NumPut("int", NumGet(rect, 8, "int") - NumGet(rect, 0, "int"),
            "int", NumGet(rect, 12, "int") - NumGet(rect, 4, "int"), lParam, 24)
        return 0
    }

    Invalidate() {
        DllCall("RedrawWindow", "ptr", this.Panel.Hwnd, "ptr", 0, "ptr", 0, "uint", 0x185)
    }

    Rect(x, y, width, height) {
        rect := Buffer(16)
        NumPut("int", x, "int", y, "int", x + width, "int", y + height, rect)
        return rect
    }

    Fill(dc, rect, color) {
        brush := DllCall("CreateSolidBrush", "uint", this.Color(color), "ptr")
        DllCall("FillRect", "ptr", dc, "ptr", rect, "ptr", brush)
        DllCall("DeleteObject", "ptr", brush)
    }

    Gradient(dc, rect, top, bottom) {
        vertices := Buffer(32, 0), indices := Buffer(8, 0)
        for index, hex in [top, bottom] {
            offset := (index - 1) * 16, color := Integer("0x" hex)
            NumPut("int", NumGet(rect, index = 1 ? 0 : 8, "int"),
                "int", NumGet(rect, index = 1 ? 4 : 12, "int"), vertices, offset)
            NumPut("ushort", ((color >> 16) & 255) << 8, "ushort", ((color >> 8) & 255) << 8,
                "ushort", (color & 255) << 8, "ushort", 0, vertices, offset + 8)
        }
        NumPut("uint", 0, "uint", 1, indices)
        DllCall("msimg32\GradientFill", "ptr", dc, "ptr", vertices, "uint", 2,
            "ptr", indices, "uint", 1, "uint", 1)
    }

    Erase(wParam, lParam, message, hwnd) {
        if hwnd != this.Panel.Hwnd || this.HighContrast
            return
        rect := Buffer(16)
        DllCall("GetClientRect", "ptr", hwnd, "ptr", rect)
        width := NumGet(rect, 8, "int"), height := NumGet(rect, 12, "int")
        this.Gradient(wParam, rect, "2D2825", "2B2723")
        this.Gradient(wParam, this.Rect(0, 0, this.S(100), height), "342E2A", "2F2A26")
        this.Fill(wParam, this.Rect(this.S(99), 0, Max(1, this.S(1)), height), "4A3328")
        this.Fill(wParam, this.Rect(this.S(116), height - this.S(52), width - this.S(132), Max(1, this.S(1))), "4A3328")
        return 1
    }

    StaticColor(wParam, lParam, message, hwnd) {
        if hwnd != this.Panel.Hwnd || !this.Controls.Has(lParam)
            return
        kind := this.Controls[lParam].Kind
        color := this.HighContrast ? DllCall("GetSysColor", "int", 18, "uint")
            : this.Color(kind = "feedback" ? (this.App.FeedbackError ? "F0B6A8" : "D6D0C9") : "F2EFEB")
        DllCall("SetTextColor", "ptr", wParam, "uint", color)
        DllCall("SetBkMode", "ptr", wParam, "int", 1)
        return DllCall("GetStockObject", "int", 5, "ptr") ; NULL_BRUSH
    }

    Notify(wParam, lParam, message, hwnd) {
        if hwnd != this.Panel.Hwnd || !this.Controls.Has(NumGet(lParam, 0, "ptr"))
            return
        if NumGet(lParam, A_PtrSize * 2, "int") != -12 || this.HighContrast ; NM_CUSTOMDRAW
            return
        header := A_PtrSize * 3
        if NumGet(lParam, header, "uint") != 1 ; CDDS_PREPAINT
            return
        item := this.Controls[NumGet(lParam, 0, "ptr")]
        if item.Kind != "primary" && item.Kind != "secondary" && item.Kind != "nav"
            return
        dcOffset := A_PtrSize = 8 ? 32 : 16
        dc := NumGet(lParam, dcOffset, "ptr"), rectOffset := dcOffset + A_PtrSize
        state := NumGet(lParam, rectOffset + 16 + A_PtrSize, "uint")
        width := NumGet(lParam, rectOffset + 8, "int"), height := NumGet(lParam, rectOffset + 12, "int")
        this.DrawButton(dc, item, width, height, state)
        return 4 ; CDRF_SKIPDEFAULT
    }

    DrawButton(dc, item, width, height, state, label := unset) {
        control := item.Control, nav := item.Kind = "nav", primary := item.Kind = "primary"
        enabled := control.Enabled, pressed := state & 1, hot := state & 0x40
        selected := nav && control.Value
        saved := DllCall("SaveDC", "ptr", dc)
        try {
            rect := this.Rect(0, 0, width, height)
            if nav {
                top := selected ? "433B37" : (hot ? "443B34" : "38322E")
                bottom := selected ? "423B36" : (hot ? "443B34" : "39332F")
                this.Gradient(dc, rect, top, bottom)
                this.Fill(dc, this.Rect(0, height - this.S(1), width, Max(1, this.S(1))), "2C2622")
                if selected
                    this.Fill(dc, this.Rect(0, 0, this.S(5), height), "A1913D")
            } else {
                ; The native button may leave its themed backing in rounded
                ; corners; repaint that area before clipping our own fill.
                this.Fill(dc, rect, "2D2825")
                border := !enabled ? "625347" : (primary ? "D4A15E" : "8D6746")
                thickness := this.S(primary && enabled ? 2 : 1)
                outer := DllCall("CreateRoundRectRgn", "int", 0, "int", 0, "int", width + 1,
                    "int", height + 1, "int", this.S(8), "int", this.S(8), "ptr")
                DllCall("SelectClipRgn", "ptr", dc, "ptr", outer)
                this.Fill(dc, rect, border)
                inner := DllCall("CreateRoundRectRgn", "int", thickness, "int", thickness,
                    "int", width - thickness + 1, "int", height - thickness + 1,
                    "int", this.S(6), "int", this.S(6), "ptr")
                DllCall("SelectClipRgn", "ptr", dc, "ptr", inner)
                top := !enabled ? "302B27" : (primary ? (pressed ? "57150F" : (hot ? "842A20" : "732119"))
                    : (pressed ? "28221E" : (hot ? "40362D" : "342F2A")))
                bottom := !enabled ? top : (primary ? (pressed ? top : (hot ? "742119" : "651A14"))
                    : (pressed || hot ? top : "2F2926"))
                this.Gradient(dc, rect, top, bottom)
                DllCall("SelectClipRgn", "ptr", dc, "ptr", 0)
                DllCall("DeleteObject", "ptr", outer)
                DllCall("DeleteObject", "ptr", inner)
            }
            DllCall("SetBkMode", "ptr", dc, "int", 1)
            DllCall("SetTextColor", "ptr", dc, "uint", this.Color(enabled ? "F2EFEB" : "A99E94"))
            DllCall("SelectObject", "ptr", dc, "ptr", SendMessage(0x31, 0, 0, control.Hwnd))
            textRect := this.Rect(nav ? this.S(14) : 0, 0, width - (nav ? this.S(14) : 0), height)
            DllCall("DrawTextW", "ptr", dc, "str", IsSet(label) ? label : control.Text, "int", -1, "ptr", textRect,
                "uint", 0x824 | (nav ? 0 : 1)) ; single line, vertically centred, no prefix
            if enabled && (state & 0x10) && !(SendMessage(0x129, 0, 0, control.Hwnd) & 1) {
                focus := this.Rect(this.S(4), this.S(4), width - this.S(8), height - this.S(8))
                DllCall("SetTextColor", "ptr", dc, "uint", this.Color("BDA78B"))
                DllCall("DrawFocusRect", "ptr", dc, "ptr", focus)
            }
        } finally DllCall("RestoreDC", "ptr", dc, "int", saved)
    }

    Close() {
        for message, handler in this.Handlers
            OnMessage(message, handler, 0)
        for font in this.Fonts
            DllCall("DeleteObject", "ptr", font)
        this.Fonts := []
        for hwnd, item in this.Controls {
            if item.Kind = "nav"
                DllCall("comctl32\RemoveWindowSubclass", "ptr", hwnd, "ptr", this.NavCallback, "uptr", 1)
            if item.Kind = "combo"
                DllCall("comctl32\RemoveWindowSubclass", "ptr", hwnd, "ptr", this.ComboCallback, "uptr", 1)
        }
        CallbackFree(this.NavCallback)
        for hwnd in this.ComboLists
            DllCall("comctl32\RemoveWindowSubclass", "ptr", hwnd, "ptr", this.ComboCallback, "uptr", 1)
        CallbackFree(this.ComboCallback)
        DllCall("DeleteObject", "ptr", this.ComboBrush)
        DllCall("DeleteObject", "ptr", this.ComboBorderBrush)
    }
}

; Shared PrintWindow rendering for previews and panel design checks.
SavePanelCapture(panel, path) {
    rect := Buffer(16)
    DllCall("GetWindowRect", "ptr", panel.Hwnd, "ptr", rect)
    width := NumGet(rect, 8, "int") - NumGet(rect, 0, "int")
    height := NumGet(rect, 12, "int") - NumGet(rect, 4, "int")
    dc := DllCall("GetDC", "ptr", 0, "ptr")
    memory := DllCall("CreateCompatibleDC", "ptr", dc, "ptr")
    bitmap := DllCall("CreateCompatibleBitmap", "ptr", dc, "int", width, "int", height, "ptr")
    previous := DllCall("SelectObject", "ptr", memory, "ptr", bitmap, "ptr")
    module := DllCall("LoadLibraryW", "str", "gdiplus", "ptr")
    input := Buffer(24, 0), token := 0, image := 0, encoder := Buffer(16)
    try {
        DllCall("RedrawWindow", "ptr", panel.Hwnd, "ptr", 0, "ptr", 0, "uint", 0x185)
        if !DllCall("PrintWindow", "ptr", panel.Hwnd, "ptr", memory, "uint", 2)
            throw Error("PrintWindow could not render the test panel.")
        NumPut("uint", 1, input)
        if DllCall("gdiplus\GdiplusStartup", "ptr*", &token, "ptr", input, "ptr", 0)
            throw Error("GDI+ startup failed.")
        if DllCall("gdiplus\GdipCreateBitmapFromHBITMAP", "ptr", bitmap, "ptr", 0, "ptr*", &image)
            throw Error("Could not convert the test panel bitmap.")
        DllCall("ole32\CLSIDFromString", "wstr", "{557CF406-1A04-11D3-9A73-0000F81EF32E}", "ptr", encoder)
        if DllCall("gdiplus\GdipSaveImageToFile", "ptr", image, "wstr", path, "ptr", encoder, "ptr", 0)
            throw Error("Could not save the test panel PNG.")
    } finally {
        if image
            DllCall("gdiplus\GdipDisposeImage", "ptr", image)
        if token
            DllCall("gdiplus\GdiplusShutdown", "ptr", token)
        DllCall("FreeLibrary", "ptr", module)
        DllCall("SelectObject", "ptr", memory, "ptr", previous)
        DllCall("DeleteObject", "ptr", bitmap)
        DllCall("DeleteDC", "ptr", memory)
        DllCall("ReleaseDC", "ptr", 0, "ptr", dc)
    }
}


; The sandbox has no interactive foreground window. Keep real geometry/Z-order
; operations there, but explicitly skip activation. Production never uses this.
class TestDistributor extends Distributor {
    VerifyForeground := DllCall("GetForegroundWindow", "ptr") != 0
    DenyForeground := false

    BringForward(hwnd) {
        if this.DenyForeground
            return false
        confirmed := super.BringForward(hwnd)
        return this.VerifyForeground ? confirmed : true
    }
}

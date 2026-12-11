; Policy and session state, kept separate from the tray UI and Win32 geometry.
class Distributor {
    ; Physical pixels measured from the user's EVE clients at 100% display scale.
    ; Keep these explicit until a different setup demonstrates a need to change.
    static MinimumWidth := 1040
    static MinimumHeight := 739

    __New(profile, monitorNames, log := unset) {
        this.Profile := profile
        this.MonitorNames := monitorNames
        this.Records := Map()
        this.Jobs := Map()
        this.JobOrder := []
        this.NextSlot := 1
        this.ActiveSlot := 0
        this.Serial := 0
        this.LastScan := 0
        this.LogSink := IsSet(log) ? log : (message) => 0
        this.LastSummary := ""
        this.Hooks := []
        this.Callback := CallbackCreate(ObjBindMethod(this, "WindowEvent"), "", 7)
        for eventRange in [[0xA, 0xB], [0x8001, 0x8001]] {
            hook := DllCall("SetWinEventHook", "uint", eventRange[1], "uint", eventRange[2],
                "ptr", 0, "ptr", this.Callback, "uint", 0, "uint", 0, "uint", 0, "ptr")
            if !hook {
                this.Close()
                throw OSError(, , "Could not observe window lifecycle and manual moves.")
            }
            this.Hooks.Push(hook)
        }
    }

    Close() {
        for hook in this.Hooks
            DllCall("UnhookWinEvent", "ptr", hook)
        this.Hooks := []
        if this.Callback {
            CallbackFree(this.Callback)
            this.Callback := 0
        }
    }

    Log(message) {
        this.LogSink.Call(message)
    }

    WindowEvent(hook, event, hwnd, objectId, childId, threadId, eventTime) {
        if objectId != 0 || childId != 0 || !this.Records.Has(hwnd)
            return
        if event = 0x8001 { ; EVENT_OBJECT_DESTROY distinguishes recycled HWNDs.
            this.Log("Destroyed window " hwnd)
            if this.Jobs.Has(hwnd)
                this.Finish(this.Jobs[hwnd], "closed")
            this.Records.Delete(hwnd)
        } else if event = 0xA && this.Jobs.Has(hwnd) {
            ; A real user move/resize begins. Never fight that gesture.
            this.Finish(this.Jobs[hwnd], "released")
        }
    }

    Scan() {
        previousHidden := A_DetectHiddenWindows
        DetectHiddenWindows True
        try {
            for hwnd in WinGetList("ahk_exe " this.Profile.Executable) {
                try {
                    if !Desktop.IsGameWindow(hwnd, this.Profile)
                        continue
                    identity := Desktop.ProcessIdentity(WinGetPID(hwnd))
                    if this.Records.Has(hwnd) && this.Records[hwnd].Identity = identity
                        continue
                    this.Serial += 1
                    this.Records[hwnd] := {Hwnd: hwnd, Identity: identity,
                        Started: Integer(StrSplit(identity, ":")[2]),
                        Serial: this.Serial, Status: "unarranged", Slot: 0}
                    this.Log("Discovered window " hwnd " process " identity)
                } catch as err {
                    ; A client may disappear between any two window queries.
                    if DllCall("IsWindow", "ptr", hwnd)
                        this.Log("Inspection skipped " hwnd ": " err.Message)
                }
            }
            closed := []
            for hwnd, record in this.Records {
                if !DllCall("IsWindow", "ptr", hwnd)
                    closed.Push(hwnd)
            }
            for hwnd in closed {
                if this.Jobs.Has(hwnd)
                    this.Finish(this.Jobs[hwnd], "closed")
                this.Records.Delete(hwnd)
            }
        } finally DetectHiddenWindows previousHidden
        this.LastScan := A_TickCount
    }

    ResolveMonitors() {
        available := Map()
        for monitor in Desktop.Monitors()
            available[monitor.Name] := monitor.Work
        if this.MonitorNames.Length != 2 || this.MonitorNames[1] = this.MonitorNames[2]
            throw Error("Open Control Panel and choose two different displays using Monitors.")
        result := []
        for name in this.MonitorNames {
            if !available.Has(name)
                throw Error("Configured monitor " name " is unavailable. Review Monitor assignments.")
            result.Push(available[name])
        }
        return result
    }

    Arrange(all := false) {
        previousCritical := A_IsCritical
        Critical "On"
        try return this.PrepareArrangement(all)
        finally Critical previousCritical
    }

    PrepareArrangement(all) {
        if this.Jobs.Count
            throw Error("An arrangement is already running. Wait for it to finish or cancel it.")
        monitors := this.ResolveMonitors() ; validate before changing any state
        this.Scan()
        ordered := []
        for hwnd, record in this.Records {
            try {
                if !Desktop.IsGameWindow(hwnd, this.Profile)
                    continue
            } catch {
                continue
            }
            if !all && (record.Status = "arranged" || record.Status = "released")
                continue
            index := 1
            while index <= ordered.Length && (ordered[index].Started < record.Started
                || (ordered[index].Started = record.Started && ordered[index].Serial < record.Serial))
                index += 1
            ordered.InsertAt(index, record)
        }
        if !ordered.Length
            return 0
        if all
            this.NextSlot := 1
        this.Completed := 0, this.Failed := 0, this.Released := 0
        this.LastSummary := ""
        this.JobOrder := []
        this.BatchStartedAt := A_TickCount
        this.Log("Arrangement started; foreground=" DllCall("GetForegroundWindow", "ptr"))
        previousJob := 0
        for record in ordered {
            if all || !record.Slot {
                record.Slot := this.NextSlot
                this.NextSlot := Mod(this.NextSlot, 4) + 1
            }
            record.Status := "pending"
            monitorIndex := record.Slot <= 2 ? 1 : 2
            job := {Record: record, Work: monitors[monitorIndex],
                Deadline: 0, StartedAt: 0, Attempts: 0, NextTry: 0, StableSince: 0,
                Restored: false, Target: 0, LastError: "",
                Previous: previousJob}
            this.Jobs[record.Hwnd] := job
            this.JobOrder.Push(job)
            previousJob := job
            this.Log("Reserved slot " record.Slot " for " record.Hwnd)
        }
        return ordered.Length
    }

    Finish(job, status, detail := "") {
        hwnd := job.Record.Hwnd
        if !this.Jobs.Has(hwnd)
            return
        job.Record.Status := status
        this.Jobs.Delete(hwnd)
        switch status {
            case "arranged": this.Completed += 1
            case "released": this.Released += 1
            default: this.Failed += 1
        }
        this.Log(status " window " hwnd " slot " job.Record.Slot (detail = "" ? "" : ": " detail))
        if !this.Jobs.Count {
            this.ActiveSlot := 0
            this.JobOrder := []
            this.LastSummary := Format("{} arranged, {} released to you, {} unsuccessful.",
                this.Completed, this.Released, this.Failed)
            this.LogWindowOrder()
            this.Log("Batch completed in " (A_TickCount - this.BatchStartedAt) " ms; " this.LastSummary)
        }
    }

    LogWindowOrder() {
        ; Sample immediately at completion, before a later user click can change
        ; focus or stacking. Geometry success alone does not establish Z-order.
        order := ""
        for hwnd in WinGetList("ahk_exe " this.Profile.Executable) {
            if this.Records.Has(hwnd) {
                record := this.Records[hwnd]
                order .= (order = "" ? "" : ", ") hwnd ":slot" record.Slot ":" record.Status
            }
        }
        this.Log("Completion foreground=" DllCall("GetForegroundWindow", "ptr")
            . "; Z-order top-to-bottom=" order)
    }

    Cancel() {
        pending := this.JobOrder.Clone()
        for job in pending
            this.Finish(job, "released", "Arrangement cancelled")
    }

    BringForward(hwnd) {
        return Desktop.Raise(hwnd)
    }

    Tick() {
        if A_TickCount - this.LastScan >= 500
            this.Scan()
        pending := this.JobOrder.Clone()
        if pending.Length {
            try {
                monitors := this.ResolveMonitors()
                for job in pending {
                    current := monitors[job.Record.Slot <= 2 ? 1 : 2]
                    if !Desktop.Near(current, job.Work, 0)
                        throw Error("Monitor work area changed. Please arrange again.")
                }
            } catch as err {
                for job in pending
                    this.Finish(job, "failed", err.Message)
                return
            }
        }
        for job in pending {
            hwnd := job.Record.Hwnd
            if !this.Jobs.Has(hwnd)
                continue
            try {
                ; Apply the whole cycle in order, not just each individual stack.
                ; Granting foreground permission to another process revokes the
                ; previous grant, so concurrent async moves can also lose Z-order.
                if job.Previous && this.Jobs.Has(job.Previous.Record.Hwnd)
                    continue
                if !job.Deadline {
                    job.StartedAt := A_TickCount
                    job.Deadline := job.StartedAt + 6000
                }
                this.ActiveSlot := job.Record.Slot
                if A_TickCount >= job.Deadline {
                    this.Finish(job, "failed", job.LastError != "" ? job.LastError
                        : "Placement did not settle within six seconds.")
                    continue
                }
                ; Recheck the process identity before every external operation.
                if Desktop.ProcessIdentity(WinGetPID(hwnd)) != job.Record.Identity
                    throw Error("Window identity changed.")
                state := WinGetMinMax(hwnd)
                if job.Attempts && state != 0 {
                    this.Finish(job, "released", "Window was minimized or maximized.")
                    continue
                }
                if !job.Restored {
                    job.Restored := true
                    if state != 0 {
                        DllCall("ShowWindowAsync", "ptr", hwnd, "int", 4) ; SW_SHOWNOACTIVATE
                        job.NextTry := A_TickCount + 250
                        continue
                    }
                }
                if A_TickCount < job.NextTry
                    continue
                if !Desktop.IsGameWindow(hwnd, this.Profile)
                    continue
                job.Target := Desktop.Target(job.Work, job.Record.Slot,
                    {Width: Distributor.MinimumWidth, Height: Distributor.MinimumHeight})
                job.LastError := ""
                if job.Attempts && Desktop.Near(Desktop.Bounds(hwnd).Visible, job.Target) {
                    if !job.StableSince
                        job.StableSince := A_TickCount
                    if A_TickCount - job.StableSince >= 100 {
                        activationStarted := A_TickCount
                        if !this.BringForward(hwnd)
                            throw Error("Windows did not allow this client to become the foreground window. Click Arrange new to retry.")
                        this.Log("Foreground confirmed for window " hwnd
                            . "; activation-ms=" (A_TickCount - activationStarted)
                            . "; placement-ms=" (A_TickCount - job.StartedAt))
                        this.Finish(job, "arranged")
                    }
                    continue
                }
                job.StableSince := 0
                if job.Attempts >= 4
                    continue
                moveResult := Desktop.Move(hwnd, job.Target)
                before := moveResult.Before
                this.Log("Move window " hwnd "; foreground-permission=" moveResult.Permission
                    . "; permission-error=" moveResult.PermissionError
                    . "; behind=" moveResult.Anchor
                    . Format("; from=[{},{},{},{}]; target=[{},{},{},{}]; already-at-target={}",
                        before.Left, before.Top, before.Right, before.Bottom,
                        job.Target.Left, job.Target.Top, job.Target.Right, job.Target.Bottom,
                        Desktop.Near(before, job.Target)))
                job.Attempts += 1
                ; Check responsive clients sooner; readiness errors below retain
                ; their slower retry delay and the six-second active deadline.
                job.NextTry := A_TickCount + 50
            } catch as err {
                ; Readiness errors are retried within the same bounded deadline.
                job.LastError := err.Message
                job.NextTry := A_TickCount + 350
                if A_TickCount + 350 >= job.Deadline
                    this.Finish(job, "failed", err.Message)
            }
        }
    }
}

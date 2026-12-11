#Requires AutoHotkey v2.0
#SingleInstance Off
#Include ..\lib\Windows.ahk
#Include ..\lib\Distributor.ahk
#Include ..\lib\Settings.ahk
#Include ..\lib\App.ahk

passed := 0
try {
    root := A_ScriptDir "\..\.tools\settings-test-" DllCall("GetCurrentProcessId")
    legacy := root "\legacy"
    DirCreate legacy
    oldPath := legacy "\EveWindowDistributor.ini"
    IniWrite "monitor-one", oldPath, "Monitors", "First"
    IniWrite "monitor-two", oldPath, "Monitors", "Second"
    IniWrite "C:\Example\exefile.exe", oldPath, "Game", "Path"
    IniWrite "^!F9", oldPath, "Hotkeys", "ArrangeNew"
    original := FileRead(oldPath)
    migrated := AppSettings(root "\migrated", legacy)
    Assert(migrated.MigratedFrom = oldPath, "Legacy settings are migrated on first run")
    Assert(FileRead(oldPath) = original, "Migration preserves the legacy file")
    Assert(IniRead(migrated.Path, "Monitors", "First") = "monitor-one"
        && IniRead(migrated.Path, "Monitors", "Second") = "monitor-two", "Migration preserves monitor assignments")
    Assert(IniRead(migrated.Path, "Game", "Path") = "C:\Example\exefile.exe"
        && IniRead(migrated.Path, "Hotkeys", "ArrangeNew") = "^!F9", "Migration preserves game profile and shortcuts")
    Assert(migrated.DefaultAction = "all", "Missing preference defaults to Arrange all clients")
    migrated.SaveDefaultAction("all")
    IniWrite "changed-old-monitor", oldPath, "Monitors", "First"
    reloaded := AppSettings(root "\migrated", legacy)
    Assert(reloaded.DefaultAction = "all", "Default action survives restart")
    Assert(reloaded.MigratedFrom = "" && IniRead(reloaded.Path, "Monitors", "First") = "monitor-one",
        "Existing user settings are not overwritten by legacy settings")
    reloaded.SaveDefaultAction("new")
    Assert(AppSettings(root "\migrated", legacy).DefaultAction = "new", "Both action choices persist")
    IniWrite "new", oldPath, "Preferences", "DefaultAction"
    Assert(AppSettings(root "\explicit-legacy", legacy).DefaultAction = "new",
        "An explicitly saved legacy new preference survives migration")
    rejected := false
    try reloaded.SaveDefaultAction("unexpected")
    catch ValueError
        rejected := true
    Assert(rejected && reloaded.DefaultAction = "new", "Invalid actions are rejected without changing the preference")
    IniWrite "unexpected", reloaded.Path, "Preferences", "DefaultAction"
    Assert(AppSettings(root "\migrated", legacy).DefaultAction = "all", "Unknown stored action falls back to all clients")
    clean := AppSettings(root "\clean", root "\no-legacy")
    Assert(FileExist(clean.Path) && clean.DefaultAction = "all", "Clean startup creates settings with Arrange all")
    Assert(!clean.DiagnosticsEnabled, "Diagnostics is disabled when not explicitly enabled")
    IniWrite 1, clean.Path, "Diagnostics", "Enabled"
    Assert(AppSettings(clean.Directory, root "\no-legacy").DiagnosticsEnabled, "INI enables detailed diagnostics")
    IniWrite "unexpected", clean.Path, "Diagnostics", "Enabled"
    Assert(!AppSettings(clean.Directory, root "\no-legacy").DiagnosticsEnabled, "Invalid diagnostics value stays disabled")

    controller := ActionTestApp(clean)
    controller.BuildMenu()
    Assert(A_TrayMenu.ClickCount = 1 && A_TrayMenu.Default = "Arrange Clients", "Single-click tray action is configured")
    handle := A_TrayMenu.Handle
    Assert(DllCall("GetMenuItemCount", "ptr", handle) = 3, "Tray menu has exactly three entries")
    for index, expected in ["Arrange Clients", "Control Panel", "Exit"] {
        label := Buffer(256, 0)
        DllCall("GetMenuStringW", "ptr", handle, "uint", index - 1, "ptr", label, "int", 128, "uint", 0x400)
        Assert(StrGet(label) = expected, "Tray entry " index " has the required label")
    }
    controller.ArrangeDefault()
    Assert(controller.Actions.Length = 1 && controller.Actions[1], "Initial tray action routes to Arrange all")
    controller.DefaultAction := "new"
    controller.ArrangeDefault()
    Assert(controller.Actions.Length = 2 && !controller.Actions[2], "Saved new preference routes to Arrange new")
    controller.Engine.Jobs[1] := true
    controller.ArrangeDefault()
    Assert(controller.Actions.Length = 2, "Repeated tray clicks do not interrupt a running batch")
    FileAppend "PASS: " passed " settings and tray assertions.`n", "*"
} catch as err {
    FileAppend "FAIL: " err.Message "`n" err.Stack "`n", "**"
    ExitApp 1
}
ExitApp 0

Assert(condition, message) {
    global passed
    if !condition
        throw Error(message)
    passed += 1
}

class ActionTestApp extends DistributorApp {
    __New(settings) {
        this.Settings := settings
        this.DefaultAction := settings.DefaultAction
        this.Actions := []
        this.Engine := {Jobs: Map()}
    }

    Arrange(all) {
        this.Actions.Push(all)
    }
}

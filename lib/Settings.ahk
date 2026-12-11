class AppSettings {
    __New(directory := unset, legacyDirectory := unset) {
        this.Directory := IsSet(directory) ? directory : EnvGet("LOCALAPPDATA") "\Eve Window Arranger"
        this.Path := this.Directory "\settings.ini"
        this.MigratedFrom := ""
        DirCreate this.Directory
        legacyDirectory := IsSet(legacyDirectory) ? legacyDirectory : A_ScriptDir
        if !FileExist(this.Path) {
            for name in ["EveWindowArranger.ini", "EveWindowDistributor.ini"] {
                source := legacyDirectory "\" name
                if FileExist(source) {
                    FileCopy source, this.Path
                    this.MigratedFrom := source
                    break
                }
            }
        }
        action := IniRead(this.Path, "Preferences", "DefaultAction", "all")
        this.DefaultAction := action = "new" ? "new" : "all"
        this.DiagnosticsEnabled := IniRead(this.Path, "Diagnostics", "Enabled", "0") = "1"
        ; Also creates the INI on a clean first run; preserve all other settings.
        IniWrite this.DefaultAction, this.Path, "Preferences", "DefaultAction"
        IniWrite this.DiagnosticsEnabled ? 1 : 0, this.Path, "Diagnostics", "Enabled"
    }

    SaveDefaultAction(action) {
        if action != "new" && action != "all"
            throw ValueError("Choose Arrange new clients or Arrange all clients.")
        IniWrite action, this.Path, "Preferences", "DefaultAction"
        this.DefaultAction := action
    }
}

; Isolated real UI shared by screenshot previews and accessibility checks.
class PreviewApp extends DistributorApp {
    __New(directory) {
        this.Settings := AppSettings(directory, directory "\no-legacy")
        this.ConfigPath := this.Settings.Path
        this.DefaultAction := this.Settings.DefaultAction
        ; This preview never matches game windows or registers app shortcuts.
        this.Engine := Distributor({Executable: "ewa-preview-no-clients.exe", Class: "trinityWindow", Path: ""}, ["", ""])
        this.Panel := 0, this.Overlays := [], this.SettingsGui := 0
        this.InitializeTimers()
    }
    Log(message) {
    }
}



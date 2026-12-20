param([Parameter(Mandatory)][string]$Payload, [switch]$Smoke, [switch]$AllowDesktopFocus)
$ErrorActionPreference = 'Stop'
if (!$AllowDesktopFocus) {
    throw 'This test repeatedly activates Anchor Up. Get permission for exclusive desktop use before passing -AllowDesktopFocus.'
}
. "$PSScriptRoot/RunSupport.ps1"
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms
if (!('BaselineWindow' -as [type])) {
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class BaselineWindow {
 [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
 [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
}
'@
}
function Assert-Isolated {
    if ($app.HasExited -or (Get-Process exefile -ErrorAction SilentlyContinue)) {throw 'Requires an active test app and no EVE clients.'}
    $owner = 0
    [void][BaselineWindow]::GetWindowThreadProcessId($handle,[ref]$owner)
    if ($owner -ne $app.Id) { throw 'Lost the test window.' }
}
function Send-AppMessage([int]$Message, [int]$W, [int]$L) {
    Assert-Isolated
    if (![BaselineWindow]::PostMessage($handle,$Message,[IntPtr]$W,[IntPtr]$L)) {throw 'Window message failed'}
}
function Find-Control([string]$Id) {
    $condition = [System.Windows.Automation.PropertyCondition]::new([System.Windows.Automation.AutomationElement]::AutomationIdProperty,$Id)
    for ($i=0; $i -lt 30; $i++) {
        $item=$window.FindFirst([System.Windows.Automation.TreeScope]::Descendants,$condition)
        if ($item) {return $item}
        Start-Sleep -Milliseconds 100
    }
    throw "Missing $Id"
}
function Invoke-Control([string]$Id) {
    Assert-Isolated
    $item=Find-Control $Id
    $pattern=$null
    if ($item.TryGetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern,[ref]$pattern)) { $pattern.Invoke() }
    else { $item.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern).Toggle() }
    Start-Sleep -Milliseconds 350
}
function Set-PanelVisible([bool]$Show) {
    if ($Show) {
        # A fresh default tray click would arrange windows. Require the saved open action first.
        if ((Get-Content -Raw -LiteralPath $settings | ConvertFrom-Json).preferences.trayAction -ne 'OpenPanel') {throw 'Unsafe tray action'}
        Send-AppMessage 0x8001 1 0x202
    } else { Send-AppMessage 0x10 0 0 }
    for ($i=0; $i -lt 50; $i++) {
        Start-Sleep -Milliseconds 100
        if ([BaselineWindow]::IsWindowVisible($handle) -eq $Show) {return}
    }
    throw "Visibility did not change to $Show"
}
function Measure-State($Page,$Cycles,$Visible) {
    $seconds=if ($Smoke) {2} else {60}
    Write-Host "$Page cycles=$Cycles visible=$Visible"
    "Measuring $Page cycles=$Cycles visible=$Visible at $([DateTime]::UtcNow.ToString('o'))" |
        Add-Content -LiteralPath "$($run.Path)/progress.log"
    if (!$Smoke) {Start-Sleep -Seconds 30}
    $app.Refresh()
    $cpu=$app.TotalProcessorTime.TotalSeconds
    $timer=[Diagnostics.Stopwatch]::StartNew()
    for ($i=1; $i -le $seconds; $i++) {
        Start-Sleep -Milliseconds ([Math]::Max(1, [int]($i*1000-$timer.ElapsedMilliseconds)))
        Assert-Isolated
        if ([BaselineWindow]::IsWindowVisible($handle) -ne $Visible) {throw 'Visibility changed while measuring'}
        $app.Refresh()
        $now=$app.TotalProcessorTime.TotalSeconds
        $elapsed=$timer.Elapsed.TotalSeconds
        [pscustomobject]@{Page=$Page; Cycles=$Cycles; Visible=$Visible; Second=$i; WorkingSet=$app.WorkingSet64
            PrivateWorkingSet=$privateWs.RawValue; PrivateBytes=$app.PrivateMemorySize64
            CpuSeconds=$now-$cpu; Elapsed=$elapsed; Processors=[Environment]::ProcessorCount}
    }
}
$exe=(Resolve-Path -LiteralPath (Join-Path $Payload 'EveWindowArranger.Desktop.exe')).Path
$run=New-FoundationRun 'baseline'
$settings=Join-Path $run.Data 'settings.json'
$mutex=[Threading.Mutex]::new($false,$DesktopReservation)
$held=$false
$app=$null
$privateWs=$null
try {
    $held=Use-DesktopReservation $mutex 5000
    if (!$held -or (Get-Process exefile,EveWindowArranger.Desktop -ErrorAction SilentlyContinue)) {throw 'Requires a free desktop without Anchor Up or live EVE.'}
    Write-Host $run.Path
    $start=New-FoundationProcess $exe @('--data-root',$run.Data,'--local') $run
    $app=[Diagnostics.Process]::Start($start)
    for ($i=0; $i -lt 100; $i++) {
        Start-Sleep -Milliseconds 150
        $app.Refresh()
        if ($app.MainWindowHandle -and $app.MainWindowTitle -eq 'Anchor Up') {break}
    }
    $handle=$app.MainWindowHandle
    Assert-Isolated
    $window=[System.Windows.Automation.AutomationElement]::FromHandle($handle)
    $instance=([Diagnostics.PerformanceCounterCategory]::new('Process')).GetInstanceNames() | Where-Object {
        if ($_ -like 'EveWindowArrang*') {
            $counter=[Diagnostics.PerformanceCounter]::new('Process','ID Process',$_)
            try { $counter.RawValue -eq $app.Id } finally { $counter.Dispose() }
        }
    } | Select-Object -First 1
    if (!$instance) {throw 'Missing process counters'}
    $privateWs=[Diagnostics.PerformanceCounter]::new('Process','Working Set - Private',$instance)
    $null=$privateWs.RawValue
    $screens=[System.Windows.Forms.Screen]::AllScreens | ForEach-Object {$_.Bounds.ToString()}
    [pscustomobject]@{Version=(Get-Item $exe).VersionInfo.ProductVersion; OS=[Environment]::OSVersion.Version.ToString()
        AssemblyHash=(Get-FileHash (Join-Path $Payload 'EveWindowArranger.Desktop.dll')).Hash
        DetailedLogging=$false
        Screens=$screens; WindowDpi=[BaselineWindow]::GetDpiForWindow($handle); CPU=(Get-CimInstance Win32_Processor).Name
        RAM=(Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory; Smoke=[bool]$Smoke} |
        ConvertTo-Json | Set-Content "$($run.Path)/environment.json"
    Invoke-Control 'SettingsTab'
    foreach ($expected in 'ArrangeNew','OpenPanel') {
        # Saving preferences briefly disables the control, which can move focus.
        (Find-Control 'TrayChoice').SetFocus()
        Start-Sleep -Milliseconds 200
        Send-AppMessage 0x100 40 0
        Send-AppMessage 0x101 40 0
        for ($i=0;$i -lt 30;$i++) {
            Start-Sleep -Milliseconds 150
            if ((Test-Path $settings) -and (Get-Content $settings -Raw | ConvertFrom-Json).preferences.trayAction -eq $expected) {break}
        }
        if ($i -eq 30) {throw "Failed to select $expected"}
    }
    Invoke-Control 'ClientsTab'
    if ((Get-Content -LiteralPath $settings -Raw | ConvertFrom-Json).preferences.detailedLogging) {throw 'Expected logging off'}
    foreach ($page in 'Clients','Draft') {
        if ($page -eq 'Draft') {
            Invoke-Control 'WindowsTab'
            Invoke-Control 'EditMonitor1'
            # The count stepper only exists for tiled presets.
            (Find-Control 'EditorPreset').SetFocus()
            Start-Sleep -Milliseconds 150
            Send-AppMessage 0x100 40 0
            Send-AppMessage 0x101 40 0
            $null=Find-Control 'DirtyDraft'
        }
        foreach ($cycles in 0,20) {
            if ($cycles) {
                for ($j=0;$j -lt 20;$j++) {Set-PanelVisible $false; Set-PanelVisible $true}
            }
            foreach ($visible in $true,$false) {
                if (!$visible) {Set-PanelVisible $false}
                Measure-State $page $cycles $visible | Export-Csv "$($run.Path)/samples.csv" -Append -NoTypeInformation
                if (!$visible) {Set-PanelVisible $true}
                if ($page -eq 'Draft') {$null=Find-Control 'DirtyDraft'}
            }
        }
    }
} catch {
    "Failed at $([DateTime]::UtcNow.ToString('o')): $($_.Exception.Message) (line $($_.InvocationInfo.ScriptLineNumber))" |
        Add-Content -LiteralPath "$($run.Path)/progress.log"
    throw
} finally {
    if ($privateWs) {$privateWs.Dispose()}
    if ($app) {Stop-OwnedProcess $app; $app.Dispose()}
    if ($held) {$mutex.ReleaseMutex()}
    $mutex.Dispose()
}
& "$PSScriptRoot/ReadReleaseMeasurement.ps1" -RunPath $run.Path |
    Set-Content -LiteralPath (Join-Path $run.Path 'summary.json') -Encoding utf8
"Complete at $([DateTime]::UtcNow.ToString('o'))" | Add-Content -LiteralPath "$($run.Path)/progress.log"

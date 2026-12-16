# Opt-in helper for the MikeTheTech Virtual Display Driver on Grok Build Windows VMs.
# Apply: two 1920x1080 virtual displays (native fixtures need a 1240x880 work area).
# Restore: put the previous vdd_settings.xml back and return to one display.
# Not run by windows-setup.ps1.
# SETDISPLAYCOUNT 2 adds a second display at 1024x768; ChangeDisplaySettingsEx
# with CDS_RESET per device then sets 1920x1080. CDS_NORESET-then-apply returns -5.
# Verify with Win32 GetMonitorInfo (WinForms Screen.AllScreens stays stale).
param(
    [Parameter(Mandatory)]
    [ValidateSet('Apply', 'Restore')]
    [string]$Action
)
$ErrorActionPreference = 'Stop'

$VddDir = 'C:\VirtualDisplayDriver'
$SettingsPath = Join-Path $VddDir 'vdd_settings.xml'
$BackupPath = Join-Path $VddDir 'vdd_settings.xml.anchor-up-backup'
$PipeName = 'MTTVirtualDisplayPipe'
$ElevatedLog = Join-Path $env:TEMP 'anchor-up-vdd-elevated.log'
$ElevatedScript = Join-Path $env:TEMP 'anchor-up-vdd-elevated.ps1'
$WorkXmlPath = Join-Path $env:TEMP 'anchor-up-vdd-work.xml'
$TargetWidth = 1920
$TargetHeight = 1080
$RestoreWidth = 1024
$RestoreHeight = 768

if (-not ('MonitorQuery' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public static class MonitorQuery {
    public const int SM_CMONITORS = 80;
    public const int ENUM_CURRENT_SETTINGS = -1;
    public const uint DISPLAY_DEVICE_ATTACHED_TO_DESKTOP = 0x00000001;
    public const uint DISPLAY_DEVICE_PRIMARY_DEVICE = 0x00000004;
    public const uint CDS_UPDATEREGISTRY = 0x00000001;
    public const uint CDS_RESET = 0x40000000;
    public const int DM_POSITION = 0x00000020;
    public const int DM_BITSPERPEL = 0x00040000;
    public const int DM_PELSWIDTH = 0x00080000;
    public const int DM_PELSHEIGHT = 0x00100000;
    public const int DM_DISPLAYFREQUENCY = 0x00400000;
    public const int DISP_CHANGE_SUCCESSFUL = 0;

    public delegate bool EnumProc(IntPtr hMonitor, IntPtr hdcMonitor, IntPtr lprcMonitor, IntPtr dwData);

    [DllImport("user32.dll")] public static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, EnumProc lpfn, IntPtr dwData);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int nIndex);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX lpmi);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern bool EnumDisplayDevices(string lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern bool EnumDisplaySettings(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern int ChangeDisplaySettingsEx(string lpszDeviceName, ref DEVMODE lpDevMode, IntPtr hwnd, uint dwflags, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    public struct MONITORINFOEX {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szDevice;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    public struct DISPLAY_DEVICE {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceString;
        public uint StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceKey;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    public struct DEVMODE {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmDeviceName;
        public short dmSpecVersion;
        public short dmDriverVersion;
        public short dmSize;
        public short dmDriverExtra;
        public int dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public int dmDisplayOrientation;
        public int dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel;
        public int dmPelsWidth;
        public int dmPelsHeight;
        public int dmDisplayFlags;
        public int dmDisplayFrequency;
        public int dmICMMethod;
        public int dmICMIntent;
        public int dmMediaType;
        public int dmDitherType;
        public int dmReserved1;
        public int dmReserved2;
        public int dmPanningWidth;
        public int dmPanningHeight;
    }

    public static List<string> ListDisplays() {
        var list = new List<string>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (hMonitor, hdc, lprc, data) => {
            MONITORINFOEX info = new MONITORINFOEX();
            info.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
            if (GetMonitorInfo(hMonitor, ref info)) {
                int width = info.rcMonitor.Right - info.rcMonitor.Left;
                int height = info.rcMonitor.Bottom - info.rcMonitor.Top;
                int workW = info.rcWork.Right - info.rcWork.Left;
                int workH = info.rcWork.Bottom - info.rcWork.Top;
                bool primary = (info.dwFlags & 1) != 0;
                list.Add(string.Format("{0} {1}x{2} at {3},{4} work={5}x{6} primary={7}",
                    info.szDevice, width, height, info.rcMonitor.Left, info.rcMonitor.Top, workW, workH, primary));
            }
            return true;
        }, IntPtr.Zero);
        return list;
    }

    public class ActiveDisplay {
        public string Device;
        public bool Primary;
        public int Left;
    }

    public static List<ActiveDisplay> ListActiveDisplays() {
        var list = new List<ActiveDisplay>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (hMonitor, hdc, lprc, data) => {
            MONITORINFOEX info = new MONITORINFOEX();
            info.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
            if (GetMonitorInfo(hMonitor, ref info)) {
                list.Add(new ActiveDisplay {
                    Device = info.szDevice,
                    Primary = (info.dwFlags & 1) != 0,
                    Left = info.rcMonitor.Left
                });
            }
            return true;
        }, IntPtr.Zero);
        list.Sort((a, b) => {
            int pa = a.Primary ? 0 : 1;
            int pb = b.Primary ? 0 : 1;
            int c = pa.CompareTo(pb);
            return c != 0 ? c : a.Left.CompareTo(b.Left);
        });
        return list;
    }

    public static List<string> SetAttachedDisplayModes(int width, int height) {
        var attached = ListActiveDisplays();
        if (attached.Count == 0) {
            throw new InvalidOperationException("GetMonitorInfo returned no active displays.");
        }
        var results = new List<string>();
        int x = 0;
        foreach (ActiveDisplay display in attached) {
            DEVMODE mode = new DEVMODE();
            mode.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
            if (!EnumDisplaySettings(display.Device, ENUM_CURRENT_SETTINGS, ref mode)) {
                throw new InvalidOperationException("EnumDisplaySettings failed for " + display.Device);
            }
            mode.dmPelsWidth = width;
            mode.dmPelsHeight = height;
            mode.dmPositionX = x;
            mode.dmPositionY = 0;
            if (mode.dmBitsPerPel < 32) { mode.dmBitsPerPel = 32; }
            if (mode.dmDisplayFrequency < 1) { mode.dmDisplayFrequency = 60; }
            mode.dmFields = DM_PELSWIDTH | DM_PELSHEIGHT | DM_BITSPERPEL | DM_DISPLAYFREQUENCY | DM_POSITION;
            int code = ChangeDisplaySettingsEx(display.Device, ref mode, IntPtr.Zero, CDS_RESET, IntPtr.Zero);
            results.Add(string.Format("{0} {1}x{2} at {3},0 CDS_RESET={4}", display.Device, width, height, x, code));
            if (code != DISP_CHANGE_SUCCESSFUL) {
                throw new InvalidOperationException("ChangeDisplaySettingsEx CDS_RESET failed for " + display.Device + " with " + code);
            }
            x += width;
        }
        return results;
    }
}
'@
}

function Get-MonitorReport {
    $displays = [MonitorQuery]::ListDisplays()
    [pscustomobject]@{
        Count = [MonitorQuery]::GetSystemMetrics(80)
        Displays = @($displays)
    }
}

function Write-MonitorReport([string]$Label, $Report) {
    Write-Host ("{0}: {1} monitor(s) (GetMonitorInfo)" -f $Label, $Report.Count)
    $Report.Displays | ForEach-Object { Write-Host "  $_" }
    Write-Host ("MonitorCount={0}" -f $Report.Count)
}

function Invoke-Elevated {
    param([Parameter(Mandatory)][string]$Body)
    $wrapped = @"
`$ErrorActionPreference = 'Stop'
try {
$Body
    'OK' | Set-Content -LiteralPath '$ElevatedLog'
    exit 0
} catch {
    `$_ | Out-String | Set-Content -LiteralPath '$ElevatedLog'
    exit 1
}
"@
    [IO.File]::WriteAllText($ElevatedScript, $wrapped)
    if (Test-Path -LiteralPath $ElevatedLog) { Remove-Item -LiteralPath $ElevatedLog -Force }
    $p = Start-Process -FilePath (Join-Path $PSHOME 'powershell.exe') -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $ElevatedScript) -Verb RunAs -Wait -PassThru
    $logText = if (Test-Path -LiteralPath $ElevatedLog) { Get-Content -LiteralPath $ElevatedLog -Raw } else { '(no elevated log)' }
    if ($p.ExitCode -ne 0) {
        throw "Elevated VDD step failed ($($p.ExitCode)): $logText"
    }
}

function Send-DisplayCount([int]$Count) {
    $pipe = New-Object System.IO.Pipes.NamedPipeClientStream('.', $PipeName, [IO.Pipes.PipeDirection]::InOut)
    try {
        $pipe.Connect(10000)
        try { $pipe.ReadMode = [IO.Pipes.PipeTransmissionMode]::Message } catch { }
        $bytes = [Text.Encoding]::Unicode.GetBytes("SETDISPLAYCOUNT $Count")
        $pipe.Write($bytes, 0, $bytes.Length)
        $pipe.Flush()
        $buffer = New-Object byte[] 1024
        try {
            while ($pipe.Read($buffer, 0, $buffer.Length) -gt 0) { }
        } catch { }
    } finally {
        $pipe.Dispose()
    }
    Start-Sleep -Seconds 8
}

function Write-DualProfileXml([string]$SourcePath, [string]$DestinationPath) {
    if (-not (Test-Path -LiteralPath $SourcePath -PathType Leaf)) {
        throw "VDD settings not found: $SourcePath"
    }
    [xml]$doc = Get-Content -LiteralPath $SourcePath
    $countNode = $doc.SelectSingleNode('//count')
    if (-not $countNode) { throw 'vdd_settings.xml has no <count> element.' }
    $countNode.InnerText = '2'
    $doc.Save($DestinationPath)
}

function Invoke-Takeown {
    param([switch]$BackupIfMissing)
    Invoke-Elevated @"
    takeown /f '$VddDir' /r /d Y | Out-Null
    icacls '$VddDir' /grant '${env:USERNAME}:(OI)(CI)F' /T | Out-Null
    if ('$BackupIfMissing' -eq 'True' -and (Test-Path -LiteralPath '$SettingsPath') -and -not (Test-Path -LiteralPath '$BackupPath')) {
        Copy-Item -LiteralPath '$SettingsPath' -Destination '$BackupPath' -Force
    }
"@
}

function Invoke-TakeownAndCopy([string]$SourcePath, [string]$DestinationPath) {
    Invoke-Elevated @"
    takeown /f '$VddDir' /r /d Y | Out-Null
    icacls '$VddDir' /grant '${env:USERNAME}:(OI)(CI)F' /T | Out-Null
    Copy-Item -LiteralPath '$SourcePath' -Destination '$DestinationPath' -Force
"@
}

function Assert-Dual1080($Report) {
    if ($Report.Count -ne 2) {
        throw "Expected 2 monitors after Apply; GetMonitorInfo count=$($Report.Count)"
    }
    foreach ($line in $Report.Displays) {
        if ($line -notmatch '1920x1080') {
            throw "Expected 1920x1080 on each display; GetMonitorInfo: $line"
        }
        if ($line -match 'work=(\d+)x(\d+)') {
            $workW = [int]$Matches[1]
            $workH = [int]$Matches[2]
            if ($workW -lt 1240 -or $workH -lt 880) {
                throw "Work area $workW x $workH is smaller than the 1240x880 native-fixture minimum: $line"
            }
        }
    }
}

if (-not (Test-Path -LiteralPath $VddDir)) {
    throw "Virtual Display Driver folder not found: $VddDir"
}

$before = Get-MonitorReport
Write-MonitorReport 'Before' $before

if ($Action -eq 'Apply') {
    Invoke-Takeown -BackupIfMissing
    $source = if (Test-Path -LiteralPath $BackupPath) { $BackupPath } else { $SettingsPath }
    Write-DualProfileXml -SourcePath $source -DestinationPath $WorkXmlPath
    Invoke-TakeownAndCopy -SourcePath $WorkXmlPath -DestinationPath $SettingsPath
    Send-DisplayCount 2
    $modeLines = [MonitorQuery]::SetAttachedDisplayModes($TargetWidth, $TargetHeight)
    $modeLines | ForEach-Object { Write-Host "  $_" }
    Start-Sleep -Seconds 2
} else {
    if (-not (Test-Path -LiteralPath $BackupPath)) {
        throw "No backup at $BackupPath; nothing to restore."
    }
    Invoke-TakeownAndCopy -SourcePath $BackupPath -DestinationPath $SettingsPath
    Send-DisplayCount 1
    $modeLines = [MonitorQuery]::SetAttachedDisplayModes($RestoreWidth, $RestoreHeight)
    $modeLines | ForEach-Object { Write-Host "  $_" }
    Start-Sleep -Seconds 2
}

$after = Get-MonitorReport
Write-MonitorReport "After $Action" $after
if ($Action -eq 'Apply') { Assert-Dual1080 $after }
exit 0

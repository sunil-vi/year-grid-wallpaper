$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$exePath   = Join-Path $scriptDir "YearGridWidget.exe"
if (-not (Test-Path -LiteralPath $exePath)) {
    & (Join-Path $scriptDir "build.ps1")
}

# Remove old PowerShell watcher shortcut/process if present
$startup = [Environment]::GetFolderPath("Startup")
$oldLnk  = Join-Path $startup "YearGridWallpaper.lnk"
if (Test-Path -LiteralPath $oldLnk) {
    Remove-Item -LiteralPath $oldLnk -Force
    Write-Output "Removed legacy PowerShell watcher shortcut."
}

$oldProcs = Get-CimInstance Win32_Process -Filter "Name = 'powershell.exe'" -ErrorAction SilentlyContinue |
    Where-Object { $_.ProcessId -ne $PID -and $_.CommandLine -like "*Watch-YearGrid.ps1*" }
foreach ($p in $oldProcs) {
    Stop-Process -Id $p.ProcessId -Force -ErrorAction SilentlyContinue
}

# If Windows wallpaper still points to a legacy output PNG from Watch-YearGrid.ps1,
# reset it to solid #0d1117 so login doesn't flash stale all-green squares before the widget attaches
$currentWallPaper = (Get-ItemProperty -Path "HKCU:\Control Panel\Desktop" -Name "WallPaper" -ErrorAction SilentlyContinue).WallPaper
$legacyOutputPrefix = (Join-Path $scriptDir "output\year-grid-").ToLowerInvariant()
if (-not [string]::IsNullOrWhiteSpace($currentWallPaper) -and $currentWallPaper.ToLowerInvariant().StartsWith($legacyOutputPrefix)) {
    Set-ItemProperty -Path "HKCU:\Control Panel\Colors" -Name "Background" -Value "13 17 23" -ErrorAction SilentlyContinue
    if (Test-Path -LiteralPath "HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Wallpapers") {
        Set-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Wallpapers" -Name "BackgroundType" -Value 1 -Type DWord -ErrorAction SilentlyContinue
    }
    if (-not ("YearGridWallpaperReset" -as [type])) {
        Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class YearGridWallpaperReset {
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SetSysColors(int cElements, int[] lpaElements, int[] lpaRgbValues);
}
"@
    }
    [void][YearGridWallpaperReset]::SystemParametersInfo(0x0014, 0, "", 0x03)
    [void][YearGridWallpaperReset]::SetSysColors(1, [int[]]@(1), [int[]]@(0x0017110D)) # COLOR_DESKTOP = #0d1117 (BGR)
    Write-Output "Cleared legacy static wallpaper ($currentWallPaper) -> solid #0d1117."
}

# Stop any prior widget instance
Get-Process -Name "YearGridWidget" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

# Create Startup shortcut pointing directly to YearGridWidget.exe (no PowerShell, no VBScript)
$lnkPath = Join-Path $startup "YearGridWidget.lnk"
$wsh = New-Object -ComObject WScript.Shell
$shortcut = $wsh.CreateShortcut($lnkPath)
$shortcut.TargetPath = $exePath
$shortcut.WorkingDirectory = $scriptDir
$shortcut.Description = "GitHub-style Year Grid live desktop widget"
$shortcut.Save()

# Also register a per-user Scheduled Task (auto-starts cleanly on logon & allows detached /run)
$taskName = "YearGridWidget"
$action   = New-ScheduledTaskAction -Execute $exePath -WorkingDirectory $scriptDir
$trigger  = New-ScheduledTaskTrigger -AtLogOn -User $env:USERNAME
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Seconds 0) -RestartCount 3 -RestartInterval (New-TimeSpan -Minutes 1) -MultipleInstances IgnoreNew -Priority 4
try {
    Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Settings $settings -Force | Out-Null
    # Prefer Task Scheduler over duplicate Startup shortcut if registration succeeded
    if (Test-Path -LiteralPath $lnkPath) { Remove-Item -LiteralPath $lnkPath -Force }
    Start-ScheduledTask -TaskName $taskName
    Write-Output "Registered & started Scheduled Task '$taskName'."
} catch {
    Write-Output "Scheduled Task unavailable ($($_.Exception.Message)); using Startup shortcut instead."
    Start-Process -FilePath $exePath -WorkingDirectory $scriptDir
    Write-Output "Auto-start shortcut installed: $lnkPath"
}

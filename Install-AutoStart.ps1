$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$vbsPath   = Join-Path $scriptDir "Start-Silent.vbs"
$startup   = [Environment]::GetFolderPath("Startup")
$lnkPath   = Join-Path $startup "YearGridWallpaper.lnk"

# Create Startup shortcut so the wallpaper resumes automatically on logon
$wsh = New-Object -ComObject WScript.Shell
$shortcut = $wsh.CreateShortcut($lnkPath)
$shortcut.TargetPath = "$env:SystemRoot\System32\wscript.exe"
$shortcut.Arguments = """$vbsPath"""
$shortcut.WorkingDirectory = $scriptDir
$shortcut.Description = "GitHub-style Year Grid live desktop wallpaper (low-power)"
$shortcut.Save()

# Stop any prior instance so the optimized version takes over cleanly
$existing = Get-CimInstance Win32_Process -Filter "Name = 'powershell.exe'" -ErrorAction SilentlyContinue |
    Where-Object { $_.ProcessId -ne $PID -and $_.CommandLine -like "*Watch-YearGrid.ps1*" }

foreach ($proc in $existing) {
    Stop-Process -Id $proc.ProcessId -Force -ErrorAction SilentlyContinue
}
if ($existing) {
    Start-Sleep -Milliseconds 400
}

Start-Process -FilePath "$env:SystemRoot\System32\wscript.exe" -ArgumentList """$vbsPath""" -WorkingDirectory $scriptDir
Write-Output "Started optimized background watcher."
Write-Output "Auto-start installed: $lnkPath"

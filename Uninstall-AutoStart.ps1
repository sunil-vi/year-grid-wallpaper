$ErrorActionPreference = "Stop"

$startup = [Environment]::GetFolderPath("Startup")
$lnkPath = Join-Path $startup "YearGridWallpaper.lnk"

if (Test-Path -LiteralPath $lnkPath) {
    Remove-Item -LiteralPath $lnkPath -Force
    Write-Output "Removed auto-start shortcut: $lnkPath"
} else {
    Write-Output "Auto-start shortcut not found."
}

$procs = Get-CimInstance Win32_Process -Filter "Name = 'powershell.exe'" -ErrorAction SilentlyContinue |
    Where-Object { $_.ProcessId -ne $PID -and $_.CommandLine -like "*Watch-YearGrid.ps1*" }

foreach ($p in $procs) {
    Stop-Process -Id $p.ProcessId -Force -ErrorAction SilentlyContinue
    Write-Output "Stopped watcher process (PID $($p.ProcessId))."
}

if (-not $procs) {
    Write-Output "No running watcher process found."
}

$ErrorActionPreference = "Stop"

$taskName = "YearGridWidget"
try {
    if (Get-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue) {
        Stop-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue
        Unregister-ScheduledTask -TaskName $taskName -Confirm:$false
        Write-Output "Removed Scheduled Task '$taskName'."
    }
} catch {}

$startup = [Environment]::GetFolderPath("Startup")
foreach ($name in @("YearGridWidget.lnk", "YearGridWallpaper.lnk")) {
    $lnk = Join-Path $startup $name
    if (Test-Path -LiteralPath $lnk) {
        Remove-Item -LiteralPath $lnk -Force
        Write-Output "Removed Startup shortcut: $lnk"
    }
}

Get-Process -Name "YearGridWidget" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

$oldProcs = Get-CimInstance Win32_Process -Filter "Name = 'powershell.exe'" -ErrorAction SilentlyContinue |
    Where-Object { $_.ProcessId -ne $PID -and $_.CommandLine -like "*Watch-YearGrid.ps1*" }
foreach ($p in $oldProcs) {
    Stop-Process -Id $p.ProcessId -Force -ErrorAction SilentlyContinue
}

Write-Output "YearGridWidget stopped and auto-start removed."

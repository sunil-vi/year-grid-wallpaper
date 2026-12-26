param(
    [switch]$VerboseLog
)

$ErrorActionPreference = "Continue"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$generator = Join-Path $scriptDir "Generate-YearGrid.ps1"
$outputDir = Join-Path $scriptDir "output"
if (-not (Test-Path -LiteralPath $outputDir)) {
    New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
}
$logPath = Join-Path $outputDir "watcher.log"

# Single-instance guard
$createdNew = $false
$mutex = New-Object System.Threading.Mutex($true, "Local\YearGridWallpaperWatcher", [ref]$createdNew)
if (-not $createdNew) {
    exit 0
}

function Write-Log([string]$msg) {
    $stamp = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")
    Add-Content -LiteralPath $logPath -Value "[$stamp] $msg" -ErrorAction SilentlyContinue
    if ((Test-Path -LiteralPath $logPath) -and ((Get-Item -LiteralPath $logPath).Length -gt 32768)) {
        $tail = Get-Content -LiteralPath $logPath -Tail 50 -ErrorAction SilentlyContinue
        Set-Content -LiteralPath $logPath -Value $tail -ErrorAction SilentlyContinue
    }
}

$renderer = $null
try {
    # Dot-source once: compiles Win32 interop once, loads no WinForms, reuses cached base layer
    . $generator -AsLibrary
    Optimize-YearGridProcess

    $renderer = New-YearGridRenderer -BaseDir $scriptDir
    Write-Log "Watcher started (PID $PID, EcoQoS/Idle)"

    $lastRenderedDate = ""
    $lastRenderedMinute = ""
    $wasSkipped = $false

    while ($true) {
        $now = Get-Date
        $intervalMin = Get-YearGridIntervalMinutes
        $minuteBucket = "{0:yyyy-MM-dd HH}:{1:D2}" -f $now, ([int][Math]::Floor($now.Minute / $intervalMin) * $intervalMin)

        try {
            $visible = Get-YearGridShouldUpdate
            if (-not $visible) {
                if (-not $wasSkipped -and $VerboseLog) {
                    Write-Log "Paused (desktop locked/fullscreen)"
                }
                $wasSkipped = $true
            } elseif ($wasSkipped -or $minuteBucket -ne $lastRenderedMinute) {
                $out = Invoke-YearGridRender -Renderer $renderer -Now $now
                $todayKey = $now.ToString("yyyy-MM-dd")
                if ($todayKey -ne $lastRenderedDate) {
                    Write-Log "Daily render: $out"
                    $lastRenderedDate = $todayKey
                } elseif ($VerboseLog) {
                    Write-Log "Updated: $out"
                }
                $lastRenderedMinute = $minuteBucket
                $wasSkipped = $false
                # Reclaim unused CLR working set right after rendering
                Invoke-YearGridTrimMemory
            }
        } catch {
            Write-Log "ERROR: $($_.Exception.Message)"
        }

        # Sleep precisely until 0.4s past the next tick boundary (zero polling)
        $now = Get-Date
        if ($wasSkipped) {
            # While locked/fullscreen, only re-check once per minute aligned cleanly
            $nextTick = $now.AddMinutes(1)
            $target = [DateTime]::new($nextTick.Year, $nextTick.Month, $nextTick.Day, $nextTick.Hour, $nextTick.Minute, 0, 500)
        } else {
            $step = [Math]::Max(1, $intervalMin)
            $nextMin = ([int][Math]::Floor($now.Minute / $step) + 1) * $step
            $baseHour = [DateTime]::new($now.Year, $now.Month, $now.Day, $now.Hour, 0, 0, 400)
            $target = $baseHour.AddMinutes($nextMin)
        }
        $sleepMs = [int][Math]::Ceiling(($target - $now).TotalMilliseconds)
        if ($sleepMs -lt 500) { $sleepMs = 1000 }
        Start-Sleep -Milliseconds $sleepMs
    }
} finally {
    Dispose-YearGridRenderer $renderer
    $mutex.ReleaseMutex() | Out-Null
    $mutex.Dispose()
}

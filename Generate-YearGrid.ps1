param(
    [string]$OutputPath = "",
    [string]$SimulateDate = "",
    [int]$Width = 0,
    [int]$Height = 0,
    [switch]$NoSetWallpaper,
    [switch]$AsLibrary
)

$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Drawing

function Initialize-YearGridNative {
    if ("YearGrid.Native" -as [type]) { return }
    Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;

namespace YearGrid {
    public static class Native {
        [StructLayout(LayoutKind.Sequential)]
        public struct PROCESS_POWER_THROTTLING_STATE {
            public uint Version;
            public uint ControlMask;
            public uint StateMask;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEM_POWER_STATUS {
            public byte ACLineStatus;
            public byte BatteryFlag;
            public byte BatteryLifePercent;
            public byte SystemStatusFlag;
            public uint BatteryLifeTime;
            public uint BatteryFullLifeTime;
        }

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int nIndex);

        [DllImport("gdi32.dll")]
        public static extern int GetDeviceCaps(IntPtr hdc, int nIndex);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr OpenInputDesktop(uint dwFlags, bool fInherit, uint dwDesiredAccess);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool CloseDesktop(IntPtr hDesktop);

        [DllImport("shell32.dll")]
        public static extern int SHQueryUserNotificationState(out int pquns);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS lpSystemPowerStatus);

        [DllImport("kernel32.dll")]
        public static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool K32EmptyWorkingSet(IntPtr hProcess);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool SetProcessInformation(
            IntPtr hProcess,
            int ProcessInformationClass,
            ref PROCESS_POWER_THROTTLING_STATE ProcessInformation,
            int ProcessInformationSize);

        public static bool EnableEcoQoS() {
            try {
                var state = new PROCESS_POWER_THROTTLING_STATE {
                    Version = 1,
                    ControlMask = 1, // PROCESS_POWER_THROTTLING_EXECUTION_SPEED
                    StateMask = 1    // Enable EcoQoS / Efficiency Mode
                };
                return SetProcessInformation(
                    GetCurrentProcess(),
                    4, // ProcessPowerThrottling
                    ref state,
                    Marshal.SizeOf(typeof(PROCESS_POWER_THROTTLING_STATE)));
            } catch {
                return false;
            }
        }

        public static bool IsDesktopVisible() {
            // Check lock screen / UAC / screensaver desktop
            IntPtr desk = OpenInputDesktop(0, false, 0x0001);
            if (desk == IntPtr.Zero) return false;
            CloseDesktop(desk);

            // Check fullscreen / busy / presentation state
            int state;
            if (SHQueryUserNotificationState(out state) == 0) {
                // 5 = QUNS_ACCEPTS_NOTIFICATIONS, 6 = QUNS_QUIET_TIME (Do Not Disturb)
                return state == 5 || state == 6;
            }
            return true;
        }
    }
}
"@
}

function Optimize-YearGridProcess {
    Initialize-YearGridNative
    try {
        [System.Diagnostics.Process]::GetCurrentProcess().PriorityClass = [System.Diagnostics.ProcessPriorityClass]::Idle
    } catch {}
    [void][YearGrid.Native]::EnableEcoQoS()
}

function Invoke-YearGridTrimMemory {
    [System.GC]::Collect(2, [System.GCCollectionMode]::Optimized, $false)
    [System.GC]::WaitForPendingFinalizers()
    try {
        [void][YearGrid.Native]::K32EmptyWorkingSet([YearGrid.Native]::GetCurrentProcess())
    } catch {}
}

function Get-YearGridShouldUpdate {
    Initialize-YearGridNative
    return [YearGrid.Native]::IsDesktopVisible()
}

function Get-YearGridIntervalMinutes {
    Initialize-YearGridNative
    $sps = New-Object YearGrid.Native+SYSTEM_POWER_STATUS
    if ([YearGrid.Native]::GetSystemPowerStatus([ref]$sps)) {
        # Battery Saver ON (SystemStatusFlag == 1) or discharging below 20%
        if ($sps.SystemStatusFlag -eq 1) { return 5 }
        if ($sps.ACLineStatus -eq 0 -and $sps.BatteryLifePercent -lt 20 -and $sps.BatteryLifePercent -ne 255) { return 5 }
    }
    return 1
}

function Get-YearGridPhysicalSize {
    Initialize-YearGridNative
    [void][YearGrid.Native]::SetProcessDPIAware()
    $hdc = [YearGrid.Native]::GetDC([IntPtr]::Zero)
    if ($hdc -ne [IntPtr]::Zero) {
        try {
            $physW = [YearGrid.Native]::GetDeviceCaps($hdc, 118) # DESKTOPHORZRES
            $physH = [YearGrid.Native]::GetDeviceCaps($hdc, 117) # DESKTOPVERTRES
            if ($physW -gt 0 -and $physH -gt 0) {
                return @{ Width = $physW; Height = $physH }
            }
        } finally {
            [void][YearGrid.Native]::ReleaseDC([IntPtr]::Zero, $hdc)
        }
    }
    return @{
        Width  = [Math]::Max(800, [YearGrid.Native]::GetSystemMetrics(0))
        Height = [Math]::Max(600, [YearGrid.Native]::GetSystemMetrics(1))
    }
}

function New-YearGridColor([string]$hex, [int]$alpha = 255) {
    $c = [System.Drawing.ColorTranslator]::FromHtml($hex)
    return [System.Drawing.Color]::FromArgb($alpha, $c.R, $c.G, $c.B)
}

function New-YearGridRoundedRect([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = [Math]::Min($r * 2.0, [Math]::Min($w, $h))
    if ($d -le 0.1) {
        $path.AddRectangle([System.Drawing.RectangleF]::new($x, $y, $w, $h))
        return $path
    }
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Resolve-YearGridFontName([string[]]$candidates) {
    $ifc = New-Object System.Drawing.Text.InstalledFontCollection
    try {
        $installed = $ifc.Families.Name
        foreach ($name in $candidates) {
            if ($installed -contains $name) {
                return $name
            }
        }
        return "Consolas"
    } finally {
        $ifc.Dispose()
    }
}

function Format-YearGridRemaining([TimeSpan]$ts) {
    if ($ts.TotalSeconds -lt 0) { $ts = [TimeSpan]::Zero }
    $d = [Math]::Floor($ts.TotalDays)
    $h = $ts.Hours
    $m = $ts.Minutes
    if ($d -gt 0) {
        return ("{0}d {1:D2}h {2:D2}m left" -f $d, $h, $m)
    } elseif ($h -gt 0) {
        return ("{0}h {1:D2}m left" -f $h, $m)
    } else {
        return ("{0}m left" -f $m)
    }
}

function Set-YearGridDesktopWallpaperStyle {
    $key = "HKCU:\Control Panel\Desktop"
    $curStyle = (Get-ItemProperty -Path $key -Name "WallpaperStyle" -ErrorAction SilentlyContinue).WallpaperStyle
    $curTile  = (Get-ItemProperty -Path $key -Name "TileWallpaper"  -ErrorAction SilentlyContinue).TileWallpaper
    if ($curStyle -ne "10") {
        Set-ItemProperty -Path $key -Name "WallpaperStyle" -Value "10" -ErrorAction SilentlyContinue
    }
    if ($curTile -ne "0") {
        Set-ItemProperty -Path $key -Name "TileWallpaper" -Value "0" -ErrorAction SilentlyContinue
    }
}

function New-YearGridRenderer([string]$BaseDir) {
    Initialize-YearGridNative

    $outputDir = Join-Path $BaseDir "output"
    if (-not (Test-Path -LiteralPath $outputDir)) {
        New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
    }

    # Resolve installed fonts ONCE (avoids scanning system font files every minute)
    $monoName = Resolve-YearGridFontName @("JetBrains Mono", "Cascadia Mono", "Consolas")
    $sansName = Resolve-YearGridFontName @("Segoe UI Variable Display", "Segoe UI", "Arial")

    $sfLeft = New-Object System.Drawing.StringFormat
    $sfLeft.Alignment = [System.Drawing.StringAlignment]::Near
    $sfLeft.LineAlignment = [System.Drawing.StringAlignment]::Near

    $sfRight = New-Object System.Drawing.StringFormat
    $sfRight.Alignment = [System.Drawing.StringAlignment]::Far
    $sfRight.LineAlignment = [System.Drawing.StringAlignment]::Near

    $sfCenter = New-Object System.Drawing.StringFormat
    $sfCenter.Alignment = [System.Drawing.StringAlignment]::Center
    $sfCenter.LineAlignment = [System.Drawing.StringAlignment]::Near

    $sfMidLeft = New-Object System.Drawing.StringFormat
    $sfMidLeft.Alignment = [System.Drawing.StringAlignment]::Near
    $sfMidLeft.LineAlignment = [System.Drawing.StringAlignment]::Center

    # Palette (GitHub Dark Default)
    $cBg          = New-YearGridColor "#0d1117"
    $cCardBorder  = New-YearGridColor "#21262d"
    $cTrackBg     = New-YearGridColor "#161b22"
    $cTrackBorder = New-YearGridColor "#262c36"
    $cEmptyFill   = New-YearGridColor "#161b22"
    $cEmptyBorder = New-YearGridColor "#21262d"
    $cGreen1      = New-YearGridColor "#0e4429"
    $cGreen2      = New-YearGridColor "#006d32"
    $cGreen3      = New-YearGridColor "#26a641"
    $cGreen4      = New-YearGridColor "#39d353"
    $cGreenGlow   = New-YearGridColor "#39d353" 55
    $cGreenGlow2  = New-YearGridColor "#39d353" 25
    $cCellStroke  = New-YearGridColor "#ffffff" 14
    $cTextPrimary = New-YearGridColor "#e6edf3"
    $cTextMuted   = New-YearGridColor "#7d8590"
    $cTextDim     = New-YearGridColor "#545d68"
    $cTodayBorder = New-YearGridColor "#e6edf3" 235

    $slotFile = Join-Path $outputDir ".slot"
    $lastSlot = ""
    if (Test-Path -LiteralPath $slotFile) {
        $lastSlot = (Get-Content -LiteralPath $slotFile -Raw -ErrorAction SilentlyContinue).Trim()
    }

    return [PSCustomObject]@{
        OutputDir        = $outputDir
        SlotFile         = $slotFile
        LastSlot         = $lastSlot
        MonoName         = $monoName
        SansName         = $sansName
        TzLabel          = $(
            $tz = [System.TimeZoneInfo]::Local
            if ($tz.Id -eq "India Standard Time") { "IST" }
            else {
                $off = $tz.GetUtcOffset((Get-Date))
                $sign = if ($off.TotalMinutes -ge 0) { "+" } else { "-" }
                "UTC$sign{0:D2}:{1:D2}" -f [Math]::Abs($off.Hours), [Math]::Abs($off.Minutes)
            }
        )
        StyleConfigured  = $false

        # Reusable GDI+ colors/brushes/pens/formats
        ColorBg          = $cBg
        ColorGreen1      = $cGreen1
        ColorGreen2      = $cGreen2
        ColorGreen3      = $cGreen3
        ColorGreen4      = $cGreen4
        BrushBg          = (New-Object System.Drawing.SolidBrush($cBg))
        BrushPrimary     = (New-Object System.Drawing.SolidBrush($cTextPrimary))
        BrushMuted       = (New-Object System.Drawing.SolidBrush($cTextMuted))
        BrushDim         = (New-Object System.Drawing.SolidBrush($cTextDim))
        BrushAccent      = (New-Object System.Drawing.SolidBrush($cGreen4))
        BrushTrack       = (New-Object System.Drawing.SolidBrush($cTrackBg))
        BrushEmpty       = (New-Object System.Drawing.SolidBrush($cEmptyFill))
        BrushGreen1      = (New-Object System.Drawing.SolidBrush($cGreen1))
        BrushGreen2      = (New-Object System.Drawing.SolidBrush($cGreen2))
        BrushGreen3      = (New-Object System.Drawing.SolidBrush($cGreen3))
        BrushGreen4      = (New-Object System.Drawing.SolidBrush($cGreen4))
        BrushGlow1       = (New-Object System.Drawing.SolidBrush($cGreenGlow))
        BrushGlow2       = (New-Object System.Drawing.SolidBrush($cGreenGlow2))
        PenCardBorder    = (New-Object System.Drawing.Pen($cCardBorder, 1.2))
        PenTrackBorder   = (New-Object System.Drawing.Pen($cTrackBorder, 1.0))
        PenEmptyBorder   = (New-Object System.Drawing.Pen($cEmptyBorder, 1.0))
        PenPassedBorder  = (New-Object System.Drawing.Pen($cCellStroke, 0.8))
        PenTodayBorder   = (New-Object System.Drawing.Pen($cTodayBorder, 1.75))
        SfLeft           = $sfLeft
        SfRight          = $sfRight
        SfCenter         = $sfCenter
        SfMidLeft        = $sfMidLeft

        # Resolution-dependent cached fonts
        FontScale        = -1.0
        Fonts            = $null

        # Daily cached base canvas (Format24bppRgb: 25% smaller than 32bppArgb)
        CachedKey        = ""
        CanvasBitmap     = $null
        CanvasGraphics   = $null
        TodayPatch       = $null
        TodayPatchX      = 0
        TodayPatchY      = 0
        Layout           = $null
    }
}

function Dispose-YearGridFonts($renderer) {
    if ($null -ne $renderer.Fonts) {
        foreach ($f in $renderer.Fonts.Values) {
            if ($null -ne $f) { $f.Dispose() }
        }
        $renderer.Fonts = $null
    }
}

function Ensure-YearGridFonts($renderer, [float]$s) {
    if ($null -ne $renderer.Fonts -and [Math]::Abs($renderer.FontScale - $s) -lt 0.0001) {
        return
    }
    Dispose-YearGridFonts $renderer
    $mono = $renderer.MonoName
    $sans = $renderer.SansName
    $renderer.Fonts = @{
        YearTitle = (New-Object System.Drawing.Font($sans, [float](38 * $s),   [System.Drawing.FontStyle]::Bold,    [System.Drawing.GraphicsUnit]::Pixel))
        HeaderSub = (New-Object System.Drawing.Font($mono, [float](14 * $s),   [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel))
        Clock     = (New-Object System.Drawing.Font($mono, [float](38 * $s),   [System.Drawing.FontStyle]::Bold,    [System.Drawing.GraphicsUnit]::Pixel))
        ClockTz   = (New-Object System.Drawing.Font($mono, [float](13 * $s),   [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel))
        AxisLabel = (New-Object System.Drawing.Font($sans, [float](13.5 * $s), [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel))
        Legend    = (New-Object System.Drawing.Font($mono, [float](12.5 * $s), [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel))
        ProgLabel = (New-Object System.Drawing.Font($mono, [float](13 * $s),   [System.Drawing.FontStyle]::Bold,    [System.Drawing.GraphicsUnit]::Pixel))
        ProgBig   = (New-Object System.Drawing.Font($mono, [float](20 * $s),   [System.Drawing.FontStyle]::Bold,    [System.Drawing.GraphicsUnit]::Pixel))
        ProgRight = (New-Object System.Drawing.Font($mono, [float](14 * $s),   [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel))
        SubLabel  = (New-Object System.Drawing.Font($mono, [float](12 * $s),   [System.Drawing.FontStyle]::Bold,    [System.Drawing.GraphicsUnit]::Pixel))
        SubVal    = (New-Object System.Drawing.Font($mono, [float](12.5 * $s), [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel))
        Quote     = (New-Object System.Drawing.Font($mono, [float](13.5 * $s), [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel))
    }
    $renderer.PenCardBorder.Width   = [float](1.2 * $s)
    $renderer.PenTrackBorder.Width  = [float](1.0 * $s)
    $renderer.PenEmptyBorder.Width  = [float](1.0 * $s)
    $renderer.PenPassedBorder.Width = [float](0.8 * $s)
    $renderer.PenTodayBorder.Width  = [float](1.75 * $s)
    $renderer.FontScale = $s
}

function Dispose-YearGridCanvas($renderer) {
    if ($null -ne $renderer.TodayPatch)     { $renderer.TodayPatch.Dispose();     $renderer.TodayPatch = $null }
    if ($null -ne $renderer.CanvasGraphics) { $renderer.CanvasGraphics.Dispose(); $renderer.CanvasGraphics = $null }
    if ($null -ne $renderer.CanvasBitmap)   { $renderer.CanvasBitmap.Dispose();   $renderer.CanvasBitmap = $null }
    $renderer.CachedKey = ""
}

function Dispose-YearGridRenderer($renderer) {
    if ($null -eq $renderer) { return }
    Dispose-YearGridCanvas $renderer
    Dispose-YearGridFonts $renderer
    foreach ($name in @(
        "BrushBg","BrushPrimary","BrushMuted","BrushDim","BrushAccent","BrushTrack","BrushEmpty",
        "BrushGreen1","BrushGreen2","BrushGreen3","BrushGreen4","BrushGlow1","BrushGlow2",
        "PenCardBorder","PenTrackBorder","PenEmptyBorder","PenPassedBorder","PenTodayBorder",
        "SfLeft","SfRight","SfCenter","SfMidLeft"
    )) {
        $obj = $renderer.$name
        if ($null -ne $obj) { $obj.Dispose() }
    }
}

function Build-YearGridBaseLayer($renderer, [DateTime]$now, [int]$width, [int]$height) {
    Dispose-YearGridCanvas $renderer

    $year       = $now.Year
    $yearStart  = [DateTime]::new($year, 1, 1, 0, 0, 0)
    $yearEnd    = [DateTime]::new($year + 1, 1, 1, 0, 0, 0)
    $daysInYear = ($yearEnd - $yearStart).Days
    $todayDate  = $now.Date
    $dayOfYear  = $now.DayOfYear
    $daysLeftFull = ($yearEnd.Date - $todayDate).Days - 1
    if ($daysLeftFull -lt 0) { $daysLeftFull = 0 }

    $firstDow  = [int]$yearStart.DayOfWeek
    $totalCols = [int][Math]::Floor(($firstDow + ($daysInYear - 1)) / 7) + 1

    $s = [float][Math]::Min(($width / 1920.0), ($height / 1080.0))
    Ensure-YearGridFonts $renderer $s
    $f = $renderer.Fonts

    $cellSize   = [float](22.0 * $s)
    $cellGap    = [float](6.0 * $s)
    $cellStep   = $cellSize + $cellGap
    $cellRadius = [float](4.0 * $s)
    if ($totalCols -gt 53) {
        $avail    = (53.0 * $cellStep) - $cellGap
        $cellStep = ($avail + $cellGap) / $totalCols
        $cellSize = $cellStep - $cellGap
    }

    $gridW       = ($totalCols * $cellStep) - $cellGap
    $gridH       = (7.0 * $cellStep) - $cellGap
    $dayLabelW   = [float](48.0 * $s)
    $cardPadX    = [float](36.0 * $s)
    $cardPadTop  = [float](26.0 * $s)
    $monthLabelH = [float](28.0 * $s)
    $legendGap   = [float](22.0 * $s)
    $legendH     = [float](24.0 * $s)
    $cardPadBot  = [float](22.0 * $s)

    $cardW = $cardPadX + $dayLabelW + $gridW + $cardPadX
    $cardH = $cardPadTop + $monthLabelH + $gridH + $legendGap + $legendH + $cardPadBot

    $headerH       = [float](64.0 * $s)
    $gapHeaderCard = [float](26.0 * $s)
    $gapCardProg   = [float](32.0 * $s)
    $yearProgH     = [float](52.0 * $s)
    $gapProgSubs   = [float](26.0 * $s)
    $subProgH      = [float](48.0 * $s)
    $gapSubsQuote  = [float](52.0 * $s)
    $quoteH        = [float](22.0 * $s)

    $totalBlockH = $headerH + $gapHeaderCard + $cardH + $gapCardProg + $yearProgH + $gapProgSubs + $subProgH + $gapSubsQuote + $quoteH
    $taskbarSafe = [float](68.0 * $s)
    $blockY      = [float](($height - $taskbarSafe - $totalBlockH) / 2.0)
    $contentX    = [float](($width - $cardW) / 2.0)

    # Format24bppRgb: no alpha channel needed for wallpaper (saves 25% RAM + faster PNG save)
    $bmp = New-Object System.Drawing.Bitmap($width, $height, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $g   = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode      = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode    = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.InterpolationMode  = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.TextRenderingHint  = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality

    $g.Clear($renderer.ColorBg)

    # 1. Static Header (left)
    $headerY = $blockY
    $yearStr = "$year"
    $g.DrawString($yearStr, $f.YearTitle, $renderer.BrushPrimary, $contentX - 2*$s, $headerY + 6*$s, $renderer.SfLeft)
    $yearSize = $g.MeasureString($yearStr, $f.YearTitle)

    $dayName = $now.ToString("dddd", [System.Globalization.CultureInfo]::InvariantCulture).ToUpperInvariant()
    $dateStr = $now.ToString("MMM dd", [System.Globalization.CultureInfo]::InvariantCulture).ToUpperInvariant()
    $subLine = "$dayName, $dateStr  ·  $daysInYear DAYS"
    $subX = $contentX + $yearSize.Width + 24*$s
    $g.DrawLine($renderer.PenCardBorder, $subX - 14*$s, $headerY + 18*$s, $subX - 14*$s, $headerY + 42*$s)
    $g.DrawString($subLine, $f.HeaderSub, $renderer.BrushMuted, $subX, $headerY + 21.5*$s, $renderer.SfLeft)

    # 2. Card Frame + Axis Labels + All 365/366 Cells
    $cardX = $contentX
    $cardY = $headerY + $headerH + $gapHeaderCard
    $cardPath = New-YearGridRoundedRect $cardX $cardY $cardW $cardH ([float](12 * $s))
    $g.DrawPath($renderer.PenCardBorder, $cardPath)
    $cardPath.Dispose()

    $gridX = $cardX + $cardPadX + $dayLabelW
    $gridY = $cardY + $cardPadTop + $monthLabelH

    $weekdayLabels = @{ 1 = "Mon"; 3 = "Wed"; 5 = "Fri" }
    foreach ($rowIdx in $weekdayLabels.Keys) {
        $ly = $gridY + ($rowIdx * $cellStep) + ($cellSize / 2.0)
        $g.DrawString($weekdayLabels[$rowIdx], $f.AxisLabel, $renderer.BrushMuted, $cardX + $cardPadX + 4*$s, $ly, $renderer.SfMidLeft)
    }

    $lastLabelRight = -9999.0
    for ($m = 1; $m -le 12; $m++) {
        $mStart = [DateTime]::new($year, $m, 1)
        $dIdx = ($mStart - $yearStart).Days
        $col = [int][Math]::Floor(($firstDow + $dIdx) / 7)
        $mx = $gridX + ($col * $cellStep)
        $mText = $mStart.ToString("MMM", [System.Globalization.CultureInfo]::InvariantCulture)
        if ($mx -gt ($lastLabelRight + 8*$s)) {
            $g.DrawString($mText, $f.AxisLabel, $renderer.BrushMuted, $mx, $cardY + $cardPadTop + 2*$s, $renderer.SfLeft)
            $mSize = $g.MeasureString($mText, $f.AxisLabel)
            $lastLabelRight = $mx + $mSize.Width
        }
    }

    $greenBrushes = @($renderer.BrushGreen1, $renderer.BrushGreen2, $renderer.BrushGreen3, $renderer.BrushGreen4)
    $todayRect = [System.Drawing.RectangleF]::Empty

    for ($d = 0; $d -lt $daysInYear; $d++) {
        $date = $yearStart.AddDays($d)
        $col  = [int][Math]::Floor(($firstDow + $d) / 7)
        $row  = ($firstDow + $d) % 7
        $cx = $gridX + ($col * $cellStep)
        $cy = $gridY + ($row * $cellStep)

        $cellPath = New-YearGridRoundedRect $cx $cy $cellSize $cellSize $cellRadius
        if ($date -lt $todayDate) {
            $daysAgo = ($todayDate - $date).Days
            $ratio = 1.0 - ([float]$daysAgo / [Math]::Max(1.0, [float]($dayOfYear - 1)))
            if ($ratio -ge 0.75)     { $brush = $greenBrushes[3] }
            elseif ($ratio -ge 0.50) { $brush = $greenBrushes[2] }
            elseif ($ratio -ge 0.25) { $brush = $greenBrushes[1] }
            else                     { $brush = $greenBrushes[0] }
            $g.FillPath($brush, $cellPath)
            $g.DrawPath($renderer.PenPassedBorder, $cellPath)
        } elseif ($date -eq $todayDate) {
            $todayRect = [System.Drawing.RectangleF]::new($cx, $cy, $cellSize, $cellSize)
            $g.FillPath($renderer.BrushEmpty, $cellPath)
            $g.DrawPath($renderer.PenEmptyBorder, $cellPath)
        } else {
            $g.FillPath($renderer.BrushEmpty, $cellPath)
            $g.DrawPath($renderer.PenEmptyBorder, $cellPath)
        }
        $cellPath.Dispose()
    }

    # Save tiny pixel backup around Today so per-minute redraws never clip neighbors
    $pad = [int][Math]::Ceiling(7.0 * $s)
    $px = [Math]::Max(0, [int][Math]::Floor($todayRect.X) - $pad)
    $py = [Math]::Max(0, [int][Math]::Floor($todayRect.Y) - $pad)
    $pw = [Math]::Min($width - $px, [int][Math]::Ceiling($todayRect.Width) + ($pad * 2) + 1)
    $ph = [Math]::Min($height - $py, [int][Math]::Ceiling($todayRect.Height) + ($pad * 2) + 1)
    $patchRect = [System.Drawing.Rectangle]::new($px, $py, $pw, $ph)
    $renderer.TodayPatch  = $bmp.Clone($patchRect, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $renderer.TodayPatchX = $px
    $renderer.TodayPatchY = $py

    # Summary + Legend
    $legendY = $gridY + $gridH + $legendGap
    $summaryStr = if ($daysLeftFull -eq 1) {
        "Day $dayOfYear of $daysInYear   ·   1 day remaining after today"
    } elseif ($daysLeftFull -eq 0) {
        "Day $dayOfYear of $daysInYear   ·   final day of $year"
    } else {
        "Day $dayOfYear of $daysInYear   ·   $daysLeftFull days remaining after today"
    }
    $g.DrawString($summaryStr, $f.Legend, $renderer.BrushMuted, $gridX, $legendY + 2*$s, $renderer.SfLeft)

    $lCell = [float](13 * $s); $lGap = [float](4 * $s); $lRadius = [float](2.5 * $s)
    $cursorX = $gridX + $gridW

    $nowSz = $g.MeasureString("Now", $f.Legend)
    $cursorX -= $nowSz.Width
    $g.DrawString("Now", $f.Legend, $renderer.BrushMuted, $cursorX, $legendY + 2*$s, $renderer.SfLeft)
    $cursorX -= (8*$s + $lCell)

    $swToday = New-YearGridRoundedRect $cursorX ($legendY + 3*$s) $lCell $lCell $lRadius
    $g.FillPath($renderer.BrushEmpty, $swToday)
    $oldClip = $g.Clip
    $g.SetClip($swToday)
    $g.FillRectangle($renderer.BrushGreen4, $cursorX, ($legendY + 3*$s) + ($lCell * 0.35), $lCell, $lCell)
    $g.Clip = $oldClip
    $tp = New-Object System.Drawing.Pen($renderer.PenTodayBorder.Color, [float](1.4 * $s))
    $g.DrawPath($tp, $swToday)
    $tp.Dispose()
    $swToday.Dispose()

    $cursorX -= 22*$s
    for ($i = 3; $i -ge 0; $i--) {
        $cursorX -= $lCell
        $sp = New-YearGridRoundedRect $cursorX ($legendY + 3*$s) $lCell $lCell $lRadius
        $g.FillPath($greenBrushes[$i], $sp)
        $g.DrawPath($renderer.PenPassedBorder, $sp)
        $sp.Dispose()
        if ($i -gt 0) { $cursorX -= $lGap }
    }

    $pastSz = $g.MeasureString("Past", $f.Legend)
    $cursorX -= ($pastSz.Width + 6*$s)
    $g.DrawString("Past", $f.Legend, $renderer.BrushMuted, $cursorX, $legendY + 2*$s, $renderer.SfLeft)

    $cursorX -= (18*$s + $lCell)
    $spEmpty = New-YearGridRoundedRect $cursorX ($legendY + 3*$s) $lCell $lCell $lRadius
    $g.FillPath($renderer.BrushEmpty, $spEmpty)
    $g.DrawPath($renderer.PenEmptyBorder, $spEmpty)
    $spEmpty.Dispose()

    $leftSz = $g.MeasureString("Left", $f.Legend)
    $cursorX -= ($leftSz.Width + 6*$s)
    $g.DrawString("Left", $f.Legend, $renderer.BrushMuted, $cursorX, $legendY + 2*$s, $renderer.SfLeft)

    # 3. Static Year Progress Label
    $progY = $cardY + $cardH + $gapCardProg
    $lblYear = "$year PROGRESS"
    $g.DrawString($lblYear, $f.ProgLabel, $renderer.BrushMuted, $contentX, $progY + 5.5*$s, $renderer.SfLeft)
    $lblYearSz = $g.MeasureString($lblYear, $f.ProgLabel)

    # 4. Static Sub-bar Labels
    $subsY  = $progY + $yearProgH + $gapProgSubs
    $subGap = [float](36 * $s)
    $subW   = ($cardW - ($subGap * 2)) / 3.0
    $monthNameUpper = $now.ToString("MMM", [System.Globalization.CultureInfo]::InvariantCulture).ToUpperInvariant()
    $g.DrawString("MONTH ($monthNameUpper)", $f.SubLabel, $renderer.BrushMuted, $contentX, $subsY, $renderer.SfLeft)
    $g.DrawString("TODAY",                   $f.SubLabel, $renderer.BrushMuted, $contentX + ($subW + $subGap), $subsY, $renderer.SfLeft)

    # 5. Static Memento Mori Quote
    $quoteY = $subsY + $subProgH + $gapSubsQuote
    $g.DrawString("Every minute fills a square.  Don't spend it on autopilot.", $f.Quote, $renderer.BrushDim, $contentX + ($cardW / 2.0), $quoteY, $renderer.SfCenter)

    $renderer.CanvasBitmap   = $bmp
    $renderer.CanvasGraphics = $g
    $renderer.CachedKey      = "{0:yyyy-MM-dd}|{1}x{2}" -f $todayDate, $width, $height
    $renderer.Layout = @{
        S            = $s
        Width        = $width
        Height       = $height
        ContentX     = $contentX
        CardW        = $cardW
        HeaderY      = $headerY
        HeaderH      = $headerH
        CellRadius   = $cellRadius
        TodayRect    = $todayRect
        ProgY        = $progY
        YearPctX     = ($contentX + $lblYearSz.Width + 10*$s)
        BarY         = ($progY + 32*$s)
        BarH         = [float](14 * $s)
        SubsY        = $subsY
        SubW         = $subW
        SubGap       = $subGap
        SubBarH      = [float](6 * $s)
        YearStart    = $yearStart
        YearEnd      = $yearEnd
        MonthStart   = [DateTime]::new($year, $now.Month, 1, 0, 0, 0)
        MonthEnd     = [DateTime]::new($year, $now.Month, 1, 0, 0, 0).AddMonths(1)
        DayStart     = $todayDate
        DayEnd       = $todayDate.AddDays(1)
    }
}

function Invoke-YearGridRender(
    $renderer,
    [DateTime]$Now,
    [int]$Width = 0,
    [int]$Height = 0,
    [string]$OutputPath = "",
    [switch]$NoSetWallpaper
) {
    if ($Width -le 0 -or $Height -le 0) {
        $sz = Get-YearGridPhysicalSize
        $Width  = $sz.Width
        $Height = $sz.Height
    }

    $cacheKey = "{0:yyyy-MM-dd}|{1}x{2}" -f $Now.Date, $Width, $Height
    if ($renderer.CachedKey -ne $cacheKey -or $null -eq $renderer.CanvasBitmap) {
        Build-YearGridBaseLayer $renderer $Now $Width $Height
    }

    $g = $renderer.CanvasGraphics
    $f = $renderer.Fonts
    $L = $renderer.Layout
    $s = $L.S

    # Time math
    $yearPct       = [Math]::Min(100.0, [Math]::Max(0.0, (($Now - $L.YearStart).TotalSeconds / ($L.YearEnd - $L.YearStart).TotalSeconds) * 100.0))
    $yearRemaining = $L.YearEnd - $Now
    $monthPct      = (($Now - $L.MonthStart).TotalSeconds / ($L.MonthEnd - $L.MonthStart).TotalSeconds) * 100.0
    $monthRem      = $L.MonthEnd - $Now
    $dayPct        = (($Now - $L.DayStart).TotalSeconds / 86400.0) * 100.0
    $dayRem        = $L.DayEnd - $Now
    $hourStart     = [DateTime]::new($Now.Year, $Now.Month, $Now.Day, $Now.Hour, 0, 0)
    $hourEnd       = $hourStart.AddHours(1)
    $hourPct       = (($Now - $hourStart).TotalSeconds / 3600.0) * 100.0
    $hourRem       = $hourEnd - $Now

    # 1. Dynamic Clock (clear only the right-side clock box)
    $clockClearW = [float](250 * $s)
    $clockClearX = $L.ContentX + $L.CardW - $clockClearW
    $g.FillRectangle($renderer.BrushBg, $clockClearX, $L.HeaderY, $clockClearW + 4*$s, $L.HeaderH)

    $clockStr = $Now.ToString("HH:mm", [System.Globalization.CultureInfo]::InvariantCulture)
    $tzSize = $g.MeasureString($renderer.TzLabel, $f.ClockTz)
    $clockRightX = $L.ContentX + $L.CardW - $tzSize.Width - 6*$s
    $g.DrawString($renderer.TzLabel, $f.ClockTz, $renderer.BrushDim, $L.ContentX + $L.CardW, $L.HeaderY + 27*$s, $renderer.SfRight)
    $g.DrawString($clockStr, $f.Clock, $renderer.BrushPrimary, $clockRightX + 4*$s, $L.HeaderY + 6*$s, $renderer.SfRight)

    $clockSize = $g.MeasureString($clockStr, $f.Clock)
    $dotR = [float](4.0 * $s)
    $dotX = $clockRightX - $clockSize.Width - 10*$s
    $dotY = $L.HeaderY + 28*$s
    $g.FillEllipse($renderer.BrushGlow1, $dotX - $dotR*1.9, $dotY - $dotR*1.9, $dotR*3.8, $dotR*3.8)
    $g.FillEllipse($renderer.BrushAccent, $dotX - $dotR, $dotY - $dotR, $dotR*2, $dotR*2)

    # 2. Dynamic Today Cell (restore tiny backup patch first so neighbors stay intact)
    $g.DrawImageUnscaled($renderer.TodayPatch, $renderer.TodayPatchX, $renderer.TodayPatchY)

    $tr = $L.TodayRect
    $halo2 = New-YearGridRoundedRect ($tr.X - 5*$s) ($tr.Y - 5*$s) ($tr.Width + 10*$s) ($tr.Height + 10*$s) ($L.CellRadius + 3*$s)
    $g.FillPath($renderer.BrushGlow2, $halo2)
    $halo2.Dispose()

    $halo1 = New-YearGridRoundedRect ($tr.X - 2.5*$s) ($tr.Y - 2.5*$s) ($tr.Width + 5*$s) ($tr.Height + 5*$s) ($L.CellRadius + 1.5*$s)
    $g.FillPath($renderer.BrushGlow1, $halo1)
    $halo1.Dispose()

    $tPath = New-YearGridRoundedRect $tr.X $tr.Y $tr.Width $tr.Height $L.CellRadius
    $g.FillPath($renderer.BrushEmpty, $tPath)
    $oldClip = $g.Clip
    $g.SetClip($tPath)
    $fillH = [float]($tr.Height * ($dayPct / 100.0))
    if ($fillH -gt 0.5) {
        $g.FillRectangle($renderer.BrushGreen4, $tr.X, $tr.Y + ($tr.Height - $fillH), $tr.Width, $fillH + 1)
    }
    $g.Clip = $oldClip
    $g.DrawPath($renderer.PenTodayBorder, $tPath)
    $tPath.Dispose()

    # 3. Dynamic Year Progress Text + Bar
    $g.FillRectangle($renderer.BrushBg, $L.YearPctX - 2*$s, $L.ProgY - 2*$s, ($L.ContentX + $L.CardW - $L.YearPctX) + 6*$s, 30*$s)
    $g.FillRectangle($renderer.BrushBg, $L.ContentX - 4*$s, $L.BarY - 4*$s, $L.CardW + 8*$s, $L.BarH + 8*$s)

    $g.DrawString(("{0:F4}%" -f $yearPct), $f.ProgBig, $renderer.BrushAccent, $L.YearPctX, $L.ProgY + 0.5*$s, $renderer.SfLeft)
    $g.DrawString((Format-YearGridRemaining $yearRemaining), $f.ProgRight, $renderer.BrushPrimary, $L.ContentX + $L.CardW, $L.ProgY + 4.5*$s, $renderer.SfRight)

    $barPath = New-YearGridRoundedRect $L.ContentX $L.BarY $L.CardW $L.BarH ($L.BarH / 2.0)
    $g.FillPath($renderer.BrushTrack, $barPath)
    $fillW = [float]($L.CardW * ($yearPct / 100.0))
    if ($fillW -gt 0.2) {
        $oldClip = $g.Clip
        $g.SetClip($barPath)
        $drawW = [Math]::Max(3*$s, $fillW)
        $gradRect = [System.Drawing.RectangleF]::new($L.ContentX, $L.BarY, $drawW, $L.BarH)
        $lgb = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            $gradRect,
            $renderer.ColorGreen1,
            $renderer.ColorGreen4,
            [System.Drawing.Drawing2D.LinearGradientMode]::Horizontal
        )
        $cb = New-Object System.Drawing.Drawing2D.ColorBlend
        $cb.Colors    = @($renderer.ColorGreen1, $renderer.ColorGreen2, $renderer.ColorGreen3, $renderer.ColorGreen4)
        $cb.Positions = @(0.0, 0.35, 0.72, 1.0)
        $lgb.InterpolationColors = $cb
        $g.FillRectangle($lgb, $L.ContentX, $L.BarY, $drawW, $L.BarH)
        $lgb.Dispose()
        $g.Clip = $oldClip

        $needleX = [Math]::Min($L.ContentX + $L.CardW - 3*$s, [Math]::Max($L.ContentX + 1*$s, $L.ContentX + $fillW - 1.5*$s))
        $g.FillRectangle($renderer.BrushPrimary, $needleX, $L.BarY - 2*$s, [float](2.5 * $s), $L.BarH + 4*$s)
    }
    $g.DrawPath($renderer.PenTrackBorder, $barPath)
    $barPath.Dispose()

    # 4. Dynamic Sub-bars (Month / Today / Hour)
    $subs = @(
        @{ ClearLeft = $false; Label = ""; Pct = $monthPct; Rem = (Format-YearGridRemaining $monthRem) },
        @{ ClearLeft = $false; Label = ""; Pct = $dayPct;   Rem = (Format-YearGridRemaining $dayRem) },
        @{ ClearLeft = $true;  Label = "HOUR ($($Now.ToString('HH'))h)"; Pct = $hourPct; Rem = (Format-YearGridRemaining $hourRem) }
    )
    for ($i = 0; $i -lt 3; $i++) {
        $item = $subs[$i]
        $sx0  = $L.ContentX + $i * ($L.SubW + $L.SubGap)
        if ($item.ClearLeft) {
            $g.FillRectangle($renderer.BrushBg, $sx0 - 2*$s, $L.SubsY - 2*$s, $L.SubW + 4*$s, 22*$s)
            $g.DrawString($item.Label, $f.SubLabel, $renderer.BrushMuted, $sx0, $L.SubsY, $renderer.SfLeft)
        } else {
            $valClearX = $sx0 + ($L.SubW * 0.42)
            $g.FillRectangle($renderer.BrushBg, $valClearX, $L.SubsY - 2*$s, ($L.SubW * 0.58) + 4*$s, 22*$s)
        }
        $g.DrawString(("{0:F1}%  ·  {1}" -f $item.Pct, $item.Rem), $f.SubVal, $renderer.BrushPrimary, $sx0 + $L.SubW, $L.SubsY, $renderer.SfRight)

        $sby = $L.SubsY + 24*$s
        $g.FillRectangle($renderer.BrushBg, $sx0 - 2*$s, $sby - 2*$s, $L.SubW + 4*$s, $L.SubBarH + 4*$s)
        $sbp = New-YearGridRoundedRect $sx0 $sby $L.SubW $L.SubBarH ($L.SubBarH / 2.0)
        $g.FillPath($renderer.BrushTrack, $sbp)

        $sfw = [float]($L.SubW * ([Math]::Min(100.0, [Math]::Max(0.0, $item.Pct)) / 100.0))
        if ($sfw -gt 1.0) {
            $oldClip = $g.Clip
            $g.SetClip($sbp)
            $g.FillRectangle($renderer.BrushGreen3, $sx0, $sby, $sfw, $L.SubBarH)
            if ($sfw -gt 12*$s) {
                $g.FillRectangle($renderer.BrushGreen4, $sx0 + $sfw - 8*$s, $sby, 8*$s, $L.SubBarH)
            }
            $g.Clip = $oldClip
        }
        $g.DrawPath($renderer.PenTrackBorder, $sbp)
        $sbp.Dispose()
    }

    # Resolve output path (alternate a/b so Windows never returns a cached wallpaper)
    if ([string]::IsNullOrWhiteSpace($OutputPath)) {
        $slot = if ($renderer.LastSlot -eq "a") { "b" } else { "a" }
        $OutputPath = Join-Path $renderer.OutputDir "year-grid-$slot.png"
        $renderer.LastSlot = $slot
        Set-Content -LiteralPath $renderer.SlotFile -Value $slot -NoNewline
    } else {
        $targetDir = Split-Path -Parent $OutputPath
        if (-not [string]::IsNullOrWhiteSpace($targetDir) -and -not (Test-Path -LiteralPath $targetDir)) {
            New-Item -ItemType Directory -Path $targetDir -Force | Out-Null
        }
    }

    # Atomic save
    $tmpPath = "$OutputPath.tmp"
    $renderer.CanvasBitmap.Save($tmpPath, [System.Drawing.Imaging.ImageFormat]::Png)
    if (Test-Path -LiteralPath $OutputPath) {
        Remove-Item -LiteralPath $OutputPath -Force
    }
    Move-Item -LiteralPath $tmpPath -Destination $OutputPath -Force

    if (-not $NoSetWallpaper) {
        if (-not $renderer.StyleConfigured) {
            Set-YearGridDesktopWallpaperStyle
            $renderer.StyleConfigured = $true
        }
        $resolvedPath = (Resolve-Path -LiteralPath $OutputPath).Path
        $ok = [YearGrid.Native]::SystemParametersInfo(0x0014, 0, $resolvedPath, 0x03)
        if (-not $ok) {
            $err = [Runtime.InteropServices.Marshal]::GetLastWin32Error()
            throw "SystemParametersInfo failed with Win32 error $err"
        }
    }

    return $OutputPath
}

# Standalone CLI execution mode
if (-not $AsLibrary) {
    $scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
    $now = if ([string]::IsNullOrWhiteSpace($SimulateDate)) {
        Get-Date
    } else {
        [DateTime]::Parse($SimulateDate, [System.Globalization.CultureInfo]::InvariantCulture)
    }

    $renderer = New-YearGridRenderer -BaseDir $scriptDir
    try {
        $result = Invoke-YearGridRender -Renderer $renderer -Now $now -Width $Width -Height $Height -OutputPath $OutputPath -NoSetWallpaper:$NoSetWallpaper
        Write-Output $result
    } finally {
        Dispose-YearGridRenderer $renderer
    }
}

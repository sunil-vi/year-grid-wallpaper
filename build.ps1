$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $csc)) {
    throw "csc.exe not found at $csc"
}

$srcFiles = Get-ChildItem -LiteralPath (Join-Path $scriptDir "src") -Filter "*.cs" | Sort-Object Name | ForEach-Object { $_.FullName }
$out = Join-Path $scriptDir "YearGridWidget.exe"

$ico = Join-Path $scriptDir "assets\year-grid.ico"
$argsList = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/out:$out",
    "/r:System.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Web.Extensions.dll"
)
if (Test-Path -LiteralPath $ico) {
    $argsList += "/win32icon:$ico"
}

$fxDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$winMdDir = "C:\Windows\System32\WinMetadata"
$winRtRefs = @(
    (Join-Path $fxDir "System.Runtime.dll"),
    (Join-Path $fxDir "System.Runtime.WindowsRuntime.dll"),
    (Join-Path $fxDir "System.Runtime.InteropServices.WindowsRuntime.dll"),
    (Join-Path $winMdDir "Windows.Foundation.winmd"),
    (Join-Path $winMdDir "Windows.Data.winmd"),
    (Join-Path $winMdDir "Windows.UI.winmd")
)
$hasWinRt = ($winRtRefs | Where-Object { -not (Test-Path -LiteralPath $_) }).Count -eq 0
if ($hasWinRt) {
    $argsList += "/d:WINRT_TOAST"
    foreach ($ref in $winRtRefs) { $argsList += "/r:$ref" }
}
$argsList += $srcFiles

& $csc @argsList

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$sizeKB = [Math]::Round((Get-Item -LiteralPath $out).Length / 1KB, 1)
Write-Output "Built $out ($sizeKB KB)"

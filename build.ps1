$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $csc)) {
    throw "csc.exe not found at $csc"
}

$src = Join-Path $scriptDir "src\YearGridWidget.cs"
$out = Join-Path $scriptDir "YearGridWidget.exe"

& $csc /nologo /target:winexe /platform:x64 /optimize+ /out:"$out" `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    "$src"

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$sizeKB = [Math]::Round((Get-Item -LiteralPath $out).Length / 1KB, 1)
Write-Output "Built $out ($sizeKB KB)"

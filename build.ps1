$ErrorActionPreference = "Stop"
$cscPath = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $cscPath)) { throw "csc.exe not found at $cscPath" }

$root = if ($PSScriptRoot) { $PSScriptRoot } else { (Get-Location).Path }
$icoPath = Join-Path $root "brand\app.ico"
$manifestPath = Join-Path $root "app.manifest"
$srcPath = Join-Path $root "Program.cs"
$outExe = Join-Path $root "WindscribePulse.exe"

$iconArgs = @()
if (Test-Path $icoPath) {
    $iconArgs = @("/win32icon:$icoPath", "/resource:$icoPath,WindscribePulse.app.ico")
}

$argsList = @(
    "/nologo", "/target:winexe", "/optimize+", "/codepage:65001", "/utf8output"
) + $iconArgs + @(
    "/win32manifest:$manifestPath", "/out:$outExe",
    "/r:System.dll", "/r:System.Core.dll", "/r:System.Drawing.dll", "/r:System.Windows.Forms.dll", "/r:System.Security.dll",
    $srcPath
)

& $cscPath @argsList
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE" }
Write-Host "Built: $outExe" -ForegroundColor Green

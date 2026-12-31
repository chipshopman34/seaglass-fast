# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param([switch]$Test)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $csc -PathType Leaf)) { throw 'Use 64-bit Windows with .NET Framework 4.8.' }
$out = Join-Path $PSScriptRoot 'out'
[void][IO.Directory]::CreateDirectory($out)
$shared = @('/nologo','/noconfig','/platform:x64','/optimize+','/warnaserror+','/langversion:5','/codepage:65001')
foreach ($assembly in 'System','System.Core','System.IO.Compression','System.Xml','System.Xaml','System.Drawing','System.Windows.Forms','WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework') {
    $shared += '/reference:' + (Join-Path $framework ($assembly + '.dll'))
}
$shared += '/resource:' + (Join-Path $PSScriptRoot 'src\Main.xaml') + ',Seaglass.Main.xaml'
foreach ($part in 'Setup.ps1','Source.ps1','Toolchain.ps1','Assemble.ps1','ApplyDelta.ps1','Shadows.ps1','seaglass.patch') {
    $shared += '/resource:' + (Join-Path $PSScriptRoot "engine\$part") + ',Seaglass.Engine.' + $part
}
$shared += '/resource:' + (Join-Path $PSScriptRoot 'src\FreeRoam.luau') + ',Seaglass.FreeRoam.luau'
foreach ($name in 'App','Bootstrap','Gameplay','Profile','ProGraphics','Gpu','Session','Saves','FrameReport') {
    $shared += Join-Path $PSScriptRoot ("src\$name.cs")
}
$target = Join-Path $out 'Seaglass.exe'
& $csc '/target:winexe' "/out:$target" '/main:Seaglass.App' @shared
if ($LASTEXITCODE -ne 0) { throw 'Launcher compilation failed.' }
Write-Host "Built $target"
if ($Test) {
    $tests = Join-Path $out 'Tests.exe'
    & $csc '/target:exe' "/out:$tests" '/main:Seaglass.Tests' @shared (Join-Path $PSScriptRoot 'tests\Tests.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
    & $tests
    if ($LASTEXITCODE -ne 0) { throw 'Test run failed.' }
}

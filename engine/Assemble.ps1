# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param([Parameter(Mandatory)][string]$SourceRoot, [Parameter(Mandatory)][string]$Binary,
      [Parameter(Mandatory)][string]$Destination, [Parameter(Mandatory)][string]$Dxc)
$ErrorActionPreference = 'Stop'
if (Test-Path -LiteralPath $Destination) { throw 'Renderer staging folder must be new.' }
if (!(Test-Path -LiteralPath $Binary -PathType Leaf)) { throw 'The renderer was not built.' }
$pack = Join-Path $Destination 'shader-replace'
$generated = Join-Path $SourceRoot 'target\shader-replace'
$od = 'nvidia-od\191ecaed66eea3b1.compute.dxil'
$rules = [IO.File]::ReadAllText("$SourceRoot\crates\larp-gpu\src\retired_shaders.rs")
$skip = @([regex]::Matches($rules,'"[0-9a-f]{16}\.(?:mesh|pixel|vertex|compute)"') | ForEach-Object { $_.Value.Trim('"') })
[void][IO.Directory]::CreateDirectory((Join-Path $pack 'nvidia-od'))
$files = @(Get-ChildItem -LiteralPath $generated -File | Where-Object {
    $_.BaseName -notin $skip -and $_.Name -cmatch '^[0-9a-f]{16}\.(?:mesh|pixel|vertex|compute)\.(?:dxil|views|interface|cbvs|srvs|tsrvs|tuavs)$'
})
if ($files.Count -ne 182) { throw "Expected 182 primary shader pack files. Got $($files.Count)." }
foreach ($f in $files) { [IO.File]::Copy($f.FullName,(Join-Path $pack $f.Name)) }
[IO.File]::Copy((Join-Path $generated $od),(Join-Path $pack $od))
Write-Host 'Building the 15 Seaglass Fast shadow overrides...'
& "$PSScriptRoot\Shadows.ps1" -SourceRoot $SourceRoot -Pack $pack -Dxc $Dxc
foreach ($file in 'README.md','CHANGELOG.md','LICENSE') {
    [IO.File]::Copy((Join-Path $SourceRoot $file),(Join-Path $Destination $file))
}
[IO.File]::Copy($Binary,(Join-Path $Destination 'vodka.exe'))
[IO.File]::Copy("$SourceRoot\scripts\get-runtimes.ps1",(Join-Path $Destination 'get-runtimes.ps1'))
Write-Host 'Seaglass Fast renderer compiled.'

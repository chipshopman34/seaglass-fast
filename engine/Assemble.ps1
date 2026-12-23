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
if ($files.Count -ne 183) { throw "Expected 183 primary shader pack files. Got $($files.Count)." }
# Only the primary pack belongs here. The NVIDIA fallback is copied separately.
$compiled = @($files | Where-Object { $_.Extension -eq '.dxil' -and $_.Length -gt 0 })
if ($compiled.Count -ne 97 -or
    'b1eb5db361c10621.compute.dxil' -notin $compiled.Name -or
    'd4f7cbbbf181e452.pixel.dxil' -notin $compiled.Name -or
    '191ecaed66eea3b1.compute.dxil' -notin $compiled.Name) {
    throw 'The shader pack must include all 97 main shaders, including the local-light, bridge and structured shadow shaders.'
}
# Build both shadow paths locally. The renderer selects the guarded path
# on affected NVIDIA cards when DXC output differs from the upstream build.
$fallback = Get-Item -LiteralPath (Join-Path $generated $od)
if ($fallback.PSIsContainer -or !$fallback.Length -or
    (Get-FileHash -LiteralPath $fallback.FullName).Hash -eq (Get-FileHash -LiteralPath (Join-Path $generated $fallback.Name)).Hash) {
    throw 'The shader pack requires a distinct NVIDIA shadow fallback.'
}
foreach ($f in $files) { [IO.File]::Copy($f.FullName,(Join-Path $pack $f.Name)) }
[IO.File]::Copy($fallback.FullName,(Join-Path $pack $od))
Write-Host 'Building the 15 Seaglass Fast shadow overrides...'
& "$PSScriptRoot\Shadows.ps1" -SourceRoot $SourceRoot -Pack $pack -Dxc $Dxc
foreach ($file in 'README.md','CHANGELOG.md','LICENSE') {
    [IO.File]::Copy((Join-Path $SourceRoot $file),(Join-Path $Destination $file))
}
[IO.File]::Copy($Binary,(Join-Path $Destination 'vodka.exe'))
[IO.File]::Copy("$SourceRoot\scripts\get-runtimes.ps1",(Join-Path $Destination 'get-runtimes.ps1'))
Write-Host 'Seaglass Fast renderer compiled.'

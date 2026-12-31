# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Root, [switch]$Offline, [string]$Dxc)
$ErrorActionPreference = 'Stop'
$revision = 'b97d1a94dc5a3dd8f063efb51b03c734fbf9af59'
# Same pinned revision. The mirror and original have identical files under different root folders.
$expected = '6C9C52C57CB3B1F637FD3112EF32BD0323BDAF58BD86388F1B795A6727EC63C7'
$original = 'B02C0EFB26A5DCBDFB31E4A00B5B210F41729559CE5D197C7F51D90C705FA7C6'
$archive = Join-Path $Root 'upstream-source.zip'
if (!(Test-Path -LiteralPath $archive)) {
    if ($Offline) { throw 'No offline source archive.' }
    $url = "https://git.gtahub.st/ClemEsBot1/vodka-continued/archive/$revision.zip"
    $part = $archive + '.' + [Guid]::NewGuid().ToString('N') + '.part'
    Write-Host 'Getting the pinned VODKA 0.9.1 source from the VODKA Continued mirror on git.gtahub.st...'
    $curl = Join-Path $env:SystemRoot 'System32\curl.exe'
    & $curl --disable --fail --show-error --location --proto '=https' --proto-redir '=https' --max-time 300 --retry 2 -o $part $url
    if ($LASTEXITCODE) { throw 'VODKA source download failed. Check your connection and retry.' }
    if ((Get-FileHash -LiteralPath $part).Hash -ne $expected) { throw 'VODKA archive checksum differs. Stopped before extracting.' }
    [IO.File]::Move($part, $archive)
}
$digest = (Get-FileHash -LiteralPath $archive).Hash
if ($digest -eq $expected) { $prefix = 'vodka-continued/' }
elseif ($digest -eq $original) { $prefix = 'vodka/' }
else { throw 'Cached source checksum differs. Check the source archive.' }
$src = Join-Path $Root 'src'
if (Test-Path -LiteralPath $src) { throw 'A source tree already exists in this build folder.' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    $base = [IO.Path]::GetFullPath($src) + '\'
    $bytes = 0L
    foreach ($entry in $zip.Entries) {
        if (!$entry.FullName.StartsWith($prefix, [StringComparison]::Ordinal)) { throw 'Unexpected directory in upstream source.' }
        $rel = $entry.FullName.Substring($prefix.Length)
        if (!$rel -or $rel.EndsWith('/')) { continue }
        if ($rel -notmatch '^(apps|crates|scripts|shaders|third-party|\.cargo)/|^launcher/src/(theme\.css|vram-model\.json)$|^(Cargo\.toml|Cargo\.lock|rust-toolchain\.toml|LICENSE|README\.md|CHANGELOG\.md|\.larp-root)$') { continue }
        $dest = [IO.Path]::GetFullPath([IO.Path]::Combine($src, $rel))
        $bytes += $entry.Length
        if (!$dest.StartsWith($base,[StringComparison]::OrdinalIgnoreCase) -or $rel.Contains(':') -or $bytes -gt 256MB) { throw 'Invalid source archive.' }
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($dest))
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$dest,$false)
    }
} finally { $zip.Dispose() }
if (!(Test-Path -LiteralPath "$src\launcher\src\vram-model.json" -PathType Leaf)) { throw 'The pinned source lacks the renderer VRAM model.' }
# The source archive is verified before extraction. No paths come from patch headers here.
foreach ($path in @(
    'apps\larp\src\run',
    'apps\larp\src\run\visibility',
    'apps\larp\src\subrender',
    'crates\larp-formats\src\bcpack',
    'crates\larp-core\src',
    'crates\larp-gpu\src',
    'crates\larp-gpu\src\clean_pixels',
    'crates\larp-gpu\src\dlss',
    'crates\larp-gpu\src\dlssfg\rain',
    'crates\larp-gpu\src\draw',
    'crates\larp-gpu\src\frame',
    'crates\larp-gpu\src\host',
    'crates\larp-gpu\src\list\thin',
    'crates\larp-gpu\src\mips',
    'crates\larp-gpu\src\pieces',
    'crates\larp-gpu\src\pipeline\make',
    'crates\larp-gpu\src\rrraw',
    'crates\larp-gpu\src\rrraw\state',
    'crates\larp-gpu\src\rt',
    'crates\larp-gpu\src\shader_replace',
    'crates\larp-hle\src',
    'crates\larp-overlay\src\settings',
    'crates\larp-shader\src\emit\bitcode\opt',
    'crates\larp-shader\tests',
    'shaders\hustler',
    'shaders\hustler\road',
    'shaders\hustler\road-hf1',
    'shaders\seaglass\polka',
    'shaders\seaglass\ray-bins',
    'shaders\seaglass\steady',
    'shaders\seaglass\sun',
    'shaders\smooth'
)) {
    [void][IO.Directory]::CreateDirectory((Join-Path $src $path))
}
Write-Host 'Applying the Seaglass Fast renderer changes...'
& "$PSScriptRoot\ApplyDelta.ps1" -SourceRoot $src -Patch "$PSScriptRoot\seaglass.patch"
if ((Get-FileHash -LiteralPath "$src\scripts\get-runtimes.ps1").Hash -ne 'BA11AD8E0DF025809F53A8430F3A46BA0D16D83BB72892432857B888B22389D2') {
    throw 'Runtime installer checksum mismatch.'
}
if ((Get-FileHash -LiteralPath "$src\Cargo.lock").Hash -ne 'DAEF62BE40B9F4408E15A970444AC1C2B967ACF09EF481A8AFA25E05A555302B') {
    throw 'Cargo package lock mismatch.'
}
# Setup always supplies the Windows SDK compiler. Source-only checks may omit it.
# The separate lamp filter is embedded via include_bytes! when Cargo builds larp-gpu.
if ($Dxc) {
    $lamp = Join-Path $src 'shaders\smooth\b1eb5db361c10621.compute'
    if ((Get-FileHash -LiteralPath "$lamp.hlsl").Hash -ne 'A0C147AE843F68B6FE4B4A77369A132927BF32500198F8FAE7DDC8BC514D451F') {
        throw 'Lamp shader source checksum mismatch.'
    }
    Write-Host 'Compiling the optional smooth lamp filter...'
    & $Dxc -nologo -T cs_6_6 -E main -HV 2021 -O3 -Qstrip_reflect "$lamp.hlsl" -Fo "$lamp.dxil"
    if ($LASTEXITCODE -or ![IO.File]::Exists("$lamp.dxil") -or !([IO.FileInfo]::new("$lamp.dxil").Length)) {
        throw 'Could not compile the smooth lamp filter with the Windows SDK shader compiler.'
    }
}

# All three choices are embedded in the binary. Their resource layout matches
# the pinned base shader. Keep its declarations alongside each source for tests.
$pass = '34fb51b8a0312e82.compute'
foreach ($name in 'hustler','hustler\road','hustler\road-hf1') {
    $dir = Join-Path "$src\shaders" $name
    foreach ($ext in 'cbvs','srvs','tsrvs','tuavs') {
        [IO.File]::Copy("$src\shaders\replace\$pass.$ext", "$dir\$pass.$ext")
    }
    if ($Dxc) {
        & $Dxc -nologo -WX -T cs_6_6 -E main -HV 2021 -O3 -Qstrip_reflect "$dir\$pass.hlsl" -Fo "$dir\$pass.dxil"
        if ($LASTEXITCODE -or ![IO.File]::Exists("$dir\$pass.dxil") -or !([IO.FileInfo]::new("$dir\$pass.dxil").Length)) {
            throw "Could not compile road lighting variant $name."
        }
    }
}

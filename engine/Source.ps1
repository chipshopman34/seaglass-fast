# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Root, [switch]$Offline)
$ErrorActionPreference = 'Stop'
$revision = 'b97d1a94dc5a3dd8f063efb51b03c734fbf9af59'
$expected = 'B02C0EFB26A5DCBDFB31E4A00B5B210F41729559CE5D197C7F51D90C705FA7C6'
$archive = Join-Path $Root 'upstream-source.zip'
if (!(Test-Path -LiteralPath $archive)) {
    if ($Offline) { throw 'No offline source archive.' }
    $url = "https://git.vodka.build/skuza/vodka/archive/$revision.zip"
    $part = $archive + '.' + [Guid]::NewGuid().ToString('N') + '.part'
    Write-Host 'Getting the pinned VODKA 0.9.1 source from git.vodka.build...'
    $curl = Join-Path $env:SystemRoot 'System32\curl.exe'
    & $curl --disable --fail --show-error --location --proto '=https' --proto-redir '=https' --max-time 300 --retry 2 -o $part $url
    if ($LASTEXITCODE) { throw 'VODKA source download failed. Check your connection and retry.' }
    if ((Get-FileHash -LiteralPath $part).Hash -ne $expected) { throw 'VODKA archive checksum differs. Stopped before extracting.' }
    [IO.File]::Move($part, $archive)
}
if ((Get-FileHash -LiteralPath $archive).Hash -ne $expected) { throw 'Cached source checksum differs. Check the source archive.' }
$src = Join-Path $Root 'src'
if (Test-Path -LiteralPath $src) { throw 'A source tree already exists in this build folder.' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    $prefix = 'vodka/'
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
Write-Host 'Applying the Seaglass Fast renderer changes...'
& "$PSScriptRoot\ApplyDelta.ps1" -SourceRoot $src -Patch "$PSScriptRoot\seaglass.patch"
if ((Get-FileHash -LiteralPath "$src\scripts\get-runtimes.ps1").Hash -ne 'BA11AD8E0DF025809F53A8430F3A46BA0D16D83BB72892432857B888B22389D2') {
    throw 'Runtime installer checksum mismatch.'
}
if ((Get-FileHash -LiteralPath "$src\Cargo.lock").Hash -ne '9C6CA09E7D8A97FC4C0C242426582B226E0435CAE85223411F06E9A30F433B94') {
    throw 'Cargo package lock mismatch.'
}

# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Root, [switch]$Offline)
$ErrorActionPreference = 'Stop'
$revision = 'da4549a766325faecbd58d7c0b830b1614d2b44b'
$expected = 'F4F2F90D33C7E2C303ED93BA57C99C3183FD51464A750913FDF106CFB69D112F'
$archive = Join-Path $Root 'upstream-source.zip'
if (!(Test-Path -LiteralPath $archive)) {
    if ($Offline) { throw 'No offline source archive.' }
    $url = "https://codeload.github.com/skuza-oss/vodka/zip/$revision"
    $part = $archive + '.' + [Guid]::NewGuid().ToString('N') + '.part'
    Write-Host 'Getting the pinned VODKA 0.8.1 source from GitHub...'
    $curl = Join-Path $env:SystemRoot 'System32\curl.exe'
    & $curl --disable --fail --show-error --location --proto '=https' --proto-redir '=https' --max-time 300 --retry 2 -o $part $url
    if ($LASTEXITCODE) { throw 'GitHub source download failed. Check your connection and retry.' }
    if ((Get-FileHash -LiteralPath $part).Hash -ne $expected) { throw 'GitHub archive checksum differs. Stopped before extracting.' }
    [IO.File]::Move($part, $archive)
}
if ((Get-FileHash -LiteralPath $archive).Hash -ne $expected) { throw 'Cached source checksum differs. Check the source archive.' }
$src = Join-Path $Root 'src'
if (Test-Path -LiteralPath $src) { throw 'A source tree already exists in this build folder.' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    $prefix = "vodka-$revision/"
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
# The pinned tree predates the new reflection modules. ApplyDelta checks
# each parent directory and rejects reparse points before writing its files.
[void][IO.Directory]::CreateDirectory((Join-Path $src 'crates/larp-gpu/src/rrraw/guides'))
Write-Host 'Applying the Seaglass Fast renderer changes...'
& "$PSScriptRoot\ApplyDelta.ps1" -SourceRoot $src -Patch "$PSScriptRoot\seaglass.patch"
if ((Get-FileHash -LiteralPath "$src\scripts\get-runtimes.ps1").Hash -ne 'BA11AD8E0DF025809F53A8430F3A46BA0D16D83BB72892432857B888B22389D2') {
    throw 'Runtime installer checksum mismatch.'
}
if ((Get-FileHash -LiteralPath "$src\Cargo.lock").Hash -ne '69A130A60A96AB058C21CE73B573914042DEABD28DC39F34267954CC74E5BD34') {
    throw 'Cargo package lock mismatch.'
}

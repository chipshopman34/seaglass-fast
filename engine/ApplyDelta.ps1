# SPDX-License-Identifier: GPL-3.0-or-later
# Apply only the reviewed Seaglass patch to a fresh, disposable upstream tree.
# The caller verifies the source archive. Git blob IDs below check exact file bytes.
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$SourceRoot,
    [Parameter(Mandatory = $true)][string]$Patch
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$expectedPatch = '0b144d1cfef2a0fe1b109ef4b34cc847b14c93f22478f922f5f5ece0227ad201'
$expectedManifest = 'd248b0d5a2fe596b28af6548d272862e5c9f8c2af82ed6c632be11e234ef0e4d'
$utf8 = [Text.UTF8Encoding]::new($false, $true)
$lf = [char]10

function Get-DeltaDigest([byte[]]$Bytes, [switch]$GitBlob) {
    if ($GitBlob) { $hash = [Security.Cryptography.SHA1]::Create() }
    else { $hash = [Security.Cryptography.SHA256]::Create() }
    try {
        if ($GitBlob) {
            $header = [Text.Encoding]::ASCII.GetBytes("blob " + $Bytes.Length + [char]0)
            [void]$hash.TransformBlock($header, 0, $header.Length, $header, 0)
        }
        [void]$hash.TransformFinalBlock($Bytes, 0, $Bytes.Length)
        return [BitConverter]::ToString($hash.Hash).Replace('-', '').ToLowerInvariant()
    } finally { $hash.Dispose() }
}

function Assert-DeltaEntry([string]$Path, [bool]$Directory) {
    $flags = [IO.File]::GetAttributes($Path)
    if (($flags -band [IO.FileAttributes]::ReparsePoint) -or
        ($flags -band [IO.FileAttributes]::Device) -or
        ([bool]($flags -band [IO.FileAttributes]::Directory) -ne $Directory)) {
        throw "Expected a normal, unlinked entry at $Path"
    }
}

function Get-DeltaTarget([string]$Relative, [bool]$NewFile) {
    # No quoted names, aliases, dot components, drive letters or alternate streams.
    $shaderPaths = @(
        'crates/larp-gpu/src/adaptive_mask.hlsl',
        'crates/larp-gpu/src/clean_pixels/finite.hlsl',
        'crates/larp-gpu/src/dlss/exposure.hlsl',
        'crates/larp-gpu/src/dlss/nr/shader.hlsl',
        'crates/larp-gpu/src/dlss/steady.hlsl',
        'crates/larp-gpu/src/dlssfg/rain.hlsl',
        'crates/larp-gpu/src/rr/motion.hlsl',
        'crates/larp-gpu/src/rrraw/pane_memory.hlsl',
        'shaders/hustler/34fb51b8a0312e82.compute.hlsl',
        'shaders/hustler/gi_steady.hlsli',
        'shaders/hustler/road-hf1/34fb51b8a0312e82.compute.hlsl',
        'shaders/hustler/road-hf1/gi_steady.hlsli',
        'shaders/hustler/road-hf1/road_light.hlsli',
        'shaders/hustler/road/34fb51b8a0312e82.compute.hlsl',
        'shaders/hustler/road/road_fill.hlsli',
        'shaders/hustler/road_light.hlsli',
        'shaders/replace/002e93a6cc2aa355.compute.hlsl',
        'shaders/replace/07c93bfb77fecebb.compute.hlsl',
        'shaders/replace/08e50a381bf0a55d.compute.hlsl',
        'shaders/replace/0e64f14fae060d04.compute.hlsl',
        'shaders/replace/0fa0a1fcb90a8d21.compute.hlsl',
        'shaders/replace/117143a278e9a631.compute.cbvs',
        'shaders/replace/117143a278e9a631.compute.hlsl',
        'shaders/replace/117143a278e9a631.compute.srvs',
        'shaders/replace/117143a278e9a631.compute.tsrvs',
        'shaders/replace/117143a278e9a631.compute.tuavs',
        'shaders/replace/19acd330dacc8f32.pixel.cbvs',
        'shaders/replace/19acd330dacc8f32.pixel.hlsl',
        'shaders/replace/19acd330dacc8f32.pixel.tsrvs',
        'shaders/replace/1cd9bc634417a981.pixel.cbvs',
        'shaders/replace/1cd9bc634417a981.pixel.hlsl',
        'shaders/replace/1cd9bc634417a981.pixel.srvs',
        'shaders/replace/1cd9bc634417a981.pixel.tsrvs',
        'shaders/replace/2da4beb386509b77.compute.cbvs',
        'shaders/replace/2da4beb386509b77.compute.hlsl',
        'shaders/replace/2da4beb386509b77.compute.srvs',
        'shaders/replace/2da4beb386509b77.compute.tsrvs',
        'shaders/replace/2da4beb386509b77.compute.tuavs',
        'shaders/replace/2dc364df5d3278b8.compute.hlsl',
        'shaders/replace/488b12f581b37bfc.compute.cbvs',
        'shaders/replace/488b12f581b37bfc.compute.hlsl',
        'shaders/replace/488b12f581b37bfc.compute.srvs',
        'shaders/replace/488b12f581b37bfc.compute.tsrvs',
        'shaders/replace/488b12f581b37bfc.compute.tuavs',
        'shaders/replace/48e74d16cbfa45e3.pixel.cbvs',
        'shaders/replace/48e74d16cbfa45e3.pixel.hlsl',
        'shaders/replace/48e74d16cbfa45e3.pixel.srvs',
        'shaders/replace/48e74d16cbfa45e3.pixel.tsrvs',
        'shaders/replace/4e816e1ef600ddcf.compute.hlsl',
        'shaders/replace/577248728544d74b.compute.cbvs',
        'shaders/replace/577248728544d74b.compute.hlsl',
        'shaders/replace/577248728544d74b.compute.srvs',
        'shaders/replace/577248728544d74b.compute.tsrvs',
        'shaders/replace/577248728544d74b.compute.tuavs',
        'shaders/replace/6d7fe7745ab9c6d8.compute.hlsl',
        'shaders/replace/8bbcbda6008eaa37.compute.cbvs',
        'shaders/replace/8bbcbda6008eaa37.compute.hlsl',
        'shaders/replace/8bbcbda6008eaa37.compute.srvs',
        'shaders/replace/8bbcbda6008eaa37.compute.tsrvs',
        'shaders/replace/8bbcbda6008eaa37.compute.tuavs',
        'shaders/replace/915ed81ea580a276.compute.cbvs',
        'shaders/replace/915ed81ea580a276.compute.hlsl',
        'shaders/replace/915ed81ea580a276.compute.srvs',
        'shaders/replace/915ed81ea580a276.compute.tsrvs',
        'shaders/replace/915ed81ea580a276.compute.tuavs',
        'shaders/replace/96ccb14ef981fd85.compute.hlsl',
        'shaders/replace/982f3cccd5c04294.compute.cbvs',
        'shaders/replace/982f3cccd5c04294.compute.hlsl',
        'shaders/replace/982f3cccd5c04294.compute.srvs',
        'shaders/replace/982f3cccd5c04294.compute.tsrvs',
        'shaders/replace/982f3cccd5c04294.compute.tuavs',
        'shaders/replace/a9a0b814cd938ec0.pixel.cbvs',
        'shaders/replace/a9a0b814cd938ec0.pixel.hlsl',
        'shaders/replace/a9a0b814cd938ec0.pixel.srvs',
        'shaders/replace/a9a0b814cd938ec0.pixel.tsrvs',
        'shaders/replace/b1eb5db361c10621.compute.hlsl',
        'shaders/replace/d9978c76c746d809.compute.cbvs',
        'shaders/replace/d9978c76c746d809.compute.hlsl',
        'shaders/replace/d9978c76c746d809.compute.srvs',
        'shaders/replace/d9978c76c746d809.compute.tsrvs',
        'shaders/replace/d9978c76c746d809.compute.tuavs',
        'shaders/replace/dbdbf36298727135.compute.hlsl',
        'shaders/replace/fd46520032208bed.compute.cbvs',
        'shaders/replace/fd46520032208bed.compute.hlsl',
        'shaders/replace/fd46520032208bed.compute.srvs',
        'shaders/replace/fd46520032208bed.compute.tsrvs',
        'shaders/replace/fd46520032208bed.compute.tuavs',
        'shaders/replace/gather_classified.hlsli',
        'shaders/replace/gather_classified_burst.hlsli',
        'shaders/replace/tiled_lighting.hlsli',
        'shaders/seaglass/polka/34d88edf583f3778.compute.cbvs',
        'shaders/seaglass/polka/34d88edf583f3778.compute.hlsl',
        'shaders/seaglass/polka/34d88edf583f3778.compute.tsrvs',
        'shaders/seaglass/polka/34d88edf583f3778.compute.tuavs',
        'shaders/seaglass/ray-bins/2809db6c31de483d.compute.hlsl',
        'shaders/seaglass/ray-bins/9d1d228b02e56a96.compute.hlsl',
        'shaders/seaglass/ray-bins/ray_bin_offsets.hlsli',
        'shaders/seaglass/ray-bins/view_heap_layout.hlsli',
        'shaders/seaglass/steady/191ecaed66eea3b1.compute.hlsl',
        'shaders/seaglass/steady/ab5455fc6abb804f.compute.hlsl',
        'shaders/seaglass/steady/view_heap_layout.hlsli',
        'shaders/seaglass/sun/ab5455fc6abb804f.compute.hlsl',
        'shaders/seaglass/sun/view_heap_layout.hlsli',
        'shaders/smooth/b1eb5db361c10621.compute.hlsl'
    )
    if ($Relative -cne 'Cargo.lock' -and $Relative -cnotin $shaderPaths -and
        ($Relative -cnotmatch '\A(?:apps/larp|crates/larp-(?:core|formats|game|gpu|hle|loader|overlay|shader|ultrawide))/(?:[a-z][a-z0-9_]*/)*(?:[a-z][a-z0-9_]*\.rs|Cargo\.toml)\z' -or
        $Relative -match '(?:^|/)(?:con|nul|prn|aux|com[0-9]|lpt[0-9])(?:/|\.|$)')) {
        throw "Unexpected source path in patch: $Relative"
    }
    $path = $root
    $parts = $Relative.Split('/')
    for ($n = 0; $n -lt $parts.Length - 1; $n++) {
        $path = [IO.Path]::Combine($path, $parts[$n])
        Assert-DeltaEntry $path $true
    }
    $leaf = $parts[-1]
    $target = [IO.Path]::Combine($path, $leaf)
    if ($NewFile) {
        if ([IO.Directory]::GetFileSystemEntries($path, $leaf).Length -ne 0) {
            throw "A new file already exists: $Relative"
        }
    } else {
        Assert-DeltaEntry $target $false
    }
    return $target
}

$root = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($SourceRoot)
$patchPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Patch)
foreach ($path in @($root, $patchPath)) {
    if ($path -notmatch '\A[A-Za-z]:\\[^:]+\z') { throw 'Use local source and patch paths.' }
    $parent = [IO.Directory]::GetParent($path)
    while ($null -ne $parent) {
        Assert-DeltaEntry $parent.FullName $true
        $parent = $parent.Parent
    }
}
Assert-DeltaEntry $root $true
Assert-DeltaEntry $patchPath $false
Assert-DeltaEntry ([IO.Path]::Combine($root, '.larp-root')) $false
$manifest = [IO.Path]::Combine($root, 'Cargo.toml')
Assert-DeltaEntry $manifest $false
if ([IO.Directory]::GetFileSystemEntries($root, '.git').Length -or
    [IO.Directory]::GetFileSystemEntries($root, 'target').Length -or
    [IO.FileInfo]::new($manifest).Length -gt 65536 -or
    (Get-DeltaDigest ([IO.File]::ReadAllBytes($manifest))) -cne $expectedManifest) {
    throw 'Expected a fresh upstream source archive in a dedicated build folder.'
}
if ([IO.FileInfo]::new($patchPath).Length -gt 8MB) { throw 'Unexpected patch size.' }
$bytes = [IO.File]::ReadAllBytes($patchPath)
if ((Get-DeltaDigest $bytes) -cne $expectedPatch) {
    throw 'The Seaglass patch failed verification. Restore the original file with unchanged line endings.'
}

# Split only at LF. Some deleted upstream lines contain a literal CR.
$lines = $utf8.GetString($bytes).Split($lf)
$end = $lines.Length - 1
if ($lines[$end] -cne '') { throw 'Truncated patch.' }
$plan = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::OrdinalIgnoreCase)
$i = 0
while ($i -lt $end) {
    if ($lines[$i++] -cnotmatch '\Adiff --git a/([^ ]+) b/\1\z') { throw "Invalid file header at line $i." }
    $relative = $Matches[1]
    $new = $lines[$i] -ceq 'new file mode 100644'
    if ($new) { $i++ }
    if ($lines[$i++] -cnotmatch '\Aindex ([0-9a-f]{40})\.\.([0-9a-f]{40})( 100644)?\z') {
        throw "Invalid blob index for $relative"
    }
    $baseId = $Matches[1]
    $resultId = $Matches[2]
    $oldHeader = "--- a/$relative"
    if ($new) { $oldHeader = '--- /dev/null' }
    if (($new -ne ($baseId -ceq ('0' * 40))) -or ($new -eq $Matches.ContainsKey(3)) -or
        $lines[$i++] -cne $oldHeader -or $lines[$i++] -cne "+++ b/$relative") {
        throw "Invalid file mode or inconsistent paths for $relative"
    }
    $target = Get-DeltaTarget $relative $new
    $original = @('')
    if (!$new) {
        if ([IO.FileInfo]::new($target).Length -gt 4MB) { throw "Unexpected size for $relative" }
        $bytes = [IO.File]::ReadAllBytes($target)
        if ((Get-DeltaDigest $bytes -GitBlob) -cne $baseId) { throw "Source version mismatch: $relative" }
        $original = $utf8.GetString($bytes).Split($lf)
        if ($original[-1] -cne '') { throw "Expected a complete final line in $relative" }
    }
    $oldCount = $original.Length - 1
    $cursor = 0
    $result = [Collections.Generic.List[string]]::new()
    $hunks = 0
    while ($i -lt $end -and !$lines[$i].StartsWith('diff --git ')) {
        if ($lines[$i++] -cnotmatch '\A@@ -([0-9]+),([0-9]+) \+([0-9]+),([0-9]+) @@(?: .*)?\z') {
            throw "Malformed hunk at line $i in $relative"
        }
        $hunks++
        $take = [int]$Matches[2]
        $give = [int]$Matches[4]
        $start = [int]$Matches[1] - [int]($take -gt 0)
        $next = [int]$Matches[3] - [int]($give -gt 0)
        if ($start -lt $cursor -or $start + $take -gt $oldCount -or
            $next -ne $result.Count + $start - $cursor) { throw "Bad hunk range in $relative" }
        while ($cursor -lt $start) { $result.Add($original[$cursor++]) }
        while ($cursor -lt $start + $take -or $result.Count -lt $next + $give) {
            $line = $lines[$i++]
            if (!$line.Length -or ' +-'.IndexOf($line[0]) -lt 0) { throw "Bad patch line $i in $relative" }
            $body = $line.Substring(1)
            if ($line[0] -ne '+') {
                if ($cursor -ge $start + $take -or ![string]::Equals($original[$cursor], $body, [StringComparison]::Ordinal)) {
                    throw "Mismatched context at patch line $i in $relative"
                }
                $cursor++
            }
            if ($line[0] -ne '-') {
                if ($result.Count -ge $next + $give) { throw "Hunk too long in $relative" }
                $result.Add($body)
            }
        }
    }
    if (!$hunks) { throw "Missing hunks for $relative" }
    while ($cursor -lt $oldCount) { $result.Add($original[$cursor++]) }
    $result.Add('')
    $updated = $utf8.GetBytes([string]::Join([string]$lf, $result.ToArray()))
    if ((Get-DeltaDigest $updated -GitBlob) -cne $resultId) { throw "Result mismatch for $relative" }
    $plan.Add($relative, @{ Target = $target; New = $new; Bytes = $updated })
}
if ($plan.Count -ne 315) { throw 'Incomplete source patch.' }

# Do not touch the extracted tree until all preimages and results check out.
# Publish via same-directory moves to avoid following or truncating existing links.
foreach ($entry in $plan.Values) {
    $temp = [IO.Path]::Combine([IO.Path]::GetDirectoryName($entry.Target), [IO.Path]::GetRandomFileName())
    $stream = [IO.File]::Open($temp, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
    try {
        try { $stream.Write($entry.Bytes, 0, $entry.Bytes.Length) } finally { $stream.Dispose() }
        if ($entry.New) { [IO.File]::Move($temp, $entry.Target) }
        else { [IO.File]::Replace($temp, $entry.Target, [NullString]::Value) }
    } finally {
        if ([IO.File]::Exists($temp)) { [IO.File]::Delete($temp) }
    }
}
Write-Verbose "Verified and applied all $($plan.Count) Seaglass source changes."

# SPDX-License-Identifier: GPL-3.0-or-later
# Build the Fast shadow variants in a private, newly staged renderer pack.
# Inputs are the caller's verified v0.8.1 tree and its compiled stock pack.
# Only identifiers and digests are distributed here. No embedded shader source.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$SourceRoot,
    [Parameter(Mandatory=$true)][string]$Pack,
    [Parameter(Mandatory=$true)][string]$Dxc
)
Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'

# Program ID, sites, LF input SHA-256, LF rewrite SHA-256, reference DXIL SHA-256.
$manifest = @'
1250dc0656b3c091 36 8B02727ECD55FBF58A909B3513A8171705503FEE7C98567939123DF4B51B74A5 BA931D1488F084362A3A006F1565E897DBD8BA6C08BDFDE3EC08B50DDAD5029C 0861665B88A0ACD98821FAAD253BD4E830EEE6156CE1B21965C19FF61DA0FF95
221925bf9ed4e06e 6 4F2F1F3DE6D1E2BF1A9B5C22735DB160117EAC4DBD8C5A9450C9D88BD4B99FA5 CA1899B80D1D2E2E6B3911A9FC2E6E8B84D7D3DB1DF37D50F68129B2C6C68373 45ECA8B24975DD85AB422E4924F3A556A818DBF54699F5F5DA33689FCA8237F2
22f3f0f74693bff9 6 EDA78EC07AE88CFCA2825FFA881C41A4BD1E4EDFBC182341BECAF038ED3AA30A 669943DA375CFDC3DFDDE336C5B754843A89E7C704BB0C876C0089B483D9C067 66FC996EC855D38B7516E0B1CA719BB130656E098BA139A25629D970C41F8EC3
534b3645dd344ab2 12 83E6DADDDACF28D07E15B2845D604212DD40E63002C7C3E342961785B573B65F 6B58F52B6AAE7EADE042A15E7DBFEBD431A9D71D5F9C65088FD568C4EC38A9DE 0471BE03DA3D20C37DBF9A5377B0CDC903A2D36EE875C495F4E0455CBFEFF319
7ec122fc9eedf367 18 6E688F57C889D01B2DBE4BD12F92BA5A699E076993EDBA1669A73B9437DF4C24 9CE74C1D96CF13B5B1FA8DBA26F91B606AA38BDD686BF9E9F6DD35DBFED0863A C714290E9D19F5B68752F3B4FAA84151F52458D4997825F6DB8EFF633235AD5D
813783478ebb80e6 12 AE0797E8B6C966A05B490164A1017CF545396FA5D0C92279E17D08DC3FBCEEDB 1D65DED734C21460BFB67C161E7064F50C7030A80954A9714F17F75727BE1810 5A474F101DE0D8C998008F5BC69958E778B1A1EDA29CA1BAE7F23FE886659E41
881646f629ed5b13 4 12DEFE35F7CE8DD4C81ED088813DBECA07E7A6CD59D9B4B9132461A3194FD28B 7756893E5C0046DDCED6096CED08735D1A52463D563EA331F629222AA8C5A296 93440273A10434F2CB24A1C84C0CF87111D8E5B759F7822DD2D7E804366A78FF
9701445db7a7e2f9 2 D10A3C694687EE8315609DCCF1286953558C18E08E3D41400C553C67454F1ECD 5A1CF37720DE2E9FCDEA05D0E7E9AAC3DE5855820D12EA16F43946978A2853E4 0BBBE41901828365DE1B02671E6F879F2390D80F737DD0B7BAB624531869AFD5
9ad3577822ed8af2 6 1181514C1879E246AFB381D876ABD3F733DE71E6F189C3A566D445AD7E28CBC0 3C3444E17EF90C7E473801A965DD4880DAE3E280AE46B8138C5909B1C9E8A8EC B10CDF9AD625F6E16A892ECF7CD8FB99127C1815613BE7DD4E02EA62C03628EE
a96bb7e19625fc8d 4 5D9CFA082ECCCCB6942010BB6741CC25E54BF2142A341C0A4B8FCF04D5D34135 FA10B330865BC249B14619C4864EEDDDF5F0132BAAD70867EF52CE0BF707537C 9B7A38C3935AF8CF62E6B4DF9C870863A44C667F7635F319933822D6E6B84ABC
b1e1f8b58b12a8bb 4 ECC7508A08B3C29D51959FE90098AF3FF6186DB4F3B913DF5DCA4AE9AA970F78 1AADE142BD55EAADE70784AFEA5C41117705CED10F4AE4AC112575C8DB1C617A 291438429C4F8ADAFAAA4CFB0CE844ECEB2C2E95393D88CC2CA1EAC162C4F01A
d50c03da6d935d87 6 CE73F82733ED67D4B3BE4913395CE8799AB0BAEB62DA523488DCCC90B27B8915 FACAA14E61C1317426CAAC4E0C932BF29FAE7A5E2357C9BB138B9CF233293CB9 59621F69C64970D284C18901CAEA14420D0785CA87070AAA25E1CCDDE7A531C7
f656e96a62bb116b 2 43802E94B86270BB8C18F0B37C8EAF8971D1A5DB5F1D3D85A425B01FE353AA5D B7BF0BF149DD69BE4034C193D28590CE96AE22DEA678E7E9EF2DCAA2A189A46E E92174CB69B241792BF26C3577F0B8EA21D5F01A6816FD1F7DF94C281555ACEA
fb515ca95d694c18 36 BBA75368D553A3FB5F4D8DB30EC92F6B547D55FF4F0B1548F1E1F071EBF18F11 7A13083F9D89977164201DAD5A5EB82A4384910AF815C5D994FECC0339E22DDC 016AD8C7EF0ACEFFAFFB62074565878AC91CFF2E7E8C12504A12306B0DCA9FE5
ffd9788ba9fec033 36 D2B79FFB9EEC74D366844CE1A170BA22A0774661110B64CAA441775F38B747F2 89E253BD4101F08E1E7D2A6699034FB161D5CA9AB4EB317231F98B98FDF9AC5F 5D62B9DA7C87BEE78C705CC1E7A590C20FAFFB61700CE2A65B09104D9B009D5D
'@

function Get-ShadowPath([string]$Path, [bool]$Folder) {
    $file = Get-Item -LiteralPath $Path -Force
    if ($file.PSProvider.Name -ne 'FileSystem' -or $file.PSIsContainer -ne $Folder -or
        ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Expected a plain local path for the shadow build ($Path)."
    }
    return $file.FullName
}

$packPath = Get-ShadowPath $Pack $true
$sourcePath = Get-ShadowPath (Join-Path $SourceRoot 'shaders\replace') $true
$compiler = Get-ShadowPath $Dxc $false
if ($sourcePath -eq $packPath) { throw 'Use an independent output pack.' }
$utf8 = New-Object System.Text.UTF8Encoding($false, $true)
$hash = [Security.Cryptography.SHA256]::Create()
function Get-ShadowTextHash([string]$Text) {
    return [BitConverter]::ToString($hash.ComputeHash($utf8.GetBytes($Text))).Replace('-', '')
}
function Get-ShadowFileHash([string]$Path) {
    $stream = [IO.File]::OpenRead($Path)
    try { return [BitConverter]::ToString($hash.ComputeHash($stream)).Replace('-', '') }
    finally { $stream.Dispose() }
}

# Each approved conversion prepares the low half, prepares the high half,
# then immediately reads only the high 16 bits of the packed pair.
# Remove the low calculation. Retain the high operand verbatim, including
# sign and rounding, plus any unrelated instructions between it and the pack.
# Match only the two reviewed layouts. Both whole-source hashes must pass.
$pair = [regex](
    '(?m)^[ \t]*uint \w+ = asuint\((?<sample>\w+)\.x\);\n(?:[^\n]*\n){9}' +
    '(?<retain>[ \t]*uint \w+ = asuint\(\k<sample>\.y\);\n(?:[^\n]*\n){9,14}?)' +
    '(?<left>[ \t]*uint \w+ = )[^\n]*? \| (?<hi>\({4}[^\n]*) << 16u\)\) >> 16u\)(?<end> & 65535u;)'
)
$substitution = '${retain}${left}${hi})${end}'

# A different SDK may encode identical operations into different containers.
$compilerLib = Join-Path (Split-Path -LiteralPath $compiler) 'dxcompiler.dll'
$isReference = (Get-ShadowFileHash $compiler) -eq '073A5D88B2643622905677EF463D1CA3D4DCC7AE4A8295431D36377A57E599D8' -and
    [IO.File]::Exists($compilerLib) -and
    (Get-ShadowFileHash $compilerLib) -eq '495033935C058FC6D318AC257AFDFA910795BF41B7E5BA905A0E7191DC8BD4FA'

$scratch = Join-Path $packPath ('.build-' + [Guid]::NewGuid().ToString('N'))
[void](New-Item -Path $scratch -ItemType Directory)
$done = @()
$removeScratch = $true
try {
    $queue = @()
    foreach ($record in ($manifest -split '\r?\n')) {
        $id, $sites, $before, $after, $expected = $record -split ' '
        if ($id -cnotmatch '^[0-9a-f]{16}$') { throw 'Invalid shadow manifest.' }
        $inputName = "$id.compute.hlsl"
        $outputName = "$id.compute.dxil"
        $inputPath = Get-ShadowPath (Join-Path $sourcePath $inputName) $false
        $target = Get-ShadowPath (Join-Path $packPath $outputName) $false
        $text = [IO.File]::ReadAllText($inputPath, $utf8).Replace(([string][char]13 + [char]10), [string][char]10)
        if ((Get-ShadowTextHash $text) -ne $before -or $pair.Matches($text).Count -ne [int]$sites) {
            throw "Unexpected source or conversion count for $id. Check the upstream revision."
        }
        $revised = $pair.Replace($text, $substitution)
        if ((Get-ShadowTextHash $revised) -ne $after) { throw "Rewrite check failed for $id." }
        $local = Join-Path $scratch $inputName
        [IO.File]::WriteAllText($local, $revised, $utf8)
        $queue += [pscustomobject]@{
            Name=$id; InputFile=$local; OutputFile=(Join-Path $scratch $outputName)
            Expected=$expected; Target=$target; Original=(Get-ShadowFileHash $target)
            Backup=(Join-Path $scratch "$id.previous")
        }
    }
    if ($queue.Count -ne 15) { throw 'Incomplete shadow manifest.' }

    $different = 0
    foreach ($job in $queue) {
        Write-Verbose "Building shadow $($job.Name)"
        & $compiler -nologo -T cs_6_6 -E main -HV 2021 -O3 -Qstrip_reflect $job.InputFile -Fo $job.OutputFile
        if ($LASTEXITCODE -ne 0 -or ![IO.File]::Exists($job.OutputFile)) {
            throw "Shadow compilation failed for $($job.Name)."
        }
        $actual = Get-ShadowFileHash $job.OutputFile
        if ($actual -ne $job.Expected) {
            if ($isReference) { throw "Unexpected Fast shader digest for $($job.Name)." }
            $different++
            Write-Verbose "Alternate SDK output for $($job.Name) is $actual, reference is $($job.Expected)."
        }
    }
    if ($different) {
        Write-Warning "$different of 15 DXIL files differ with this compiler. All source rewrites verified. Use the reference DXC 1.9.2602.17 for reproducible bytes."
    }

    # All validations and compilations have completed. Save originals on
    # the same volume so a failed replacement can roll back prior steps.
    try {
        foreach ($job in $queue) {
            if ((Get-ShadowFileHash (Get-ShadowPath $job.Target $false)) -ne $job.Original) {
                throw "Output pack changed during compilation for $($job.Name)."
            }
            [IO.File]::Replace($job.OutputFile, $job.Target, $job.Backup)
            $done += $job
        }
    } catch {
        $failure = $_
        foreach ($job in $done) {
            try { [IO.File]::Replace($job.Backup, $job.Target, $job.OutputFile) }
            catch { $removeScratch = $false }
        }
        if (!$removeScratch) { Write-Warning "Rollback incomplete. Backups retained in $scratch" }
        throw $failure
    }
    Write-Host "Built 15 Fast shadow shaders. $($queue.Count - $different) match the reference DXIL hashes."
} finally {
    $hash.Dispose()
    if ($removeScratch) {
        # Only clean the files named by this manifest in this private folder.
        foreach ($record in ($manifest -split '\r?\n')) {
            $id = ($record -split ' ')[0]
            if ($id -cmatch '^[0-9a-f]{16}$') {
                foreach ($suffix in '.compute.hlsl', '.compute.dxil', '.previous') {
                    [IO.File]::Delete((Join-Path $scratch ($id + $suffix)))
                }
            }
        }
        [IO.Directory]::Delete($scratch)
    }
}

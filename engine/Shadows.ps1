# SPDX-License-Identifier: GPL-3.0-or-later
# Build the Fast shadow variants in a private, newly staged renderer pack.
# Inputs are the caller's patched VODKA v0.9.1 tree and its compiled stock pack.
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
1250dc0656b3c091 36 248D08BD7CD1AD1937982BDD19EE291D99932F08C98D79B60839D011E3852B93 0B05EA8EF1B28C3D19E0835C02DB5F8AC8378CF970661598CF4552F82EAECEC9 CA4DE66A094499F730ADA7F1E57E4A40F841782A2C86AA66312C0B3551B00932
221925bf9ed4e06e 6 F3C063F6A9BD7BD4F44A72EEA0EEEB548E33F30CAD6DA72BC4F43BEB54366D6A A2E289D4AF78DF267B6FE65FB8254935FC9F3F3F1D6244DCF7F42C5DE249DAC9 659358A2EB24505524E3082FB4487108BF3A77727C21E830865645D056B380A4
22f3f0f74693bff9 6 4D89A5EEECDC117919DAA6E0185A3414082A2F227E41728B49FB0804E95058DA B740F8029A6FF5517A98ED20E60E1C7F5AD497850F26A28B01D03D5BCA0404F5 8A7AE0EF1637304642FCAFCF490683F65499FDDEEEC5F9E97201464F95566CB2
534b3645dd344ab2 12 A68ADC9BBD92F9B11188328AE8ACE114FDC3068A8EBB7ABE9E64FEB13174682A 42E939EC8DA8575D4EEA6EC4B6AE181152450888A467806B66A3D357A3EB34BA 25069D738F3609815F48FC5ADB66C7570F52CA37613A8F8218BE68B124ED87C4
7ec122fc9eedf367 18 22758AC68CC9D6DAC3001A5E2200AF6D7FF3CF8B0E7AE7B8144BA20346F07766 F2DB32BDFC80CC60D5AEF5B708142CF2443DAE3A4548217065E885BC8980ADCE 819139D28557718DF17DFB23E368399D1E704ABB65DAB2E51ABDA649FCC2C4A0
813783478ebb80e6 12 874F7A13965FB2752E255EF70E74E80AF1D4A1579FBBF5B9704B6D5E49A6062A CD30552EE48F14ED1D1DFDE3B17CC6694DE908C6F837066229F1A7FE38E9ADF2 7AAA244A1CF9E5E53CFC6CB9DA302DD42F9C1CE743E16A3EB1CC51614D097D37
881646f629ed5b13 4 12DEFE35F7CE8DD4C81ED088813DBECA07E7A6CD59D9B4B9132461A3194FD28B 7756893E5C0046DDCED6096CED08735D1A52463D563EA331F629222AA8C5A296 93440273A10434F2CB24A1C84C0CF87111D8E5B759F7822DD2D7E804366A78FF
9701445db7a7e2f9 2 D10A3C694687EE8315609DCCF1286953558C18E08E3D41400C553C67454F1ECD 5A1CF37720DE2E9FCDEA05D0E7E9AAC3DE5855820D12EA16F43946978A2853E4 0BBBE41901828365DE1B02671E6F879F2390D80F737DD0B7BAB624531869AFD5
9ad3577822ed8af2 6 1181514C1879E246AFB381D876ABD3F733DE71E6F189C3A566D445AD7E28CBC0 3C3444E17EF90C7E473801A965DD4880DAE3E280AE46B8138C5909B1C9E8A8EC B10CDF9AD625F6E16A892ECF7CD8FB99127C1815613BE7DD4E02EA62C03628EE
a96bb7e19625fc8d 4 5D9CFA082ECCCCB6942010BB6741CC25E54BF2142A341C0A4B8FCF04D5D34135 FA10B330865BC249B14619C4864EEDDDF5F0132BAAD70867EF52CE0BF707537C 9B7A38C3935AF8CF62E6B4DF9C870863A44C667F7635F319933822D6E6B84ABC
b1e1f8b58b12a8bb 4 ECC7508A08B3C29D51959FE90098AF3FF6186DB4F3B913DF5DCA4AE9AA970F78 1AADE142BD55EAADE70784AFEA5C41117705CED10F4AE4AC112575C8DB1C617A 291438429C4F8ADAFAAA4CFB0CE844ECEB2C2E95393D88CC2CA1EAC162C4F01A
d50c03da6d935d87 6 CE73F82733ED67D4B3BE4913395CE8799AB0BAEB62DA523488DCCC90B27B8915 FACAA14E61C1317426CAAC4E0C932BF29FAE7A5E2357C9BB138B9CF233293CB9 59621F69C64970D284C18901CAEA14420D0785CA87070AAA25E1CCDDE7A531C7
f656e96a62bb116b 2 43802E94B86270BB8C18F0B37C8EAF8971D1A5DB5F1D3D85A425B01FE353AA5D B7BF0BF149DD69BE4034C193D28590CE96AE22DEA678E7E9EF2DCAA2A189A46E E92174CB69B241792BF26C3577F0B8EA21D5F01A6816FD1F7DF94C281555ACEA
fb515ca95d694c18 36 53399305666ABAB22C672DC712A0216DF7D46071C9FB59AF4598BEBC12F5C9B9 9F450529FF5C32C45AA092E043D269B2A1BF0352EF216E633C712CF09B654A32 A86C90BBB95A8527C5130AEFA892420C2D6B7FE943D052A2B219096B0DF4CF06
ffd9788ba9fec033 36 BF0A16E46CC03F7E7FB1E55CC48D2A0FAECB1D4B31458B41BBC22DFF54B577E8 3009490082B6B624A854436B621FAB7E36A6AA96E95982012485871BB7250E48 12653C0537ED040D165AFB5DE3971D9D5100350965BF803D3845CF3E89B4B29D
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
# The wide-tile addressing in eight inputs is outside these conversions.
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

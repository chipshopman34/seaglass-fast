# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param(
    [string]$Root = (Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'SeaglassLauncher\Fast088-v1'),
    [switch]$OfferInstall,
    [switch]$OfflineBuild
)
$ErrorActionPreference = 'Stop'
# Called in its own PowerShell process. Game locations never enter this script.
$Root = [IO.Path]::GetFullPath($Root)
if ($Root -notmatch '^[A-Za-z]:\\' -or $Root.Length -gt 113) { throw 'Use a short local build folder.' }
$target = Join-Path $Root 'renderer'
$pending = Join-Path $Root 'prepared'
$version = 'seaglass-fast-088-v1'
function Test-ManagedRenderer([string]$folder) {
    $id = Join-Path $folder 'build.txt'
    $binary = Join-Path $folder 'vodka.exe'
    if (!(Test-Path -LiteralPath $binary -PathType Leaf) -or !(Test-Path -LiteralPath $id -PathType Leaf)) { return $false }
    $lines = [IO.File]::ReadAllLines($id)
    return ($lines.Length -eq 2 -and $lines[0] -ceq $version -and $lines[1] -eq (Get-FileHash -LiteralPath $binary).Hash)
}
function Install-VendorFiles([string]$folder) {
    $script = Join-Path $folder 'get-runtimes.ps1'
    if ((Get-FileHash -LiteralPath $script).Hash -ne 'BA11AD8E0DF025809F53A8430F3A46BA0D16D83BB72892432857B888B22389D2') {
        throw 'Runtime installer did not match the reviewed release.'
    }
    # Explicit list. Never use the upstream defaults or third-party relays.
    & $script -Destination $folder -Components 'D3D12,SDL3,DLSS,Streamline,DLSSRR,FSR,XeSS'
}
function New-LocalRenderer([string]$scratch) {
    Write-Host '[1/5] Checking Windows build tools and Rust...'
    $tools = & "$PSScriptRoot\Toolchain.ps1" -OfferInstall:$OfferInstall
    Write-Host '[2/5] Verifying source and applying Seaglass Fast...'
    & "$PSScriptRoot\Source.ps1" -Root $scratch -Offline:$OfflineBuild -Dxc $tools.Dxc
    $src = Join-Path $scratch 'src'
    $env:DXC = $tools.Dxc
    $env:CARGO_TARGET_DIR = Join-Path $scratch 'build'
    $env:CARGO_PROFILE_RELEASE_DEBUG = '0'
    $env:VODKA_BUILD_ID = $version
    $env:CARGO_ENCODED_RUSTFLAGS = @('-C','target-cpu=x86-64-v3',"--remap-path-prefix=$src=seaglass","--remap-path-prefix=$env:USERPROFILE=home","--remap-path-prefix=$($env:USERPROFILE.Replace('\','/'))=home") -join [char]31
    $env:RAYON_NUM_THREADS = '3'
    $arguments = @("+$($tools.RustTarget)",'build','--release','--locked','--jobs','3','--message-format=short','-p','larp','--bin','vodka')
    if ($OfflineBuild) { $arguments += '--offline' }
    Write-Host '[3/5] Compiling the custom renderer. This can take several minutes.'
    Push-Location -LiteralPath $src
    try {
        & $tools.Cargo @arguments
        if ($LASTEXITCODE) { throw "Renderer build failed (Cargo $LASTEXITCODE)." }
    } finally { Pop-Location }
    Write-Host '[4/5] Preparing the Fast shader pack...'
    $built = Join-Path $scratch 'assembled'
    & "$PSScriptRoot\Assemble.ps1" -SourceRoot $src -Binary "$scratch\build\release\vodka.exe" -Destination $built -Dxc $tools.Dxc
    $digest = (Get-FileHash -LiteralPath "$built\vodka.exe").Hash
    [IO.File]::WriteAllLines("$built\build.txt", [string[]]@($version,$digest))
    [IO.Directory]::Move($built, $pending)
}
try {
    [void][IO.Directory]::CreateDirectory($Root)
    if ((Get-Item -LiteralPath $Root -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Use a regular folder.' }
    $lock = [IO.File]::Open("$Root\setup.lock",'OpenOrCreate','Write','None')
    try {
        $current = if ([IO.Directory]::Exists($target)) { $target } else { $pending }
        if (![IO.Directory]::Exists($current)) {
            $work = Join-Path $Root ('job-' + [Guid]::NewGuid().ToString('N').Substring(0,10))
            if (Test-Path -LiteralPath $work) { throw 'Unexpected build folder.' }
            [void][IO.Directory]::CreateDirectory($work)
            try {
                if ($OfflineBuild) { [IO.File]::Copy("$Root\upstream-source.zip", "$work\upstream-source.zip") }
                New-LocalRenderer $work
            } finally {
                $actual = (Resolve-Path -LiteralPath $work).Path
                if ($actual -eq $work -and [IO.Path]::GetDirectoryName($actual) -eq $Root -and
                    [IO.Path]::GetFileName($actual) -match '^job-[0-9a-f]{10}$' -and
                    !((Get-Item -LiteralPath $actual -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
                    Remove-Item -LiteralPath $actual -Recurse -Force -ErrorAction Continue
                }
            }
        }
        if (!(Test-ManagedRenderer $current)) { throw "Renderer check failed. Close the game and rename the folder $current to a unique backup name, then click Play again. Keep your separate data and cache folders." }
        if ($OfflineBuild) { Write-Host 'Offline build complete. Online setup is required to fetch runtime dependencies.'; return }
        Write-Host '[5/5] Checking and downloading signed or hash-verified publisher files...'
        Install-VendorFiles $current
        if ($current -eq $pending) { [IO.Directory]::Move($pending, $target) }
        Write-Host 'Seaglass Fast setup complete.'
    } finally { $lock.Dispose() }
} catch {
    $message = $_.Exception.Message
    [Console]::Error.WriteLine($message)
    if ($OfferInstall) {
        Add-Type -AssemblyName PresentationFramework
        [void][System.Windows.MessageBox]::Show($message + [Environment]::NewLine + 'Correct the issue and run setup again.', 'Seaglass setup stopped')
    }
    exit 1
}

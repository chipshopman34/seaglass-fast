# SPDX-License-Identifier: GPL-3.0-or-later
# The normal check is local only. Return the tools and the verified Rust target.
[CmdletBinding()]
param([switch]$OfferInstall)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$target = '1.98.1-x86_64-pc-windows-msvc'
$programs = [Environment]::GetFolderPath([Environment+SpecialFolder]::ProgramFilesX86)
$vsHelp = 'In Visual Studio Installer, install or modify Build Tools 2022. Select Desktop development with C++, MSVC x64/x86 tools and a current Windows 11 SDK including DXC. Finish setup and retry.'
$rustHelp = "Install Rustup for Windows from https://rustup.rs/ and open a new PowerShell window. Run 'rustup toolchain install $target --profile minimal --component rustfmt,clippy --no-self-update', then retry."

function Test-SeaglassMsvc {
    $finder = Join-Path $programs 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (!(Test-Path -LiteralPath $finder -PathType Leaf)) { return $false }
    $instances = @(& $finder -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath)
    if ($LASTEXITCODE -ne 0) { return $false }
    foreach ($instance in $instances) {
        $tools = Join-Path $instance 'VC\Tools\MSVC'
        foreach ($version in (Get-ChildItem -LiteralPath $tools -Directory -ErrorAction SilentlyContinue)) {
            $bin = Join-Path $version.FullName 'bin\Hostx64\x64'
            if ([IO.File]::Exists("$bin\cl.exe") -and [IO.File]::Exists("$bin\link.exe")) { return $true }
        }
    }
    return $false
}

function Find-SeaglassDxc {
    $key = 'HKLM:\SOFTWARE\Microsoft\Windows Kits\Installed Roots'
    $sdk = Get-ItemPropertyValue -LiteralPath $key -Name KitsRoot10 -ErrorAction SilentlyContinue
    if (!$sdk) { $sdk = Join-Path $programs 'Windows Kits\10' }
    $kits = Get-ChildItem -LiteralPath "$sdk\bin" -Directory -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '^10\.0\.\d+\.\d+$' } |
        Sort-Object { [Version]$_.Name } -Descending
    foreach ($kit in $kits) {
        $compiler = Join-Path $kit.FullName 'x64\dxc.exe'
        $lib = Join-Path "$sdk\Lib" $kit.Name
        if ([IO.File]::Exists($compiler) -and [IO.File]::Exists("$lib\um\x64\kernel32.lib") -and
            [IO.File]::Exists("$lib\ucrt\x64\ucrt.lib")) { return $compiler }
    }
}

function Find-SeaglassRustup {
    $root = $env:CARGO_HOME
    if (!$root) { $root = Join-Path $env:USERPROFILE '.cargo' }
    $path = Join-Path $root 'bin\rustup.exe'
    if ([IO.File]::Exists($path)) { return [IO.Path]::GetFullPath($path) }
    $tool = Get-Command rustup.exe -CommandType Application -ErrorAction SilentlyContinue
    if ($tool) { return $tool.Source }
}

function Find-SeaglassCargo([string]$Rustup) {
    if (!$Rustup) { return }
    # Invoking Cargo outside a prepared toolchain could trigger a download.
    # Query the installed list before asking Rustup about any components.
    $names = @(& $Rustup toolchain list)
    if ($LASTEXITCODE -ne 0 -or !($names -match ('^' + [regex]::Escape($target) + '(\s|$)'))) { return }
    $installed = @(& $Rustup component list --toolchain $target --installed)
    if ($LASTEXITCODE -ne 0) { return }
    foreach ($name in 'rustc','cargo','rust-std','rustfmt','clippy') {
        if ("$name-x86_64-pc-windows-msvc" -notin $installed) { return }
    }
    # On Windows rustup installs a cargo.exe proxy next to rustup.exe.
    $proxy = Join-Path (Split-Path -Parent $Rustup) 'cargo.exe'
    if ([IO.File]::Exists($proxy) -and
        (Get-FileHash -LiteralPath $proxy).Hash -eq (Get-FileHash -LiteralPath $Rustup).Hash) {
        return $proxy
    }
    throw "Cargo's Rustup proxy is missing or has been replaced. Repair Rustup, then retry. $rustHelp"
}

function Confirm-SeaglassInstall([string]$Message, [string]$HelpText) {
    if (!$OfferInstall -or ![Environment]::UserInteractive) { throw $HelpText }
    Add-Type -AssemblyName System.Windows.Forms
    $answer = [System.Windows.Forms.MessageBox]::Show(
        $Message, 'Seaglass build tools', 'YesNo', 'Question', 'Button2')
    if ($answer -ne [System.Windows.Forms.DialogResult]::Yes) { throw "Setup declined. $HelpText" }
}

function Install-SeaglassPrerequisite([string]$Package, [string]$Options, [string]$HelpText) {
    $manager = Get-Command winget.exe -CommandType Application -ErrorAction SilentlyContinue
    if (!$manager) { throw "WinGet is unavailable. $HelpText" }
    # Leave agreements, UAC, the installer UI and cancellation to the user.
    & $manager.Source install --id $Package --exact --source winget --interactive --no-upgrade --override $Options | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "WinGet exited with code $LASTEXITCODE. $HelpText" }
}

if (![Environment]::Is64BitOperatingSystem) { throw 'Seaglass requires 64-bit Windows.' }
$msvc = Test-SeaglassMsvc
$dxc = Find-SeaglassDxc
if (!$msvc -or !$dxc) {
    $missing = @()
    if (!$msvc) { $missing += 'MSVC x64' }
    if (!$dxc) { $missing += 'Windows SDK with x64 DXC and libraries' }
    $detail = "Missing $($missing -join ' and ')."
    Confirm-SeaglassInstall "$detail Open WinGet to install Microsoft Visual Studio 2022 Build Tools with the C++ workload and recommended Windows SDK? This downloads several GB, requires administrator approval and may need a restart. If Build Tools is already installed, use Visual Studio Installer to modify it." "$detail $vsHelp"
    Install-SeaglassPrerequisite 'Microsoft.VisualStudio.2022.BuildTools' '--wait --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended' $vsHelp
    $dxc = Find-SeaglassDxc
    if (!(Test-SeaglassMsvc) -or !$dxc) { throw $vsHelp }
}

$rustup = Find-SeaglassRustup
$cargo = Find-SeaglassCargo $rustup
if (!$cargo) {
    $action = if ($rustup) { 'Use your existing Rustup' } else { 'Install Rustup with WinGet and use it' }
    Confirm-SeaglassInstall "$action to add Rust $target, Cargo, rustfmt and Clippy? Allow about 2 GB of disk space. This downloads tools for your account and normally needs no administrator access. A new Rustup installation can add Cargo to your PATH. Existing default toolchains are left alone." "Missing Rust tools. $rustHelp"
    if (!$rustup) {
        Install-SeaglassPrerequisite 'Rustlang.Rustup' '--profile minimal --default-toolchain none' $rustHelp
        $rustup = Find-SeaglassRustup
        if (!$rustup) { throw $rustHelp }
    }
    & $rustup toolchain install $target --profile minimal --component 'rustfmt,clippy' --no-self-update | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Rustup exited with code $LASTEXITCODE. $rustHelp" }
    $cargo = Find-SeaglassCargo $rustup
    if (!$cargo) { throw $rustHelp }
}
[pscustomobject]@{ Cargo = $cargo; Dxc = $dxc; RustTarget = $target }

# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param([string]$Luau = "luau.exe")
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$mock = [IO.File]::ReadAllText("$PSScriptRoot\Mock.luau")
$template = [IO.File]::ReadAllText("$root\src\FreeRoam.luau")
foreach ($traffic in 'false','true') {
    foreach ($police in 'false','true') {
        $scriptText = $template.Replace('local TRAFFIC_ENABLED = false',"local TRAFFIC_ENABLED = $traffic").Replace('local POLICE_ENABLED = false',"local POLICE_ENABLED = $police")
        $cases = @('Toggles')
        if ($traffic -eq 'true' -and $police -eq 'true') { $cases += @('Scenarios','Faults') }
        foreach ($case in $cases) {
            $body = [IO.File]::ReadAllText("$PSScriptRoot\$case.luau")
            $temp = Join-Path ([IO.Path]::GetTempPath()) ('seaglass-' + [Guid]::NewGuid().ToString('N') + '.luau')
            $lines = @($mock, "local EXPECT_TRAFFIC, EXPECT_POLICE = $traffic, $police", 'local function loadScript()', $scriptText, 'end', 'loadScript()', $body)
            [IO.File]::WriteAllLines($temp, $lines)
            try {
                & $Luau $temp
                if ($LASTEXITCODE) { throw "$case failed." }
            } finally { [IO.File]::Delete($temp) }
        }
    }
}

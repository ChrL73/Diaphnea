# SPDX-FileCopyrightText: 2027 Christophe LEFEBVRE <https://github.com/ChrL73>
# SPDX-License-Identifier: AGPL-3.0-only

param(
    [Parameter(Mandatory = $true)]
    [string]$Request,

    [string]$OutputPath = "I:\P\tmp\map.svg",

    [string]$Configuration = "Debug"
)

$server = Join-Path $PSScriptRoot "..\..\x64\$Configuration\MapServer.exe"

$OutputEncoding = [System.Text.UTF8Encoding]::new($false)
$previousEncoding = [Console]::OutputEncoding
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

Push-Location $PSScriptRoot

try {
    $responses = $Request | & $server softExit

    if ($LASTEXITCODE -ne 0) {
        throw "MapServer exited with code $LASTEXITCODE"
    }

    $svgCreated = $false

    foreach ($response in $responses) {
        if ($response -match '^svg\s+\S+\s+9\s+(.+)$') {
            $json = $Matches[1]
            $svg = (ConvertFrom-Json -InputObject $json).svg

            [System.IO.File]::WriteAllText(
                $OutputPath, $svg, [System.Text.Encoding]::UTF8)

            $svgCreated = $true
            Write-Host "SVG file created: $OutputPath"
        }
        else {
            Write-Host $response
        }
    }

    if (-not $svgCreated) {
        Write-Warning "No SVG response received."
    }
}
finally {
    Pop-Location
    [Console]::OutputEncoding = $previousEncoding
}
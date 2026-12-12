[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'WordArchitecture.ps1')
$temporaryRoot = Join-Path ([System.IO.Path]::GetTempPath()) (
    'PersianProofreader-PeArchitecture-' + [Guid]::NewGuid().ToString('N')
)
New-Item -ItemType Directory -Path $temporaryRoot -Force | Out-Null

function New-TestPeFile {
    param(
        [string]$Path,
        [UInt16]$Machine
    )

    $bytes = New-Object byte[] 512
    $bytes[0] = 0x4D
    $bytes[1] = 0x5A
    [BitConverter]::GetBytes([int]0x80).CopyTo($bytes, 0x3C)
    $bytes[0x80] = 0x50
    $bytes[0x81] = 0x45
    $bytes[0x82] = 0x00
    $bytes[0x83] = 0x00
    [BitConverter]::GetBytes($Machine).CopyTo($bytes, 0x84)
    [System.IO.File]::WriteAllBytes($Path, $bytes)
}

try {
    $x64Path = Join-Path $temporaryRoot 'word-x64.exe'
    $x86Path = Join-Path $temporaryRoot 'word-x86.exe'
    $invalidPath = Join-Path $temporaryRoot 'invalid.exe'
    New-TestPeFile -Path $x64Path -Machine 0x8664
    New-TestPeFile -Path $x86Path -Machine 0x014C
    [System.IO.File]::WriteAllBytes($invalidPath, (New-Object byte[] 96))

    if ((Get-PeArchitecture -Path $x64Path) -ne 'x64') {
        throw 'The PE parser did not identify an x64 executable.'
    }
    if ((Get-PeArchitecture -Path $x86Path) -ne 'x86') {
        throw 'The PE parser did not identify an x86 executable.'
    }

    $invalidRejected = $false
    try {
        $null = Get-PeArchitecture -Path $invalidPath
    }
    catch {
        $invalidRejected = $true
    }
    if (!$invalidRejected) {
        throw 'The PE parser accepted a file without a valid PE signature.'
    }

    Write-Host 'Word executable architecture guard tests passed.'
}
finally {
    if (Test-Path -LiteralPath $temporaryRoot) {
        Remove-Item -LiteralPath $temporaryRoot -Recurse -Force
    }
}

<#
.SYNOPSIS
    Builds the portable zip of CamMic Indicator: the self-contained, single-file executable (win-x64 profile) and the licenses.

.DESCRIPTION
    Run from any folder. The executable is not signed. The licenses come from the layout of the MSIX package, so run
    build-msix.ps1 first.

.PARAMETER Version
    Three-part version of the executable (e.g. 1.0.0).

.PARAMETER LicensesDirectory
    Folder with the licenses of what the zip distributes. Default: the one in the layout made by build-msix.ps1.

.PARAMETER OutputDirectory
    Where the .zip goes. Default: publish\portable in the repository.

.EXAMPLE
    ./installer/build-portable.ps1 -Version 1.0.0
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string] $Version,

    [string] $LicensesDirectory,
    [string] $OutputDirectory
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repository = Split-Path -Parent $PSScriptRoot
$appProject = Join-Path $repository 'src\CamMicIndicator.App\CamMicIndicator.App.csproj'
if (-not $LicensesDirectory) {
    $LicensesDirectory = Join-Path $repository 'publish\msix\layout\Licenses'
}

if (-not $OutputDirectory) {
    $OutputDirectory = Join-Path $repository 'publish\portable'
}

if (-not (Test-Path $LicensesDirectory)) {
    throw "The licenses were not found in '$LicensesDirectory': run build-msix.ps1 first."
}

$name = "CamMicIndicator_$($Version)_x64_portable"
$content = Join-Path $OutputDirectory $name
$zip = Join-Path $OutputDirectory "$name.zip"
if (Test-Path $content) {
    Remove-Item -Recurse -Force $content
}

New-Item -ItemType Directory -Force -Path $content | Out-Null

Write-Host "Publishing the portable CamMic Indicator $Version..."
& dotnet publish $appProject '-p:PublishProfile=win-x64' "-p:Version=$Version" -o $content
if ($LASTEXITCODE -ne 0) {
    throw "'dotnet publish' failed with exit code $LASTEXITCODE."
}

Copy-Item -Path (Join-Path $repository 'LICENSE') -Destination (Join-Path $content 'LICENSE.txt')
Copy-Item -Recurse -Path $LicensesDirectory -Destination (Join-Path $content 'Licenses')

# The folder goes into the zip, so extracting it does not scatter the files.
Compress-Archive -Path $content -DestinationPath $zip -Force
Write-Host "Portable zip: $zip"

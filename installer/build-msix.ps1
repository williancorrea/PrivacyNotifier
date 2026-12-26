<#
.SYNOPSIS
    Builds the MSIX package of CamMic Indicator (ATV-29): publish, layout, resources.pri, makeappx and, optionally, signtool.

.DESCRIPTION
    Run from any folder; the paths are relative to the repository. The tools (makeappx, makepri, signtool) come from the
    Microsoft.Windows.SDK.BuildTools NuGet package restored by installer/msix/tools/MsixTools.csproj, so no Windows SDK
    installation is needed.

    Without a certificate the package is not signed: that is the package sent to the Microsoft Store, which signs it. To
    install it locally, sign it with a certificate whose subject is equal to -Publisher (see New-DevCertificate.ps1).

.PARAMETER Version
    Four-part package version. Default: the <Version> of Directory.Build.props plus ".0". The Store needs the first
    part to be at least 1 and the last part to be 0.

.PARAMETER IdentityName
    Identity name of the package. For the Store: the one reserved in Partner Center.

.PARAMETER Publisher
    Publisher of the package (a distinguished name, e.g. "CN=..."). For the Store: the one in Partner Center. To sign,
    it must be equal to the subject of the certificate.

.PARAMETER PublisherDisplayName
    Publisher name shown to the user. For the Store: the one in Partner Center.

.PARAMETER CertificateThumbprint
    Thumbprint of a code signing certificate in Cert:\CurrentUser\My.

.PARAMETER PfxPath
    Code signing certificate in a .pfx file, instead of -CertificateThumbprint.

.PARAMETER PfxPassword
    Password of -PfxPath.

.PARAMETER TimestampUrl
    RFC 3161 timestamp server used when signing.

.PARAMETER OutputDirectory
    Where the layout and the .msix go. Default: publish\msix in the repository.

.EXAMPLE
    ./installer/build-msix.ps1

.EXAMPLE
    ./installer/build-msix.ps1 -CertificateThumbprint 0123456789ABCDEF0123456789ABCDEF01234567
#>
[CmdletBinding(DefaultParameterSetName = 'Unsigned')]
param(
    [string] $Version,
    [string] $IdentityName = 'CamMicIndicator',
    [string] $Publisher = 'CN=CamMicIndicator Dev',
    [string] $PublisherDisplayName = 'CamMic Indicator (dev)',

    [Parameter(Mandatory, ParameterSetName = 'Thumbprint')]
    [string] $CertificateThumbprint,

    [Parameter(Mandatory, ParameterSetName = 'Pfx')]
    [string] $PfxPath,

    [Parameter(ParameterSetName = 'Pfx')]
    [SecureString] $PfxPassword,

    [string] $TimestampUrl = 'http://timestamp.digicert.com',
    [string] $OutputDirectory
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repository = Split-Path -Parent $PSScriptRoot
$appProject = Join-Path $repository 'src\CamMicIndicator.App\CamMicIndicator.App.csproj'
$toolsProject = Join-Path $PSScriptRoot 'msix\tools\MsixTools.csproj'
$manifestTemplate = Join-Path $PSScriptRoot 'msix\AppxManifest.xml'
$assets = Join-Path $PSScriptRoot 'msix\Assets'
$manifestStrings = Join-Path $PSScriptRoot 'msix\Strings'
$thirdPartyNotices = Join-Path $PSScriptRoot 'msix\THIRD-PARTY-NOTICES.txt'
if (-not $OutputDirectory) {
    $OutputDirectory = Join-Path $repository 'publish\msix'
}

function Invoke-Native {
    param([string] $FilePath, [string[]] $Arguments)

    & $FilePath @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "'$(Split-Path -Leaf $FilePath)' failed with exit code $LASTEXITCODE."
    }
}

function Get-DefaultVersion {
    [xml] $props = Get-Content -Raw -Path (Join-Path $repository 'Directory.Build.props')
    $value = @($props.Project.PropertyGroup | ForEach-Object { $_.SelectSingleNode('Version') } | Where-Object { $_ })[0].InnerText
    return "$value.0"
}

function Test-PackageVersion {
    param([string] $Value)

    $parts = $Value.Split('.')
    if ($parts.Count -ne 4 -or ($parts | Where-Object { $_ -notmatch '^\d+$' -or [int] $_ -gt 65535 })) {
        throw "Invalid package version '$Value': four numbers from 0 to 65535 are required (e.g. 1.0.0.0)."
    }

    if ([int] $parts[0] -eq 0) {
        throw "Invalid package version '$Value': the Microsoft Store does not accept versions starting with 0 (e.g. use 1.0.0.0)."
    }

    if ($parts[3] -ne '0') {
        Write-Warning "The Microsoft Store only accepts versions ending in .0; '$Value' works only for local installs."
    }
}

function Get-ToolsDirectory {
    Invoke-Native 'dotnet' @('restore', $toolsProject, '--verbosity', 'quiet')
    $package = (& dotnet msbuild $toolsProject -getProperty:PkgMicrosoft_Windows_SDK_BuildTools).Trim()
    if ($LASTEXITCODE -ne 0 -or -not $package) {
        throw 'Could not find the Microsoft.Windows.SDK.BuildTools package.'
    }

    $directory = Get-ChildItem -Path (Join-Path $package 'bin') -Directory |
        Sort-Object { [version] $_.Name } -Descending |
        ForEach-Object { Join-Path $_.FullName 'x64' } |
        Where-Object { Test-Path (Join-Path $_ 'makeappx.exe') } |
        Select-Object -First 1
    if (-not $directory) {
        throw "makeappx.exe was not found in '$package'."
    }

    return $directory
}

# Licenses of what the package distributes: a file of the repository, plus the texts that come inside the NuGet packages
# (.NET runtime and .NET Community Toolkit), so they always match the published versions.
function Copy-Licenses {
    param([string] $Layout)

    $destination = Join-Path $Layout 'Licenses'
    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    Copy-Item -Path $thirdPartyNotices -Destination $destination

    $packages = (& dotnet msbuild $toolsProject -getProperty:NuGetPackageRoot).Trim()
    if ($LASTEXITCODE -ne 0 -or -not $packages) {
        throw 'Could not find the NuGet packages folder.'
    }

    $dependencies = Get-Content -Raw -Path (Join-Path $Layout 'CamMicIndicator.deps.json')
    $sources = @(
        @{ Dependency = 'runtimepack.Microsoft.NETCore.App.Runtime.win-x64'; File = 'LICENSE.TXT'; Target = 'dotnet-runtime-LICENSE.txt' },
        @{ Dependency = 'runtimepack.Microsoft.NETCore.App.Runtime.win-x64'; File = 'THIRD-PARTY-NOTICES.TXT'; Target = 'dotnet-runtime-THIRD-PARTY-NOTICES.txt' },
        @{ Dependency = 'runtimepack.Microsoft.WindowsDesktop.App.Runtime.win-x64'; File = 'LICENSE'; Target = 'dotnet-windowsdesktop-LICENSE.txt' },
        @{ Dependency = 'CommunityToolkit.Mvvm'; File = 'ThirdPartyNotices.txt'; Target = 'dotnet-community-toolkit-THIRD-PARTY-NOTICES.txt' }
    )
    foreach ($source in $sources) {
        if ($dependencies -notmatch ('"' + [regex]::Escape($source.Dependency) + '/([^"]+)"')) {
            throw "'$($source.Dependency)' was not found in the dependencies of the app."
        }

        $file = Join-Path $packages (Join-Path ($source.Dependency -replace '^runtimepack\.', '').ToLowerInvariant() (Join-Path $Matches[1] $source.File))
        Copy-Item -Path $file -Destination (Join-Path $destination $source.Target)
    }
}

function Write-Manifest {
    param([string] $Destination)

    $escape = [System.Security.SecurityElement]
    $text = Get-Content -Raw -Encoding UTF8 -Path $manifestTemplate
    $text = $text.Replace('$IdentityName$', $escape::Escape($IdentityName)).
        Replace('$Publisher$', $escape::Escape($Publisher)).
        Replace('$PublisherDisplayName$', $escape::Escape($PublisherDisplayName)).
        Replace('$Version$', $escape::Escape($Version))
    if ($text -match '\$[A-Za-z]+\$') {
        throw "Token '$($Matches[0])' of the manifest was not replaced."
    }

    [System.IO.File]::WriteAllText($Destination, $text, [System.Text.UTF8Encoding]::new($false))
}

function Invoke-Signing {
    param([string] $SignTool, [string] $Package)

    $arguments = @('sign', '/fd', 'SHA256', '/tr', $TimestampUrl, '/td', 'SHA256')
    if ($PSCmdlet.ParameterSetName -eq 'Thumbprint') {
        $arguments += @('/sha1', $CertificateThumbprint, '/s', 'My')
    }
    else {
        $arguments += @('/f', (Resolve-Path $PfxPath).Path)
        if ($PfxPassword) {
            $arguments += @('/p', [System.Net.NetworkCredential]::new('', $PfxPassword).Password)
        }
    }

    Write-Host 'Signing the package...'
    Invoke-Native $SignTool ($arguments + $Package)
    Invoke-Native $SignTool @('verify', '/pa', $Package)
}

if (-not $Version) {
    $Version = Get-DefaultVersion
}

Test-PackageVersion $Version
$tools = Get-ToolsDirectory
$layout = Join-Path $OutputDirectory 'layout'
$package = Join-Path $OutputDirectory "CamMicIndicator_$($Version)_x64.msix"

if (Test-Path $layout) {
    Remove-Item -Recurse -Force $layout
}

New-Item -ItemType Directory -Force -Path $layout | Out-Null

Write-Host "Publishing CamMic Indicator $Version..."
# The executable gets the same version as the package (its first three parts), shown in the "Sobre" (About) tab.
$appVersion = ($Version.Split('.')[0..2]) -join '.'
Invoke-Native 'dotnet' @('publish', $appProject, '-p:PublishProfile=win-x64-msix', "-p:Version=$appVersion", '-o', $layout)

Copy-Item -Recurse -Path $assets -Destination (Join-Path $layout 'Assets')
# Texts of the manifest by language (ATV-35): indexed into resources.pri below, then taken out of the layout.
$layoutStrings = Join-Path $layout 'Strings'
Copy-Item -Recurse -Path $manifestStrings -Destination $layoutStrings
$manifest = Join-Path $layout 'AppxManifest.xml'
Write-Manifest $manifest

# resources.pri indexes the scale and targetsize variants of the logos; the config stays outside the layout.
$priConfig = Join-Path $OutputDirectory 'priconfig.xml'
Invoke-Native (Join-Path $tools 'makepri.exe') @('createconfig', '/cf', $priConfig, '/dq', 'pt-BR', '/pv', '10.0.0', '/o')
# One package, not a bundle: every variant stays in resources.pri instead of split resources.scale-*.pri files.
[xml] $config = Get-Content -Raw -Path $priConfig
$packaging = $config.SelectSingleNode('/resources/packaging')
if ($packaging) {
    [void] $config.resources.RemoveChild($packaging)
    $config.Save($priConfig)
}

Invoke-Native (Join-Path $tools 'makepri.exe') @('new', '/pr', $layout, '/cf', $priConfig, '/mn', $manifest, '/of', (Join-Path $layout 'resources.pri'), '/o')
Remove-Item -Recurse -Force $layoutStrings
# After makepri, so the texts are not indexed as resources.
Copy-Licenses $layout

Invoke-Native (Join-Path $tools 'makeappx.exe') @('pack', '/d', $layout, '/p', $package, '/o')

if ($PSCmdlet.ParameterSetName -ne 'Unsigned') {
    Invoke-Signing (Join-Path $tools 'signtool.exe') $package
}
else {
    Write-Host 'Package not signed: send it to the Microsoft Store, or sign it to install it locally.'
}

Write-Host "Package: $package"

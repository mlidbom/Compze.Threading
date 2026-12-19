function C-Pack {
    <#
    .SYNOPSIS
    Packs the packages at a trial version, for a consumer to try a build before its release

    .DESCRIPTION
    Builds in Release, unless given -NoBuild, and packs every package, or with -Family that family's, into
    artifacts/packages, which it empties first. Each package's version is its family's with a suffix,
    dev.<yyyyMMddHHmmss> by default, so that no trial takes a version a release will, and each pack gets a fresh entry in
    NuGet's cache. A package's dependencies on another package of this repository take the suffix too
    (CompzeLocalPackSuffix in Directory.Build.targets).

    A consumer restores them from a local NuGet source that names the folder.

    .PARAMETER Family
    The release family whose packages to pack, such as Compze.Threading. By default every family's.

    .PARAMETER Suffix
    The suffix for the versions, such as trial.1. By default dev.<yyyyMMddHHmmss>.

    .PARAMETER NoBuild
    Packs what the last Release build built, without building.

    .PARAMETER MaxCpuCount
    How many MSBuild nodes dotnet pack uses, as C-Build's -MaxCpuCount: by default 8, or one for each logical processor on
    a machine with fewer.

    .EXAMPLE
    C-Pack

    .EXAMPLE
    C-Pack -Family Compze.Threading.Interprocess -Suffix trial.1
    #>
    [CmdletBinding()]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseApprovedVerbs', '')]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSAvoidGlobalVars', '')]
    param(
        [string]$Family,
        [string]$Suffix = "dev.$(Get-Date -Format 'yyyyMMddHHmmss')",
        [switch]$NoBuild,
        [ValidateRange(1, [int]::MaxValue)][int]$MaxCpuCount = $script:DefaultMaxCpuCount
    )

    $families = if ($Family) { @(Get-ReleaseFamily -Name $Family) } else { @(Get-ReleaseFamilies) }
    $packagesFolder = Join-Path (Join-Path $script:RepositoryRoot 'artifacts') 'packages'
    if (Test-Path -LiteralPath $packagesFolder) { Remove-Item -LiteralPath $packagesFolder -Recurse -Force }

    foreach ($package in $families.Packages) {
        $projectFile = Join-Path (Join-Path (Join-Path $script:RepositoryRoot 'src') $package) "$package.csproj"
        dotnet pack $projectFile --configuration Release --output $packagesFolder "-p:CompzeLocalPackSuffix=$Suffix" (Get-ArgumentsThatKeepABuildToItsShareOfTheMachine -MaxCpuCount $MaxCpuCount) @(if ($NoBuild) { '--no-build' })
        if ($LASTEXITCODE -ne 0) {
            Write-CommandFailure -Command $PSCmdlet -Message "Packing $package failed."
            return
        }
    }

    Get-ChildItem -LiteralPath $packagesFolder -Filter '*.nupkg' | ForEach-Object Name
    Write-Host "In $packagesFolder"
    $global:LASTEXITCODE = 0
}

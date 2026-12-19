function C-SimulateRelease {
    <#
    .SYNOPSIS
    Packs a family and checks its release as publishing will, publishing nothing, and shows the release's notes

    .DESCRIPTION
    Does what the pack job of .github/workflows/publish.yml does for the tag <family>/v<version>, the version
    ReleaseFamilies.props gives the family: packs each of its packages in Release, then runs
    .github/scripts/check_the_release.py on them. That checks each package's version, the exact versions where a package
    uses another's internals, that every dependency on another family names a version a feed serves, and that each
    package's changelog has a section for the version. It shows the release notes the sections make.

    The packages are left in artifacts/release.

    .PARAMETER Family
    The release family, such as Compze.Threading. ReleaseFamilies.props names them.

    .PARAMETER NoBuild
    Packs what the last Release build built, without building.

    .PARAMETER MaxCpuCount
    How many MSBuild nodes dotnet pack uses, as C-Build's -MaxCpuCount.

    .EXAMPLE
    C-SimulateRelease -Family Compze.Threading
    #>
    [CmdletBinding()]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseApprovedVerbs', '')]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSAvoidGlobalVars', '')]
    param(
        [Parameter(Mandatory)][string]$Family,
        [switch]$NoBuild,
        [ValidateRange(1, [int]::MaxValue)][int]$MaxCpuCount = $script:DefaultMaxCpuCount
    )

    $releaseFamily = Get-ReleaseFamily -Name $Family
    $tag = "$Family/v$($releaseFamily.Version)"
    $releaseFolder = Join-Path (Join-Path $script:RepositoryRoot 'artifacts') 'release'
    if (Test-Path -LiteralPath $releaseFolder) { Remove-Item -LiteralPath $releaseFolder -Recurse -Force }

    foreach ($package in $releaseFamily.Packages) {
        $projectFile = Join-Path (Join-Path (Join-Path $script:RepositoryRoot 'src') $package) "$package.csproj"
        dotnet pack $projectFile --configuration Release --output $releaseFolder (Get-ArgumentsThatKeepABuildToItsShareOfTheMachine -MaxCpuCount $MaxCpuCount) @(if ($NoBuild) { '--no-build' })
        if ($LASTEXITCODE -ne 0) {
            Write-CommandFailure -Command $PSCmdlet -Message "Packing $package failed."
            return
        }
    }

    $releaseNotes = Join-Path $releaseFolder 'release-notes.md'
    $python = Get-PythonCommand
    & $python (Join-Path (Join-Path (Join-Path $script:RepositoryRoot '.github') 'scripts') 'check_the_release.py') check $tag $releaseFolder $releaseNotes
    if ($LASTEXITCODE -ne 0) {
        Write-CommandFailure -Command $PSCmdlet -Message "The release $tag would stop at the check above."
        return
    }

    Write-Host "`n=== The release notes of $tag ===" -ForegroundColor Cyan
    Get-Content -LiteralPath $releaseNotes | ForEach-Object { Write-Host $_ }
    $global:LASTEXITCODE = 0
}

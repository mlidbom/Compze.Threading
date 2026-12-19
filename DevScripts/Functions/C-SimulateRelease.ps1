function C-SimulateRelease {
    <#
    .SYNOPSIS
    Packs every package and checks the release as publishing will, publishing nothing, and shows the release's notes

    .DESCRIPTION
    Does what the pack job of .github/workflows/publish.yml does: packs every package in Release, then runs
    .github/scripts/check_the_release.py on them. That takes each package whose version no release has published, and
    checks that each package is at the version its project file states, the exact versions where a package uses another's
    internals, that a package whose internals another uses is released with it, and that each released package's changelog
    has a section for its version. It shows the release notes the sections make.

    The packed packages are left in artifacts/packed, and the release in artifacts/release.

    .PARAMETER NoBuild
    Packs what the last Release build built, without building.

    .PARAMETER MaxCpuCount
    How many MSBuild nodes dotnet pack uses, as C-Build's -MaxCpuCount.

    .EXAMPLE
    C-SimulateRelease
    #>
    [CmdletBinding()]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseApprovedVerbs', '')]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSAvoidGlobalVars', '')]
    param(
        [switch]$NoBuild,
        [ValidateRange(1, [int]::MaxValue)][int]$MaxCpuCount = $script:DefaultMaxCpuCount
    )

    $artifactsFolder = Join-Path $script:RepositoryRoot 'artifacts'
    $packedFolder = Join-Path $artifactsFolder 'packed'
    $releaseFolder = Join-Path $artifactsFolder 'release'
    foreach ($folder in $packedFolder, $releaseFolder) {
        if (Test-Path -LiteralPath $folder) { Remove-Item -LiteralPath $folder -Recurse -Force }
    }

    dotnet pack $script:SolutionPath --configuration Release --output $packedFolder (Get-ArgumentsThatKeepABuildToItsShareOfTheMachine -MaxCpuCount $MaxCpuCount) @(if ($NoBuild) { '--no-build' })
    if ($LASTEXITCODE -ne 0) {
        Write-CommandFailure -Command $PSCmdlet -Message 'Packing failed.'
        return
    }

    $python = Get-PythonCommand
    & $python (Join-Path (Join-Path (Join-Path $script:RepositoryRoot '.github') 'scripts') 'check_the_release.py') $packedFolder $releaseFolder
    if ($LASTEXITCODE -ne 0) {
        Write-CommandFailure -Command $PSCmdlet -Message 'The release would stop at the check above.'
        return
    }

    $symbolsAndNotesFolder = Join-Path $releaseFolder 'symbols-and-notes'
    foreach ($githubRelease in Get-Content -Raw -LiteralPath (Join-Path $symbolsAndNotesFolder 'release.json') | ConvertFrom-Json) {
        Write-Host "`n=== The release notes of $($githubRelease.title) ===" -ForegroundColor Cyan
        Get-Content -LiteralPath (Join-Path $symbolsAndNotesFolder $githubRelease.notes) | ForEach-Object { Write-Host $_ }
    }
    $global:LASTEXITCODE = 0
}

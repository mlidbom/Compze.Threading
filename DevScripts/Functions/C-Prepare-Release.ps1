function C-Prepare-Release {
    <#
    .SYNOPSIS
    Prepares the next release of a package: raises its version, and gives its changelog a section for it

    .DESCRIPTION
    A release publishes each package whose version, the one its project file states, no release has published. On main, each
    package's version is the one last released. Preparing a package's next release, on the work branch after its last merge
    of main:
    - Raises the version in src/<package>/<package>.csproj above main's: the minor version by default, the patch version
      with -Patch, or to -Version. The prerelease label stays.
    - Gives its CHANGELOG.md a heading for the new version, "## <version>", above its newest section. What changed for a
      consumer is yours to write under it: the release takes the section as the package's release notes, and refuses an
      empty one.
    - Prepares each package that uses its internals the same way, as Compze.Threading.Interprocess uses Compze.Threading's,
      unless that one's version is above main's already. Such a package requires the exact version it was built against, so
      the two are released together. -Version is for the package named; the others are raised as -Patch says.

    Running it again prepares the same release: a section that an earlier run added, for a version above main's, is renamed
    for the version it raises to now.

    It refuses, changing nothing, when main has commits that the checkout hasn't merged, since the release must come after
    main's, and when a version isn't above main's and above every version a release tag of its package names.

    Returns each package it prepared, its version before and after, and its changelog to write in. Then: write the
    sections, commit, C-SimulateRelease to check the release as publishing will, push, and C-Verify-ReleaseCommit.

    .PARAMETER Package
    The package to prepare, such as Compze.Threading: the name of its folder in src.

    .PARAMETER Patch
    Raises the patch version instead of the minor version: for a release of fixes alone.

    .PARAMETER Version
    The version to raise the package to, instead of its next minor or patch version.

    .EXAMPLE
    C-Prepare-Release -Package Compze.Threading

    .EXAMPLE
    C-Prepare-Release -Package Compze.Threading.Testing -Patch
    #>
    [CmdletBinding()]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseApprovedVerbs', '')]
    param(
        [Parameter(Mandatory)][string]$Package,
        [switch]$Patch,
        [string]$Version
    )

    $ErrorActionPreference = 'Stop'

    function Add-Preparation([string]$Name, [string]$ToVersion) {
        $projectFile = Join-Path (Join-Path (Join-Path $script:RepositoryRoot 'src') $Name) "$Name.csproj"
        if (-not (Test-Path -LiteralPath $projectFile)) { throw "C-Prepare-Release refuses, and changed nothing: there is no package $Name, no src/$Name/$Name.csproj." }
        $mainVersion = Get-StatedVersion -ProjectText ((git -C $script:RepositoryRoot show "origin/main:src/$Name/$Name.csproj") -join "`n") -Of "main's $Name"
        $newVersion = if ($ToVersion) { $ToVersion } else { Get-RaisedVersion $mainVersion }
        $parsedNewVersion = $null
        if (-not [semver]::TryParse($newVersion, [ref]$parsedNewVersion)) { throw "C-Prepare-Release refuses, and changed nothing: '$newVersion' isn't a version." }
        if ($parsedNewVersion -le [semver]$mainVersion) { throw "C-Prepare-Release refuses, and changed nothing: $newVersion isn't above main's version of $Name, $mainVersion." }
        $newestReleased = Get-NewestReleasedVersion -Of $Name
        if ($newestReleased -and $parsedNewVersion -le $newestReleased) { throw "C-Prepare-Release refuses, and changed nothing: $newVersion isn't above $newestReleased, which a release of $Name published." }
        $preparations.Add([pscustomobject]@{
                Package     = $Name
                ProjectFile = $projectFile
                From        = $mainVersion
                To          = $newVersion
                Changelog   = Join-Path (Join-Path (Join-Path $script:RepositoryRoot 'src') $Name) 'CHANGELOG.md'
            })

        foreach ($userOfItsInternals in Get-PackagesUsingTheInternalsOf -ProjectFile $projectFile) {
            if ($preparations.Package -ccontains $userOfItsInternals) { continue }
            $userProjectFile = Join-Path (Join-Path (Join-Path $script:RepositoryRoot 'src') $userOfItsInternals) "$userOfItsInternals.csproj"
            $stated = Get-StatedVersion -ProjectText (Get-TextFileContent -Path $userProjectFile) -Of $userOfItsInternals
            $onMain = Get-StatedVersion -ProjectText ((git -C $script:RepositoryRoot show "origin/main:src/$userOfItsInternals/$userOfItsInternals.csproj") -join "`n") -Of "main's $userOfItsInternals"
            if ([semver]$stated -gt [semver]$onMain) {
                Write-Host "$userOfItsInternals uses the internals of $Name, and is at $stated, above main's $onMain, already: left as it is."
                continue
            }
            Add-Preparation -Name $userOfItsInternals
        }
    }

    function Get-StatedVersion([string]$ProjectText, [string]$Of) {
        $match = [regex]::Match($ProjectText, '<Version>([^<]+)</Version>')
        if (-not $match.Success) { throw "C-Prepare-Release refuses, and changed nothing: the project file of $Of states no <Version>." }
        $match.Groups[1].Value
    }

    function Get-RaisedVersion([string]$From) {
        $match = [regex]::Match($From, '^(\d+)\.(\d+)\.(\d+)(-.+)?$')
        if (-not $match.Success) { throw "C-Prepare-Release can't raise the version '$From': it isn't <major>.<minor>.<patch>[-<prerelease>]." }
        $major, $minor, $patchNumber = [int]$match.Groups[1].Value, [int]$match.Groups[2].Value, [int]$match.Groups[3].Value
        $prerelease = $match.Groups[4].Value
        if ($Patch) { "$major.$minor.$($patchNumber + 1)$prerelease" } else { "$major.$($minor + 1).0$prerelease" }
    }

    function Get-NewestReleasedVersion([string]$Of) {
        @(git -C $script:RepositoryRoot tag --list "$Of/v*") |
            ForEach-Object { $_.Substring("$Of/v".Length) } |
            ForEach-Object { $parsed = $null; if ([semver]::TryParse($_, [ref]$parsed)) { $parsed } } |
            Sort-Object |
            Select-Object -Last 1
    }

    function Get-PackagesUsingTheInternalsOf([string]$ProjectFile) {
        [regex]::Matches((Get-TextFileContent -Path $ProjectFile), '<InternalsVisibleTo Include="([^"]+)"') |
            ForEach-Object { $_.Groups[1].Value } |
            Where-Object { Test-Path -LiteralPath (Join-Path (Join-Path (Join-Path $script:RepositoryRoot 'src') $_) "$_.csproj") }
    }

    function Add-ChangelogSection($Preparation) {
        $text = Get-TextFileContent -Path $Preparation.Changelog
        $newestSection = [regex]::Match($text, '(?m)^## (?<version>\S+)[ \t]*$')
        $parsedNewestVersion = $null
        $preparedEarlier = $newestSection.Success -and [semver]::TryParse($newestSection.Groups['version'].Value, [ref]$parsedNewestVersion) -and $parsedNewestVersion -gt [semver]$Preparation.From
        if ($preparedEarlier) {
            $text = $text.Remove($newestSection.Index, $newestSection.Length).Insert($newestSection.Index, "## $($Preparation.To)")
        } elseif ($newestSection.Success) {
            $text = $text.Insert($newestSection.Index, "## $($Preparation.To)`n`n")
        } else {
            $text = $text.TrimEnd() + "`n`n## $($Preparation.To)`n"
        }
        Set-TextFileContent -Path $Preparation.Changelog -Text $text
    }

    git -C $script:RepositoryRoot fetch --quiet --tags origin main
    if ($LASTEXITCODE -ne 0) { throw 'C-Prepare-Release refuses, and changed nothing: it could not fetch main and the tags from origin.' }
    git -C $script:RepositoryRoot merge-base --is-ancestor origin/main HEAD
    if ($LASTEXITCODE -ne 0) { throw "C-Prepare-Release refuses, and changed nothing: main has commits this checkout hasn't merged, and the release must come after main's. Merge origin/main, then prepare." }

    # Every check before the first change, so that a refusal changes nothing.
    $preparations = [System.Collections.Generic.List[object]]::new()
    Add-Preparation -Name $Package -ToVersion $Version
    foreach ($preparation in $preparations) {
        Set-TextFileContent -Path $preparation.ProjectFile -Text ([regex]::Replace((Get-TextFileContent -Path $preparation.ProjectFile), '<Version>[^<]+</Version>', "<Version>$($preparation.To)</Version>"))
        Add-ChangelogSection -Preparation $preparation
    }

    Write-Host "Write what changed for a consumer of each package under its new heading, in each changelog listed."
    $preparations | ForEach-Object { [pscustomobject]@{ Package = $_.Package; From = $_.From; To = $_.To; Changelog = $_.Changelog } }
}

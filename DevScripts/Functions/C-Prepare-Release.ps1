function C-Prepare-Release {
    <#
    .SYNOPSIS
    Prepares the next release of a family: raises its version, and gives each of its packages' changelogs a section for it

    .DESCRIPTION
    A family's packages are released together at the version ReleaseFamilies.props gives the family. On main, that is the
    version last released. Preparing the next release, on the work branch after its last merge of main:
    - Raises the family's version in ReleaseFamilies.props above main's: the minor version by default, the patch version
      with -Patch, or to -Version. The prerelease label stays.
    - Gives the CHANGELOG.md of each of the family's packages a heading for the new version, "## <version>", above its
      newest section. What changed for a consumer of that package is yours to write under it: the release takes each
      section as its notes, and refuses an empty one.

    Running it again prepares the same release: a section that an earlier run added, for a version above main's, is renamed
    for the version it raises to now.

    It refuses, changing nothing, when main has commits that the checkout hasn't merged, since the release must come after
    main's, and when the version isn't above main's and above every version a release tag of the family names.

    Returns the family, its version before and after, and the changelogs to write in. Then: write the sections, commit,
    C-SimulateRelease to check the release as publishing will, push, and C-Verify-ReleaseCommit.

    .PARAMETER Family
    The release family to prepare, such as Compze.Threading. ReleaseFamilies.props names them.

    .PARAMETER Patch
    Raises the patch version instead of the minor version: for a release of fixes alone.

    .PARAMETER Version
    The version to raise to, instead of the next minor or patch version.

    .EXAMPLE
    C-Prepare-Release -Family Compze.Threading

    .EXAMPLE
    C-Prepare-Release -Family Compze.Threading.Interprocess -Patch
    #>
    [CmdletBinding()]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseApprovedVerbs', '')]
    param(
        [Parameter(Mandatory)][string]$Family,
        [switch]$Patch,
        [string]$Version
    )

    $ErrorActionPreference = 'Stop'

    function Get-RaisedVersion([string]$From) {
        $match = [regex]::Match($From, '^(\d+)\.(\d+)\.(\d+)(-.+)?$')
        if (-not $match.Success) { throw "C-Prepare-Release can't raise the version '$From': it isn't <major>.<minor>.<patch>[-<prerelease>]." }
        $major, $minor, $patchNumber = [int]$match.Groups[1].Value, [int]$match.Groups[2].Value, [int]$match.Groups[3].Value
        $prerelease = $match.Groups[4].Value
        if ($Patch) { "$major.$minor.$($patchNumber + 1)$prerelease" } else { "$major.$($minor + 1).0$prerelease" }
    }

    function Get-NewestReleasedVersion {
        @(git -C $script:RepositoryRoot tag --list "$Family/v*") |
            ForEach-Object { $_.Substring("$Family/v".Length) } |
            ForEach-Object { $parsed = $null; if ([semver]::TryParse($_, [ref]$parsed)) { $parsed } } |
            Sort-Object |
            Select-Object -Last 1
    }

    git -C $script:RepositoryRoot fetch --quiet --tags origin main
    if ($LASTEXITCODE -ne 0) { throw 'C-Prepare-Release refuses, and changed nothing: it could not fetch main and the tags from origin.' }
    git -C $script:RepositoryRoot merge-base --is-ancestor origin/main HEAD
    if ($LASTEXITCODE -ne 0) { throw "C-Prepare-Release refuses, and changed nothing: main has commits this checkout hasn't merged, and the release must come after main's. Merge origin/main, then prepare." }

    $releaseFamily = Get-ReleaseFamily -Name $Family
    $mainVersion = (Get-ReleaseFamily -Name $Family -Text ((git -C $script:RepositoryRoot show origin/main:ReleaseFamilies.props) -join "`n")).Version
    $newVersion = if ($Version) { $Version } else { Get-RaisedVersion $mainVersion }
    $parsedNewVersion = $null
    if (-not [semver]::TryParse($newVersion, [ref]$parsedNewVersion)) { throw "C-Prepare-Release refuses, and changed nothing: '$newVersion' isn't a version." }
    if ($parsedNewVersion -le [semver]$mainVersion) { throw "C-Prepare-Release refuses, and changed nothing: $newVersion isn't above main's version of $Family, $mainVersion." }
    $newestReleased = Get-NewestReleasedVersion
    if ($newestReleased -and $parsedNewVersion -le $newestReleased) { throw "C-Prepare-Release refuses, and changed nothing: $newVersion isn't above $newestReleased, which a release of $Family published." }

    $releaseFamiliesFile = Join-Path $script:RepositoryRoot 'ReleaseFamilies.props'
    $versionLine = '(<Version Condition="''\$\(ReleaseFamily\)'' == ''' + [regex]::Escape($Family) + '''">)[^<]+(</Version>)'
    Set-TextFileContent -Path $releaseFamiliesFile -Text ([regex]::Replace((Get-TextFileContent -Path $releaseFamiliesFile), $versionLine, "`${1}$newVersion`${2}"))

    $changelogs = foreach ($package in $releaseFamily.Packages) {
        $changelog = Join-Path (Join-Path (Join-Path $script:RepositoryRoot 'src') $package) 'CHANGELOG.md'
        $text = Get-TextFileContent -Path $changelog
        $newestSection = [regex]::Match($text, '(?m)^## (?<version>\S+)[ \t]*$')
        $parsedNewestVersion = $null
        $preparedEarlier = $newestSection.Success -and [semver]::TryParse($newestSection.Groups['version'].Value, [ref]$parsedNewestVersion) -and $parsedNewestVersion -gt [semver]$mainVersion
        if ($preparedEarlier) {
            $text = $text.Remove($newestSection.Index, $newestSection.Length).Insert($newestSection.Index, "## $newVersion")
        } elseif ($newestSection.Success) {
            $text = $text.Insert($newestSection.Index, "## $newVersion`n`n")
        } else {
            $text = $text.TrimEnd() + "`n`n## $newVersion`n"
        }
        Set-TextFileContent -Path $changelog -Text $text
        $changelog
    }

    Write-Host "Write what changed for a consumer of each package under its '## $newVersion' heading, in each changelog listed."
    [pscustomobject]@{ Family = $Family; From = $mainVersion; To = $newVersion; Changelogs = @($changelogs) }
}

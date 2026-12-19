function Get-ReleaseFamilies {
    <#
    .SYNOPSIS
    The release families ReleaseFamilies.props declares: each family's name, its packages and its version

    .DESCRIPTION
    Reads the file as .github/scripts/check_the_release.py does: one ReleaseFamily line for each family, whose condition
    names its packages, and one Version line for each family.

    .PARAMETER Text
    The text of a ReleaseFamilies.props, such as main's. By default this checkout's.

    .OUTPUTS
    PSCustomObject for each family, with its Name, its Packages and its Version.
    #>
    [CmdletBinding()]
    param([string]$Text)

    if (-not $Text) {
        $Text = [System.IO.File]::ReadAllText((Join-Path $script:RepositoryRoot 'ReleaseFamilies.props'))
    }

    $versions = @{}
    foreach ($match in [regex]::Matches($Text, '<Version Condition="''\$\(ReleaseFamily\)'' == ''([^'']+)''">([^<]+)</Version>')) {
        $versions[$match.Groups[1].Value] = $match.Groups[2].Value
    }
    foreach ($match in [regex]::Matches($Text, '<ReleaseFamily Condition="([^"]*)">([^<]+)</ReleaseFamily>')) {
        $name = $match.Groups[2].Value
        if (-not $versions.ContainsKey($name)) { throw "ReleaseFamilies.props gives the family $name no version." }
        [pscustomobject]@{
            Name     = $name
            Packages = @([regex]::Matches($match.Groups[1].Value, '''\$\(MSBuildProjectName\)'' == ''([^'']+)''') | ForEach-Object { $_.Groups[1].Value })
            Version  = $versions[$name]
        }
    }
}

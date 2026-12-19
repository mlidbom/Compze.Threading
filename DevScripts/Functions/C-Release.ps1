function C-Release {
    <#
    .SYNOPSIS
    Releases the approved commit on main: starts .github/workflows/publish.yml on it, and follows it until the shared feed serves the release

    .DESCRIPTION
    Run it on threading-head's go, once main on GitHub is at the approved commit. It starts the Publish workflow on main,
    which requires main at the commit and a passed CI run of it, and publishes each package whose version no release has
    published. Then it follows the run as C-Wait-ForReleaseToFinishPublishing does, and returns once the shared feed serves
    the release and each released package has its GitHub release and tag.

    It refuses, starting nothing, when main on GitHub isn't at the commit.

    .PARAMETER Commit
    The full SHA of the approved commit.

    .EXAMPLE
    C-Release -Commit 0123456789abcdef0123456789abcdef01234567
    #>
    [CmdletBinding()]
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseApprovedVerbs', '')]
    param([Parameter(Mandatory)][ValidatePattern('^[0-9a-f]{40}$')][string]$Commit)

    $ErrorActionPreference = 'Stop'
    $PSNativeCommandUseErrorActionPreference = $true

    $main = ((git ls-remote --exit-code "https://github.com/$script:GitHubRepository.git" refs/heads/main) -split "`t")[0]
    if ($main -ne $Commit) { throw "C-Release refuses, and started nothing: main on GitHub is at $main, not at the approved commit $Commit. Fast-forward main to it and push, then release." }

    $runId = Start-WorkflowRun -Workflow publish.yml -Branch main -Commit $Commit -Inputs @{ commit = $Commit }
    C-Wait-ForReleaseToFinishPublishing -RunId $runId
}

function Get-ReleaseFamily {
    <#
    .SYNOPSIS
    The release family of this name, as Get-ReleaseFamilies gives it; throws, naming the families, when there is none

    .PARAMETER Name
    The family's name, such as Compze.Threading.

    .PARAMETER Text
    The text of a ReleaseFamilies.props, such as main's. By default this checkout's.
    #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$Name,
        [string]$Text
    )

    $families = @(Get-ReleaseFamilies -Text $Text)
    $family = $families | Where-Object Name -CEQ $Name
    if (-not $family) { throw "There is no release family $Name. The families are $(($families.Name | Sort-Object) -join ', ')." }
    $family
}

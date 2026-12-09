# The private values of this PC, read apart from the mod's scrubber, for the checks that nothing private ships or leaks
# (plan docs/plans/release-0.9.0.md S2, S4, S9, S10). Dot-source it: . (Join-Path $PSScriptRoot 'private-values.ps1')
# Folders come in both slash forms. A name of 2 or 3 characters has Boundary = true: it counts only where no letter
# touches it, the scrubber's own rule. Blank values, 1-character names and folders under 4 characters are left out.
function Get-PrivateValues([hashtable]$ExtraFolders = @{}) {
    $userProfile = [Environment]::GetFolderPath('UserProfile')
    $short = ''
    try { $short = (New-Object -ComObject Scripting.FileSystemObject).GetFolder($userProfile).ShortPath } catch { $short = '' }
    $folders = [ordered]@{ 'profile folder' = $userProfile; 'profile folder (8.3)' = $short; 'Documents folder' = [Environment]::GetFolderPath('MyDocuments') }
    foreach ($kind in $ExtraFolders.Keys) { $folders[$kind] = $ExtraFolders[$kind] }
    $names = [ordered]@{ 'user name' = $env:USERNAME; 'PC name' = $env:COMPUTERNAME; 'profile name' = (Split-Path -Leaf $userProfile) }

    $values = @()
    foreach ($kind in $folders.Keys) {
        $text = ([string]$folders[$kind]).Trim().TrimEnd('\', '/').Normalize([Text.NormalizationForm]::FormC)
        if ($text.Length -lt 4) { continue }
        $values += [pscustomobject]@{ Kind = $kind; Text = $text.Replace('/', '\'); IsName = $false; Boundary = $false }
        $values += [pscustomobject]@{ Kind = $kind; Text = $text.Replace('\', '/'); IsName = $false; Boundary = $false }
    }
    foreach ($kind in $names.Keys) {
        $text = ([string]$names[$kind]).Trim().Normalize([Text.NormalizationForm]::FormC)
        if ($text.Length -lt 2) { continue }
        $values += [pscustomobject]@{ Kind = $kind; Text = $text; IsName = $true; Boundary = ($text.Length -lt 4) }
    }
    return $values
}

# The first match of a value in the text, case ignored: anywhere, or with -Boundary only where no letter touches it.
function Find-PrivateValue([string]$Text, [string]$Value, [switch]$Boundary) {
    if ($Boundary) { return [regex]::Match($Text, '(?<!\p{L})' + [regex]::Escape($Value) + '(?!\p{L})', 'IgnoreCase') }
    return [regex]::Match($Text, [regex]::Escape($Value), 'IgnoreCase')
}

# Package: the release zip of Better Sandbox Start Options (plan docs/plans/release-0.9.0.md step 5; D-008 to D-010).
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File scripts\package.ps1
# Runs R1, stages artifacts\release\BetterSandboxStartOptions\ and writes artifacts\release\BetterSandboxStartOptions-<version>.zip
# with the module folder at the zip root. It uploads and deploys nothing. It refuses a version that differs between the
# project and SubModule.xml, any DLL but the mod's, and a DLL or pdb that holds a local folder (S4). A user or PC name in
# them is only a warning with its place, since metadata holds short type names (S10).
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'private-values.ps1')
$moduleId = 'BetterSandboxStartOptions'
$releaseDir = Join-Path $root 'artifacts\release'
$stage = Join-Path $releaseDir $moduleId

& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'r1.ps1')
if ($LASTEXITCODE -ne 0) { Write-Output 'Package stopped: R1 failed.'; exit 1 }

# One version in three places: the project, SubModule.xml and the zip name.
$project = [xml](Get-Content -Raw (Join-Path $root 'SandboxStartCustomization.csproj'))
$projectVersion = @($project.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ })[0]
$manifest = [xml](Get-Content -Raw (Join-Path $root 'SubModule.xml'))
$moduleVersion = $manifest.Module.Version.value
if ($manifest.Module.Id.value -ne $moduleId) { Write-Output ("Package refused: SubModule.xml id is '{0}', not {1}." -f $manifest.Module.Id.value, $moduleId); exit 1 }
if ($moduleVersion -ne "v$projectVersion") { Write-Output ("Package refused: SubModule.xml has {0}, the project has {1}." -f $moduleVersion, $projectVersion); exit 1 }
$zip = Join-Path $releaseDir ('{0}-{1}.zip' -f $moduleId, $moduleVersion)

# Stage a fixed file list.
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
$binStage = Join-Path $stage 'bin\Win64_Shipping_Client'
New-Item -ItemType Directory -Force $binStage | Out-Null
foreach ($name in @('SubModule.xml', 'README.md', 'CHANGELOG.md', 'LICENSE')) { Copy-Item -LiteralPath (Join-Path $root $name) -Destination $stage }
Copy-Item -LiteralPath (Join-Path $root 'ModuleData') -Destination $stage -Recurse
foreach ($extension in @('dll', 'pdb')) {
    Copy-Item -LiteralPath (Join-Path $root ('bin\Win64_Shipping_Client\{0}.{1}' -f $moduleId, $extension)) -Destination $binStage
}

$foreign = @(Get-ChildItem -LiteralPath $stage -Recurse -File -Filter '*.dll' | Where-Object { $_.Name -ne "$moduleId.dll" })
if ($foreign.Count -gt 0) { Write-Output ('Package refused: foreign DLL ' + $foreign[0].Name); exit 1 }

# Scan the binaries as raw bytes, UTF-8 and UTF-16LE text.
$privateValues = @(Get-PrivateValues -ExtraFolders @{ 'project folder' = $root })
$latin1 = [Text.Encoding]::GetEncoding(28591)
$refused = $false
foreach ($file in @(Get-ChildItem -LiteralPath $binStage -File)) {
    $bytes = [IO.File]::ReadAllBytes($file.FullName)
    # UTF-16 text in metadata can start at an odd byte (release review F4), so both alignments are read.
    $texts = [ordered]@{
        'bytes' = $latin1.GetString($bytes)
        'UTF-8' = [Text.Encoding]::UTF8.GetString($bytes)
        'UTF-16LE' = [Text.Encoding]::Unicode.GetString($bytes)
        'UTF-16LE, odd byte' = [Text.Encoding]::Unicode.GetString($bytes, 1, $bytes.Length - 1)
    }
    foreach ($encoding in $texts.Keys) {
        $text = $texts[$encoding]
        foreach ($value in $privateValues) {
            $match = Find-PrivateValue $text $value.Text -Boundary:$value.IsName
            if (-not $match.Success) { continue }
            if (-not $value.IsName) {
                Write-Output ('Package refused: {0} holds the {1} ({2}).' -f $file.Name, $value.Kind, $encoding)
                $refused = $true
                continue
            }

            $from = [Math]::Max(0, $match.Index - 16)
            $before = $text.Substring($from, $match.Index - $from) -replace '[^\x20-\x7E]', '.'
            $end = $match.Index + $match.Length
            $after = $text.Substring($end, [Math]::Min(16, $text.Length - $end)) -replace '[^\x20-\x7E]', '.'
            Write-Output ('Warning: {0} holds the {1} ({2}, character {3}): {4}[{1}]{5}' -f $file.Name, $value.Kind, $encoding, $match.Index, $before, $after)
        }
    }
}
if ($refused) { exit 1 }

# Zip entries use forward slashes, as the zip format requires.
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
$archive = [IO.Compression.ZipFile]::Open($zip, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in @(Get-ChildItem -LiteralPath $stage -Recurse -File | Sort-Object FullName)) {
        $entry = $moduleId + '/' + $file.FullName.Substring($stage.Length + 1).Replace('\', '/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $entry, [IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
}
finally { $archive.Dispose() }

$read = [IO.Compression.ZipFile]::OpenRead($zip)
try { $entries = @($read.Entries | ForEach-Object { '{0,8}  {1}' -f $_.Length, $_.FullName }) }
finally { $read.Dispose() }
Write-Output ('Package: ' + $zip.Substring($root.Length + 1))
$entries | ForEach-Object { Write-Output ('  ' + $_) }
Write-Output ('SHA256: ' + (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash)
exit 0

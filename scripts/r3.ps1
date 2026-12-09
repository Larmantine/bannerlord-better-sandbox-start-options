# R3: unattended in-game start check (D-006, docs/plans/r3-autotest.md).
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File scripts\r3.ps1 [-Scenario <name>] [-TimeoutMinutes 15] [-Deploy]
# -Deploy first runs r1.ps1 -Deploy; deploying needs the owner's word (CLAUDE.md). Without it the game's module DLL must
# already match the build. One game launch per scenario (scripts\r3-scenarios\*.txt). The script never starts while a
# Bannerlord process runs, and it stops only the process it started. Results and game logs go to artifacts\r3\.
param([string]$Scenario = '', [int]$TimeoutMinutes = 15, [switch]$Deploy)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$game = $env:BANNERLORD_GAME_DIR
if (-not $game) { Write-Output 'R3 refused: BANNERLORD_GAME_DIR is not set.'; exit 2 }
$bin = Join-Path $game 'bin\Win64_Shipping_Client'
$exe = Join-Path $bin 'Bannerlord.exe'
$outDir = Join-Path $root 'artifacts\r3'
$logDir = 'C:\ProgramData\Mount and Blade II Bannerlord\logs'
$scenarioDir = Join-Path $PSScriptRoot 'r3-scenarios'
New-Item -ItemType Directory -Force $outDir | Out-Null

if (Get-Process -Name 'Bannerlord*' -ErrorAction SilentlyContinue) {
    Write-Output 'R3 refused: a Bannerlord process is running. Close the game and the launcher, then run again.'
    exit 2
}

if ($Deploy) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'r1.ps1') -Deploy
    if ($LASTEXITCODE -ne 0) { Write-Output 'R3 stopped: R1 or the deploy failed. No game was started.'; exit 1 }
}
else {
    $built = Join-Path $root 'bin\Win64_Shipping_Client\BetterSandboxStartOptions.dll'
    $deployed = Join-Path $game 'Modules\BetterSandboxStartOptions\bin\Win64_Shipping_Client\BetterSandboxStartOptions.dll'
    $same = (Test-Path $built) -and (Test-Path $deployed) -and ((Get-FileHash $built).Hash -eq (Get-FileHash $deployed).Hash)
    if (-not $same) {
        Write-Output 'R3 refused: the game has a different build of the mod. Run with -Deploy (on the owner''s word).'
        exit 2
    }
}

# The smallest module set that runs the mod: no other mod can change the start (plan: Not in scope). War Sails
# (NavalDLC) needs StoryMode (its SubModule.xml, Optional="False"); without it the game exits while loading (S11).
$modules = @('Native', 'SandBoxCore', 'Sandbox')
foreach ($official in @('StoryMode', 'NavalDLC')) {
    if (Test-Path (Join-Path $game "Modules\$official\SubModule.xml")) { $modules += $official }
}
$modules += 'BetterSandboxStartOptions'
$arguments = '/singleplayer _MODULES_*' + ($modules -join '*') + '*_MODULES_ no_watchdog'

if ($Scenario) { $files = @(Get-Item (Join-Path $scenarioDir "$Scenario.txt")) }
else { $files = @(Get-ChildItem $scenarioDir -Filter '*.txt' | Sort-Object Name) }

function Get-LastValue([string]$path, [string]$key) {
    if (-not (Test-Path $path)) { return '' }
    $match = Select-String -Path $path -Pattern ('^' + [regex]::Escape($key) + ' = (.*)$') | Select-Object -Last 1
    if ($match) { return $match.Matches[0].Groups[1].Value }
    return ''
}

# Release plan step 6 (S1, S2, S9): each scenario writes its bug-report log into its own empty folder, never into the
# owner's Documents. That log must exist once, hold the start entry, and hold none of this PC's private values. The values
# are read here, apart from the mod's scrubber; its tokens are removed first. Names of 2-3 letters use the scrubber's rule.
function Test-SessionLog([string]$folder) {
    $logs = @(Get-ChildItem -LiteralPath $folder -Filter 'session-*.log' -File -ErrorAction SilentlyContinue)
    if ($logs.Count -ne 1) { return ('{0} session logs' -f $logs.Count) }
    $text = [IO.File]::ReadAllText($logs[0].FullName, [Text.Encoding]::UTF8)
    if ($text -notmatch '(?m)^\d\d:\d\d:\d\d\.\d{3}  Start ') { return 'no start entry' }
    $text = $text.Normalize([Text.NormalizationForm]::FormC)
    foreach ($token in @('<profile>', '<documents>', '<game>', '<user>', '<pc>')) { $text = $text.Replace($token, ' ') }
    foreach ($value in $privateValues) {
        if ((Find-PrivateValue $text $value.Text -Boundary:$value.Boundary).Success) { return ('leak: ' + $value.Kind) }
    }
    return 'ok'
}

. (Join-Path $PSScriptRoot 'private-values.ps1')
$privateValues = @(Get-PrivateValues -ExtraFolders @{ 'game folder' = $game })
$rows = @()
foreach ($file in $files) {
    $name = $file.BaseName
    $result = Join-Path $outDir "$name.result.txt"
    Remove-Item -Force -ErrorAction SilentlyContinue $result, "$result.tmp"
    $sessionDir = Join-Path $outDir ('logs\' + $name)
    if (Test-Path -LiteralPath $sessionDir) { Remove-Item -LiteralPath $sessionDir -Recurse -Force }
    New-Item -ItemType Directory -Force $sessionDir | Out-Null
    Write-Output ('{0}: launching the game at {1}' -f $name, (Get-Date -Format 'HH:mm:ss'))
    $env:SSC_AUTOTEST = '1'
    $env:SSC_AUTOTEST_SCENARIO = $file.FullName
    $env:SSC_AUTOTEST_RESULT = $result
    $env:SSC_AUTOTEST_LOGDIR = $sessionDir
    try { $process = Start-Process -FilePath $exe -ArgumentList $arguments -WorkingDirectory $bin -PassThru }
    finally { Remove-Item Env:SSC_AUTOTEST, Env:SSC_AUTOTEST_SCENARIO, Env:SSC_AUTOTEST_RESULT, Env:SSC_AUTOTEST_LOGDIR -ErrorAction SilentlyContinue }

    $deadline = (Get-Date).AddMinutes($TimeoutMinutes)
    $verdict = ''
    while (-not $verdict) {
        Start-Sleep -Seconds 5
        $verdict = Get-LastValue $result 'verdict'
        if ($verdict) { break }
        if ($process.HasExited) { $verdict = 'CRASH' }
        elseif ((Get-Date) -gt $deadline) { $verdict = 'TIMEOUT' }
    }

    # After a verdict the runner quits the game itself; wait up to 60 seconds. A timeout stops the game at once.
    if (-not $process.HasExited) {
        $waitMs = if ($verdict -eq 'TIMEOUT') { 0 } else { 60000 }
        if (-not $process.WaitForExit($waitMs)) {
            Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
            $process.WaitForExit(30000) | Out-Null
        }
    }

    $exceptions = 'n/a'
    $log = Join-Path $logDir ('rgl_log_{0}.txt' -f $process.Id)
    if (Test-Path $log) {
        $copy = Join-Path $outDir "$name.rgl_log.txt"
        Copy-Item -Force $log $copy
        $lines = @(Get-Content $copy)
        $marker = $lines | Select-String -Pattern 'R3: character creation ended' | Select-Object -First 1
        $exceptions = 0
        if ($marker -and $marker.LineNumber -lt $lines.Count) {
            $exceptions = @($lines[$marker.LineNumber..($lines.Count - 1)] | Where-Object { $_ -match 'Exception' }).Count
        }
    }

    $phase = Get-LastValue $result 'phase'
    $failed = @()
    if (Test-Path $result) { $failed = @(Select-String -Path $result -Pattern '^check\.\S+ = FAIL' | ForEach-Object { $_.Line }) }
    $logCheck = Test-SessionLog $sessionDir
    $rows += [pscustomobject]@{ Scenario = $name; Verdict = $verdict; Phase = $phase; FailedChecks = $failed.Count; ExceptionsAfterCreation = $exceptions; LogCheck = $logCheck }
    Write-Output ('{0}: {1} (phase {2}, failed checks {3}, exceptions after creation {4}, log check {5})' -f $name, $verdict, $phase, $failed.Count, $exceptions, $logCheck)
    $failed | ForEach-Object { Write-Output ('  ' + $_) }
    $errorText = Get-LastValue $result 'error'
    if ($errorText) { Write-Output ('  error: ' + $errorText.Substring(0, [Math]::Min(600, $errorText.Length))) }
}

Write-Output ''
Write-Output (($rows | Format-Table -AutoSize | Out-String -Width 200).TrimEnd())
$notPassed = @($rows | Where-Object { $_.Verdict -ne 'PASS' -or $_.LogCheck -ne 'ok' }).Count
if ($notPassed -eq 0) { exit 0 }
exit 1

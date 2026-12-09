# R1: quiet build + engine-free unit tests + L4 convention checks, optional deploy, short summary.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File scripts\r1.ps1 [-Deploy] [-NoTests]
# -Deploy copies the module into the game (owner only; the game must be closed). DeployToGame stays false otherwise.
param([switch]$Deploy, [switch]$NoTests)
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$outDir = Join-Path $root 'artifacts\r1'
New-Item -ItemType Directory -Force $outDir | Out-Null

$buildArgs = @('build', 'SandboxStartCustomization.csproj', '-c', 'Release', '-v', 'q', '-nologo')
if ($Deploy) {
    if (Get-Process -Name 'Bannerlord*' -ErrorAction SilentlyContinue) {
        Write-Output 'Deploy refused: Bannerlord is running. Close the game and run again.'
        exit 2
    }
    $buildArgs += '-p:DeployToGame=true'
}
$buildLog = & dotnet @buildArgs 2>&1
$buildOk = ($LASTEXITCODE -eq 0)
$buildLog | Out-File -Encoding utf8 (Join-Path $outDir 'build.log')
$warn = @($buildLog | Select-String -Pattern ': warning ' | ForEach-Object { $_.Line } | Sort-Object -Unique)
$err = @($buildLog | Select-String -Pattern ': error ' | ForEach-Object { $_.Line } | Sort-Object -Unique)
Write-Output ("Build: {0} warnings, {1} errors" -f $warn.Count, $err.Count)
$warn | Select-Object -First 10 | ForEach-Object { Write-Output ("  " + $_) }
$err | Select-Object -First 10 | ForEach-Object { Write-Output ("  " + $_) }
if (-not $buildOk) { exit 1 }

if ($Deploy) {
    # Quiet output hides the deploy message, so compare the built DLL with the game copy.
    $built = Join-Path $root 'bin\Win64_Shipping_Client\BetterSandboxStartOptions.dll'
    $game = Join-Path $env:BANNERLORD_GAME_DIR 'Modules\BetterSandboxStartOptions\bin\Win64_Shipping_Client\BetterSandboxStartOptions.dll'
    $same = (Test-Path $game) -and ((Get-FileHash $built).Hash -eq (Get-FileHash $game).Hash)
    Write-Output ("Deployed: " + $(if ($same) { 'yes, game DLL matches the build' } else { 'NO, game DLL differs from the build' }))
    if (-not $same) { exit 1 }

    # D-008 item 3: before the rename the module was deployed as SandboxStartCustomization. Remove that copy only when it is
    # exactly that folder, its SubModule.xml has that id, and neither it nor anything in it is a link (plan release-0.9.0 S5).
    $old = Join-Path $env:BANNERLORD_GAME_DIR 'Modules\SandboxStartCustomization'
    if (Test-Path -LiteralPath $old) {
        $xml = Join-Path $old 'SubModule.xml'
        $id = if (Test-Path -LiteralPath $xml) { ([xml](Get-Content -LiteralPath $xml -Raw)).Module.Id.value } else { '' }
        $items = @(Get-Item -LiteralPath $old -Force) + @(Get-ChildItem -LiteralPath $old -Recurse -Force -ErrorAction Stop)
        $links = @($items | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint })
        if ($id -ne 'SandboxStartCustomization') {
            Write-Output ("Old copy kept: its SubModule.xml id is '{0}', not SandboxStartCustomization." -f $id)
        } elseif ($links.Count -gt 0) {
            Write-Output ("Old copy kept: it holds {0} link(s)." -f $links.Count)
        } else {
            $files = @($items | Where-Object { -not $_.PSIsContainer })
            Remove-Item -LiteralPath $old -Recurse -Force
            Write-Output ("Old copy removed: Modules\SandboxStartCustomization ({0} files)" -f $files.Count)
        }
    }
}

if (-not $NoTests) {
    $testLog = & dotnet test 'SandboxStartCustomization.Tests\SandboxStartCustomization.Tests.csproj' -c Release -v q --nologo 2>&1
    $testOk = ($LASTEXITCODE -eq 0)
    $testLog | Out-File -Encoding utf8 (Join-Path $outDir 'test.log')
    $sum = $testLog | Select-String -Pattern '(Passed!|Failed!)' | Select-Object -Last 1
    $none = $testLog | Select-String -Pattern '(No test is available|path to test adapters can be specified)' | Select-Object -First 1
    $line = if ($sum) { $sum.Line.Trim() } elseif ($none) { 'none found (no Core code yet)' } else { 'no summary line, see artifacts\r1\test.log' }
    Write-Output ("Tests: " + $line)
    $testLog | Select-String -Pattern '\[FAIL\]' | Select-Object -First 10 | ForEach-Object { Write-Output ("  " + $_.Line.Trim()) }
    if (-not $testOk) { exit 1 }
}

$l4 = & python (Join-Path $PSScriptRoot 'check_conventions.py') 2>&1
$l4Ok = ($LASTEXITCODE -eq 0)
Write-Output ("L4: " + (($l4 | Select-Object -Last 1) -as [string]))
$l4 | Where-Object { $_ -like 'FAIL:*' } | Select-Object -First 10 | ForEach-Object { Write-Output ("  " + $_) }
if (-not $l4Ok) { exit 1 }
exit 0

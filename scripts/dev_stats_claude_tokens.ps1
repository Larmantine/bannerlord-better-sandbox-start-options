<#
.SYNOPSIS
    Sums Claude Code token usage from a session transcript (and its subagents) for docs/dev-stats/dev-log.csv.

.DESCRIPTION
    Claude Code writes one JSONL transcript per session under
    %USERPROFILE%\.claude\projects\<project-key>\<sessionId>.jsonl, and each subagent under
    <sessionId>\subagents\agent-*.jsonl with a .meta.json beside it (description, model).
    Every assistant message carries message.usage. A message can appear on more than one line (one per content
    block), so usage is counted once per message id. Use -Since / -Until (ISO 8601, UTC or local) to measure one
    step of a longer session.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts\dev_stats_claude_tokens.ps1 `
        -Transcript "$env:USERPROFILE\.claude\projects\C--Projects-CalradiaScorchedAndBound-v2\<sessionId>.jsonl" -IncludeSubagents
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Transcript,
    [switch]$IncludeSubagents,
    [string]$Since = '',
    [string]$Until = ''
)

$ErrorActionPreference = 'Stop'
$Invariant = [System.Globalization.CultureInfo]::InvariantCulture

function Convert-ToUtc([string]$Value) {
    if ([string]::IsNullOrWhiteSpace($Value)) { return $null }
    return [DateTime]::Parse($Value, $Invariant, [System.Globalization.DateTimeStyles]::AdjustToUniversal -bor [System.Globalization.DateTimeStyles]::AssumeLocal)
}

$sinceUtc = Convert-ToUtc $Since
$untilUtc = Convert-ToUtc $Until

$reId = [regex]'"id":"(msg_[^"]+)"'
$reModel = [regex]'"model":"([^"]+)"'
$reTime = [regex]'"timestamp":"([^"]+)"'
$reUsage = [regex]'"usage":\{"input_tokens":(\d+),"cache_creation_input_tokens":(\d+),"cache_read_input_tokens":(\d+),"output_tokens":(\d+)'

function Measure-Transcript([string]$Path, [string]$Label) {
    $seen = @{}
    $rows = @{}
    $reader = [System.IO.File]::OpenText($Path)
    try {
        while ($null -ne ($line = $reader.ReadLine())) {
            if ($line.IndexOf('"usage"') -lt 0) { continue }
            $u = $reUsage.Match($line)
            $id = $reId.Match($line)
            if (-not $u.Success -or -not $id.Success) { continue }
            if ($seen.ContainsKey($id.Groups[1].Value)) { continue }
            $t = $reTime.Match($line)
            if ($t.Success -and ($sinceUtc -or $untilUtc)) {
                $ts = Convert-ToUtc $t.Groups[1].Value
                if ($sinceUtc -and $ts -lt $sinceUtc) { continue }
                if ($untilUtc -and $ts -gt $untilUtc) { continue }
            }
            $seen[$id.Groups[1].Value] = $true
            $m = $reModel.Match($line)
            $model = if ($m.Success) { $m.Groups[1].Value } else { 'unknown' }
            if (-not $rows.ContainsKey($model)) {
                $rows[$model] = [pscustomobject]@{ Source = $Label; Model = $model; Messages = 0; Input = [long]0; CacheWrite = [long]0; CacheRead = [long]0; Output = [long]0 }
            }
            $r = $rows[$model]
            $r.Messages++
            $r.Input += [long]$u.Groups[1].Value
            $r.CacheWrite += [long]$u.Groups[2].Value
            $r.CacheRead += [long]$u.Groups[3].Value
            $r.Output += [long]$u.Groups[4].Value
        }
    }
    finally {
        $reader.Dispose()
    }

    return $rows.Values
}

$resolved = (Resolve-Path -LiteralPath $Transcript).Path
$all = @()
$all += Measure-Transcript $resolved 'main'

if ($IncludeSubagents) {
    $subDir = Join-Path ([System.IO.Path]::ChangeExtension($resolved, $null).TrimEnd('.')) 'subagents'
    if (Test-Path -LiteralPath $subDir) {
        foreach ($file in Get-ChildItem -LiteralPath $subDir -Filter 'agent-*.jsonl') {
            $label = $file.BaseName
            $meta = Join-Path $subDir ($file.BaseName + '.meta.json')
            if (Test-Path -LiteralPath $meta) {
                $desc = (Get-Content -LiteralPath $meta -Raw | ConvertFrom-Json).description
                if ($desc) { $label = 'subagent: ' + $desc }
            }
            $all += Measure-Transcript $file.FullName $label
        }
    }
}

$all = $all | Where-Object { $_.Messages -gt 0 }
$all | Format-Table Source, Model, Messages, Input, CacheWrite, CacheRead, Output -AutoSize | Out-String -Width 200 | Write-Output

$sum = [pscustomobject]@{
    Messages   = ($all | Measure-Object Messages -Sum).Sum
    Input      = ($all | Measure-Object Input -Sum).Sum
    CacheWrite = ($all | Measure-Object CacheWrite -Sum).Sum
    CacheRead  = ($all | Measure-Object CacheRead -Sum).Sum
    Output     = ($all | Measure-Object Output -Sum).Sum
}
$fresh = $sum.Input + $sum.CacheWrite
Write-Output ([string]::Format($Invariant,
    'TOTAL messages={0} input={1} cache_write={2} cache_read={3} output={4} | dev-log: tokens_in={5} tokens_cached={3} tokens_out={4}',
    $sum.Messages, $sum.Input, $sum.CacheWrite, $sum.CacheRead, $sum.Output, $fresh))

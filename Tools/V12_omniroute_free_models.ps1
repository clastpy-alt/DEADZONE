# V12/V13 — CheaperInference free models via OmniRoute (synthetic benchmarks, no project secrets).
# Usage: pwsh -NoProfile -File Tools/V12_omniroute_free_models.ps1 [-DevBenchmark]
#        $env:V12_INCLUDE_NEMOTRON='1'; pwsh ... (Nemotron tests)
# Requires: OmniRoute http://127.0.0.1:20128 or -DirectCi with CHEAPERINFERENCE_API_KEY in env (never commit).

param(
    [string]$OmniBase = 'http://127.0.0.1:20128/v1',
    [string]$CiBase = 'https://api.cheaperinference.com/v1',
    [switch]$DirectCi,
    [switch]$DevBenchmark,
    [int]$MaxOutput = 512,
    [int]$ContextBudget = 128000
)

$ErrorActionPreference = 'Stop'
$report = [ordered]@{
    generatedAt = (Get-Date).ToString('o')
    omnirouteBase = $OmniBase
    directCheaperInference = [bool]$DirectCi
    devBenchmark = [bool]$DevBenchmark
    models = @('flint-v1.0', 'glyph-cluster', 'nemotron-3.5-lightning-free')
    tests = @()
    summary = @{}
}

function Get-AuthHeader {
    if ($env:OMNIROUTE_API_KEY) { return @{ Authorization = "Bearer $($env:OMNIROUTE_API_KEY)" } }
    if ($env:OPENAI_API_KEY) { return @{ Authorization = "Bearer $($env:OPENAI_API_KEY)" } }
    if ($env:ANTHROPIC_API_KEY) { return @{ 'x-api-key' = $env:ANTHROPIC_API_KEY } }
    if ($env:CHEAPERINFERENCE_API_KEY) { return @{ Authorization = "Bearer $($env:CHEAPERINFERENCE_API_KEY)" } }
    throw 'No API key in env (OMNIROUTE_API_KEY, OPENAI_API_KEY, ANTHROPIC_API_KEY, or CHEAPERINFERENCE_API_KEY).'
}

function Invoke-JsonPost($Uri, $Body, $Headers) {
    $json = $Body | ConvertTo-Json -Depth 12 -Compress
    return Invoke-RestMethod -Uri $Uri -Method Post -Headers ($Headers + @{ 'Content-Type' = 'application/json' }) -Body $json -TimeoutSec 120
}

function Get-BilledCost($resp) {
    if ($resp.billing -and $resp.billing.billed_cost_usd) { return [decimal]$resp.billing.billed_cost_usd }
    if ($resp.usage -and $resp.usage.cost) { return [decimal]$resp.usage.cost }
    return $null
}

$auth = Get-AuthHeader
$chatBase = if ($DirectCi) { $CiBase } else { $OmniBase }

try {
    $freeUri = if ($DirectCi) { "$CiBase/models?free=true" } else { "$OmniBase/models?free=true" }
    $freeList = Invoke-RestMethod -Uri $freeUri -Headers $auth -TimeoutSec 60
    $ids = @($freeList.data | ForEach-Object { $_.id })
    $report.summary.freeCatalogCount = $ids.Count
    $report.summary.freeCatalogIds = $ids
    foreach ($id in @('flint-v1.0', 'glyph-cluster', 'nemotron-3.5-lightning-free')) {
        $m = $freeList.data | Where-Object { $_.id -eq $id } | Select-Object -First 1
        if ($m) {
            $report.summary["free_$($id.Replace('.','_'))"] = @{
                is_free = $m.is_free
                input = $m.pricing.input_per_million
                output = $m.pricing.output_per_million
            }
        }
    }
} catch {
    $report.summary.freeCatalogError = $_.Exception.Message
}

function Test-Model($alias, $modelId) {
    $row = [ordered]@{ model = $alias; modelId = $modelId; connection = 'FAIL'; streaming = 'SKIP'; tools = 'SKIP'; json = 'SKIP'; costUsd = $null; latencyMs = $null; notes = @() }

    $body = @{
        model = $modelId
        max_tokens = $MaxOutput
        reasoning_effort = 'medium'
        messages = @(@{ role = 'user'; content = 'Reply with exactly: PONG' })
        stream = $false
    }
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    try {
        $r = Invoke-JsonPost "$chatBase/chat/completions" $body $auth
        $sw.Stop()
        $row.latencyMs = $sw.ElapsedMilliseconds
        $row.connection = if ($r.choices[0].message.content) { 'OK' } else { 'EMPTY' }
        $row.costUsd = Get-BilledCost $r
        if ($null -ne $row.costUsd -and $row.costUsd -gt 0) { $row.notes += 'NON_ZERO_COST' }
    } catch {
        $sw.Stop()
        $row.notes += $_.Exception.Message
        $report.tests += [pscustomobject]$row
        return
    }

    try {
        $body.stream = $true
        $body.stream_options = @{ include_usage = $true }
        $req = [System.Net.HttpWebRequest]::Create("$chatBase/chat/completions")
        $req.Method = 'POST'
        $req.ContentType = 'application/json'
        foreach ($k in $auth.Keys) { $req.Headers[$k] = $auth[$k] }
        $bytes = [Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Depth 8))
        $req.ContentLength = $bytes.Length
        $stream = $req.GetRequestStream()
        $stream.Write($bytes, 0, $bytes.Length)
        $stream.Close()
        $resp = $req.GetResponse()
        $reader = New-Object System.IO.StreamReader($resp.GetResponseStream())
        $first = $reader.ReadLine()
        $row.streaming = if ($first -and $first -match 'data:') { 'OK' } else { 'BAD' }
        $reader.Close()
    } catch {
        $row.streaming = 'FAIL'
        $row.notes += "stream: $($_.Exception.Message)"
    }

    $toolBody = @{
        model = $modelId
        max_tokens = 256
        messages = @(@{ role = 'user'; content = 'Call add with a=2 b=3' })
        tools = @(@{
            type = 'function'
            function = @{
                name = 'add'
                description = 'Add two integers'
                parameters = @{
                    type = 'object'
                    properties = @{ a = @{ type = 'integer' }; b = @{ type = 'integer' } }
                    required = @('a', 'b')
                }
            }
        })
        tool_choice = 'auto'
    }
    try {
        $tr = Invoke-JsonPost "$chatBase/chat/completions" $toolBody $auth
        $tc = $tr.choices[0].message.tool_calls
        if ($tc -and $tc[0].function.name -eq 'add') {
            $args = $tc[0].function.arguments | ConvertFrom-Json
            $row.tools = if ($args.a -eq 2 -and $args.b -eq 3) { 'OK' } else { 'BAD_ARGS' }
        } else { $row.tools = 'NO_CALL' }
    } catch {
        $row.tools = 'FAIL'
        $row.notes += "tools: $($_.Exception.Message)"
    }

    $jsonBody = @{
        model = $modelId
        max_tokens = 128
        response_format = @{ type = 'json_object' }
        messages = @(@{ role = 'user'; content = 'Return JSON: {"answer":42}' })
    }
    try {
        $jr = Invoke-JsonPost "$chatBase/chat/completions" $jsonBody $auth
        $parsed = $jr.choices[0].message.content | ConvertFrom-Json
        $row.json = if ($parsed.answer -eq 42) { 'OK' } else { 'BAD' }
    } catch {
        $row.json = 'FAIL'
        $row.notes += "json: $($_.Exception.Message)"
    }

    $report.tests += [pscustomobject]$row
}

foreach ($pair in @(
    @{ alias = 'cheaperinference/flint-v1.0'; id = if ($DirectCi) { 'flint-v1.0' } else { 'cheaperinference/flint-v1.0' } },
    @{ alias = 'cheaperinference/glyph-cluster'; id = if ($DirectCi) { 'glyph-cluster' } else { 'cheaperinference/glyph-cluster' } }
)) {
    Test-Model $pair.alias $pair.id
}

if ($env:V12_INCLUDE_NEMOTRON -eq '1') {
    $nid = if ($DirectCi) { 'nemotron-3.5-lightning-free' } else { 'cheaperinference/nemotron-3.5-lightning-free' }
    Test-Model 'cheaperinference/nemotron-3.5-lightning-free' $nid
}

if ($DevBenchmark) {
    $report.devTests = @()
    $devPrompts = @(
        @{ id = 'unity-cs'; prompt = 'Write a minimal C# NUnit test method named Adds_Works that asserts 2+2==4. Code only.'; max = 256 },
        @{ id = 'python-script'; prompt = 'Write a 3-line Python script that prints the square of 7. Code only.'; max = 128 }
    )
    foreach ($pair in @(
        @{ alias = 'cheaperinference/flint-v1.0'; id = if ($DirectCi) { 'flint-v1.0' } else { 'cheaperinference/flint-v1.0' } },
        @{ alias = 'cheaperinference/glyph-cluster'; id = if ($DirectCi) { 'glyph-cluster' } else { 'cheaperinference/glyph-cluster' } }
    )) {
        foreach ($dp in $devPrompts) {
            $sw = [System.Diagnostics.Stopwatch]::StartNew()
            $row = [ordered]@{ model = $pair.alias; task = $dp.id; ok = $false; latencyMs = $null; costUsd = $null; note = '' }
            try {
                $body = @{
                    model = $pair.id
                    max_tokens = $dp.max
                    messages = @(@{ role = 'user'; content = $dp.prompt })
                }
                $r = Invoke-JsonPost "$chatBase/chat/completions" $body $auth
                $sw.Stop()
                $text = $r.choices[0].message.content
                $row.latencyMs = $sw.ElapsedMilliseconds
                $row.costUsd = Get-BilledCost $r
                if ($null -ne $row.costUsd -and $row.costUsd -gt 0) { $row.note = 'NON_ZERO_COST' }
                switch ($dp.id) {
                    'unity-cs' { $row.ok = ($text -match 'Adds_Works' -and $text -match 'Assert') }
                    'python-script' { $row.ok = ($text -match '49' -or $text -match '\*\*2') }
                    default { $row.ok = ($text.Length -gt 10) }
                }
            } catch {
                $sw.Stop()
                $row.note = $_.Exception.Message
            }
            $report.devTests += [pscustomobject]$row
        }
    }
}

$outDir = Join-Path $PSScriptRoot '..\Logs'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$outPath = Join-Path $outDir 'v12_omniroute_benchmark.json'
$report | ConvertTo-Json -Depth 8 | Set-Content -Path $outPath -Encoding utf8
Write-Output "Wrote $outPath"
$report.tests | Format-Table -AutoSize
if ($DevBenchmark -and $report.devTests) { $report.devTests | Format-Table -AutoSize }
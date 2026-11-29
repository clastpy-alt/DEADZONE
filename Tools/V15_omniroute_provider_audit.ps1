# V15 — OmniRoute provider audit (Gemini-first; CheaperInference out of scope).
# Run from repo root (PowerShell or: pwsh -NoProfile -File "./Tools/V15_omniroute_provider_audit.ps1")
# Auth: OMNIROUTE_API_KEY, or OPENAI_API_KEY / ANTHROPIC_API_KEY as OmniRoute accepts.
# Bash/Git-Bash: use export VAR=value — not $env:VAR (that is PowerShell-only).

param(
    [string]$OmniBase = 'http://127.0.0.1:20128',
    [switch]$DevBenchmark,
    [switch]$IncludeDeepSeek,
    [switch]$IncludeGroq,
    [switch]$IncludeOpenRouter,
    [int]$MaxOutput = 512,
    [int]$RequestDelaySec = 2
)

$ErrorActionPreference = 'Stop'
$v1 = "$OmniBase/v1"
$report = [ordered]@{
    generatedAt = (Get-Date).ToString('o')
    omnirouteBase = $OmniBase
    phase = 'V15'
    excludedProviders = @('cheaperinference', 'cerebras')
    providers = @()
    modelTests = @()
    summary = @{}
}

function Get-AuthHeader {
    if ($env:OMNIROUTE_API_KEY) { return @{ Authorization = "Bearer $($env:OMNIROUTE_API_KEY)" } }
    if ($env:OPENAI_API_KEY) { return @{ Authorization = "Bearer $($env:OPENAI_API_KEY)" } }
    if ($env:ANTHROPIC_API_KEY) { return @{ 'x-api-key' = $env:ANTHROPIC_API_KEY } }
    throw 'No API key in env (OMNIROUTE_API_KEY, OPENAI_API_KEY, or ANTHROPIC_API_KEY).'
}

function Invoke-JsonPost($Uri, $Body, $Headers) {
    Start-Sleep -Seconds $RequestDelaySec
    $json = $Body | ConvertTo-Json -Depth 12 -Compress
    return Invoke-RestMethod -Uri $Uri -Method Post -Headers ($Headers + @{ 'Content-Type' = 'application/json' }) -Body $json -TimeoutSec 120
}

function Get-BilledCost($resp) {
    if ($resp.billing -and $null -ne $resp.billing.billed_cost_usd) { return [decimal]$resp.billing.billed_cost_usd }
    if ($resp.usage -and $null -ne $resp.usage.cost) { return [decimal]$resp.usage.cost }
    return $null
}

try {
    $report.summary.health = Invoke-RestMethod -Uri "$OmniBase/api/health" -TimeoutSec 15
} catch {
    $report.summary.healthError = $_.Exception.Message
}

$auth = $null
try {
    $auth = Get-AuthHeader
    $report.summary.auth = 'OK'
} catch {
    $report.summary.authError = $_.Exception.Message
}

if ($auth) {
    try {
        $models = Invoke-RestMethod -Uri "$v1/models" -Headers $auth -TimeoutSec 60
        $ids = @($models.data | ForEach-Object { $_.id })
        $report.summary.modelCount = $ids.Count
        $prefixes = @('gemini/', 'ds/', 'deepseek/', 'cc/', 'cx/', 'cu/', 'groq/', 'openrouter/', 'nvidia/', 'nim/')
        foreach ($p in $prefixes) {
            $subset = @($ids | Where-Object { $_ -like "$p*" })
            if ($subset.Count -gt 0) {
                $report.providers += [ordered]@{
                    prefix = $p
                    count = $subset.Count
                    sample = $subset | Select-Object -First 8
                }
            }
        }
        $geminiFreeish = @($ids | Where-Object { $_ -match 'flash-lite|flash-lite-preview' })
        $report.summary.geminiFlashLiteIds = $geminiFreeish
    } catch {
        $report.summary.modelsError = $_.Exception.Message
    }
}

function Test-ChatModel($modelId, $label) {
    $row = [ordered]@{
        provider = $label
        model = $modelId
        connection = 'FAIL'
        streaming = 'SKIP'
        tools = 'SKIP'
        json = 'SKIP'
        latencyMs = $null
        costUsd = $null
        httpHint = ''
        notes = @()
    }
    $body = @{
        model = $modelId
        max_tokens = $MaxOutput
        messages = @(@{ role = 'user'; content = 'Reply with exactly: PONG' })
        stream = $false
    }
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    try {
        $r = Invoke-JsonPost "$v1/chat/completions" $body $auth
        $sw.Stop()
        $row.latencyMs = $sw.ElapsedMilliseconds
        $row.connection = if ($r.choices[0].message.content) { 'OK' } else { 'EMPTY' }
        $row.costUsd = Get-BilledCost $r
        if ($null -ne $row.costUsd -and $row.costUsd -gt 0) { $row.notes += 'NON_ZERO_COST' }
    } catch {
        $sw.Stop()
        $msg = $_.Exception.Message
        $row.httpHint = $msg
        if ($msg -match '429') { $row.connection = 'COOLDOWN' }
        elseif ($msg -match '402') { $row.connection = 'PAID_BALANCE_REQUIRED' }
        else { $row.connection = 'FAIL' }
        $report.modelTests += [pscustomobject]$row
        return
    }

    try {
        $body.stream = $true
        $req = [System.Net.HttpWebRequest]::Create("$v1/chat/completions")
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
        $tr = Invoke-JsonPost "$v1/chat/completions" $toolBody $auth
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
        $jr = Invoke-JsonPost "$v1/chat/completions" $jsonBody $auth
        $parsed = $jr.choices[0].message.content | ConvertFrom-Json
        $row.json = if ($parsed.answer -eq 42) { 'OK' } else { 'BAD' }
    } catch {
        $row.json = 'FAIL'
        $row.notes += "json: $($_.Exception.Message)"
    }

    $report.modelTests += [pscustomobject]$row
}

if ($auth) {
    $coreModels = @(
        @{ id = 'gemini/gemini-3.1-flash-lite'; label = 'Google AI Studio (Gemini)' }
    )
    if ($IncludeDeepSeek) {
        $coreModels += @{ id = 'ds/deepseek-chat'; label = 'DeepSeek' }
    }
    if ($IncludeGroq -and $env:GROQ_API_KEY) {
        $coreModels += @{ id = 'groq/openai/gpt-oss-20b'; label = 'Groq' }
    }
    if ($IncludeOpenRouter -and $env:OPENROUTER_API_KEY) {
        $coreModels += @{ id = 'openrouter/meta-llama/llama-3.3-70b-instruct:free'; label = 'OpenRouter :free' }
    }
    foreach ($m in $coreModels) {
        Test-ChatModel $m.id $m.label
    }
}

if ($DevBenchmark -and $auth) {
    $report.devTests = @()
    $dp = @{ prompt = 'Write a minimal C# NUnit test Adds_Works asserting 2+2==4. Code only.'; max = 256 }
    foreach ($modelId in @('gemini/gemini-3.1-flash-lite')) {
        $sw = [System.Diagnostics.Stopwatch]::StartNew()
        $row = [ordered]@{ model = $modelId; task = 'unity-cs'; ok = $false; latencyMs = $null; note = '' }
        try {
            $body = @{ model = $modelId; max_tokens = $dp.max; messages = @(@{ role = 'user'; content = $dp.prompt }) }
            $r = Invoke-JsonPost "$v1/chat/completions" $body $auth
            $sw.Stop()
            $text = $r.choices[0].message.content
            $row.latencyMs = $sw.ElapsedMilliseconds
            $row.ok = ($text -match 'Adds_Works' -and $text -match 'Assert')
        } catch {
            $sw.Stop()
            $row.note = $_.Exception.Message
        }
        $report.devTests += [pscustomobject]$row
    }
}

$outDir = Join-Path $PSScriptRoot '..\Logs'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$outPath = Join-Path $outDir 'v15_omniroute_benchmark.json'
$report | ConvertTo-Json -Depth 10 | Set-Content -Path $outPath -Encoding utf8
Write-Output "Wrote $outPath"
if ($report.modelTests) { $report.modelTests | Format-Table -AutoSize }
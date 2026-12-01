# DEADZONE QA gate (01.6): clean-checkout build + EditMode + PlayMode + archived reports.
# Usage (Unity Editor must NOT have the tested project open):
#   pwsh -File Tools/qa_all.ps1                 # tests the working tree
#   pwsh -File Tools/qa_all.ps1 -Clean          # clones the last commit into a temp folder and tests that (proves a clean checkout builds)
#   pwsh -File Tools/qa_all.ps1 -SkipPlayMode   # EditMode only
# Result: Reports/qa/<timestamp>/{summary.md,summary.json,editmode.xml,playmode.xml,*.log}. Exit code 0 = all PASS.
# Each step is PASS, FAIL or BLOCKED (missing Unity version, project locked by an open Editor, timeout). Nothing is pushed or published.
param(
    [switch]$Clean,
    [switch]$SkipPlayMode,
    [int]$TimeoutMinutes = 40
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'heavy_operation_guard.ps1')
$lease = Enter-HeavyOperation -ProjectRoot $root
try {
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $out = Join-Path $root "Reports\qa\$stamp"
    New-Item -ItemType Directory -Force $out | Out-Null

    $versionLine = Select-String -Path (Join-Path $root 'ProjectSettings\ProjectVersion.txt') -Pattern '^m_EditorVersion:\s*(\S+)' | Select-Object -First 1
    $version = $versionLine.Matches[0].Groups[1].Value
    $unity = if ($env:DEADZONE_UNITY) { $env:DEADZONE_UNITY } else { "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe" }
    $commit = (git -C $root rev-parse --short HEAD).Trim()
    $dirty = (git -C $root status --porcelain --untracked-files=no | Measure-Object).Count

    $steps = [ordered]@{}
    function Set-Step([string]$name, [string]$status, [string]$detail) {
        $steps[$name] = [ordered]@{ status = $status; detail = $detail }
        Write-Host ('[{0}] {1}: {2}' -f $status, $name, $detail)
    }

    function Read-TestRun([string]$xmlPath) {
        if (-not (Test-Path $xmlPath)) { return $null }
        [xml]$doc = Get-Content -LiteralPath $xmlPath -Raw
        $run = $doc.'test-run'
        return [ordered]@{ total = [int]$run.total; passed = [int]$run.passed; failed = [int]$run.failed; skipped = [int]$run.skipped; inconclusive = [int]$run.inconclusive }
    }

    function Invoke-UnityTests([string]$project, [string]$platform, [string]$label) {
        $xml = Join-Path $out "$label.xml"
        $log = Join-Path $out "$label.log"
        $unityArgs = @('-batchmode', '-projectPath', "`"$project`"", '-runTests', '-testPlatform', $platform, '-testResults', "`"$xml`"", '-logFile', "`"$log`"")
        if ($platform -eq 'EditMode') { $unityArgs = @('-nographics') + $unityArgs }
        $process = Start-Process -FilePath $unity -ArgumentList $unityArgs -PassThru
        if (-not $process.WaitForExit($TimeoutMinutes * 60 * 1000)) {
            Stop-Process -Id $process.Id -Force
            Set-Step $label 'BLOCKED' "timeout after $TimeoutMinutes min (see $label.log)"
            return
        }
        $result = Read-TestRun $xml
        if ($null -eq $result) { Set-Step $label 'BLOCKED' "no result file (exit $($process.ExitCode)); see $label.log)"; return }
        $compileErrors = (Select-String -Path $log -Pattern 'error CS\d+' -ErrorAction SilentlyContinue | Measure-Object).Count
        $status = if ($result.failed -eq 0 -and $compileErrors -eq 0) { 'PASS' } else { 'FAIL' }
        Set-Step $label $status ("{0} total, {1} passed, {2} failed, {3} skipped, {4} compile errors" -f $result.total, $result.passed, $result.failed, $result.skipped, $compileErrors)
    }

    # ---- 0. environment
    if (-not (Test-Path $unity)) {
        Set-Step 'unity' 'BLOCKED' "Unity $version not found at $unity (set DEADZONE_UNITY to override)"
    }
    else { Set-Step 'unity' 'PASS' "Unity $version" }

    # File integrity (line-number prefixes, JSON, C# brackets, Markdown fences); a failure here is a real defect, not a block.
    $integrity = (& python -I (Join-Path $root 'Tools\file_integrity.py') 2>&1) -join "`n"
    $integrityLast = ($integrity -split "`n" | Select-Object -Last 1)
    Set-Step 'file-integrity' ($(if ($LASTEXITCODE -eq 0) { 'PASS' } else { 'FAIL' })) $integrityLast

    $project = $root
    if ($steps['unity'].status -eq 'PASS') {
        if ($Clean) {
            $project = Join-Path ([IO.Path]::GetTempPath()) "deadzone-clean-$stamp"
            git clone --local --quiet $root $project
            Set-Step 'clean-checkout' 'PASS' "cloned HEAD $commit to $project (uncommitted changes are NOT included, that is the point)"
        }
        else {
            $lock = Join-Path $root 'Temp\UnityLockfile'
            $editorOpen = (Test-Path $lock) -and ((Get-Process Unity -ErrorAction SilentlyContinue | Measure-Object).Count -gt 0)
            if ($editorOpen) { Set-Step 'project-lock' 'BLOCKED' 'a Unity Editor seems to have this project open; close it or use -Clean' }
        }
    }

    # ---- 1. unity runs
    $blocked = $steps.Values | Where-Object { $_.status -eq 'BLOCKED' }
    if (-not $blocked) {
        Invoke-UnityTests $project 'EditMode' 'editmode'
        if (-not $SkipPlayMode) { Invoke-UnityTests $project 'PlayMode' 'playmode' }
    }

    # ---- 2. report
    $overall = if ($steps.Values | Where-Object { $_.status -ne 'PASS' }) { 'NOT PASS' } else { 'PASS' }
    $summary = [ordered]@{ stamp = $stamp; commit = $commit; uncommittedTrackedChanges = $dirty; clean = [bool]$Clean; unity = $version; overall = $overall; steps = $steps }
    $summary | ConvertTo-Json -Depth 5 | Set-Content -Path (Join-Path $out 'summary.json') -Encoding utf8
    $lines = @("# QA $stamp", '', "Commit $commit, tracked uncommitted changes: $dirty, clean checkout: $([bool]$Clean), Unity $version", '', '| Step | Status | Detail |', '| --- | --- | --- |')
    foreach ($key in $steps.Keys) { $lines += ('| {0} | {1} | {2} |' -f $key, $steps[$key].status, $steps[$key].detail) }
    $lines += ''; $lines += "Overall: **$overall**"
    $lines | Set-Content -Path (Join-Path $out 'summary.md') -Encoding utf8
    Write-Host "Report: $out"
    if ($overall -eq 'PASS') { exit 0 } else { exit 1 }
} finally {
    $lease.Dispose()
}
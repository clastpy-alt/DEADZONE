# DEADZONE quick test runner on a persistent work clone (01.6): runs a filtered Unity test run WITHOUT touching an open Editor.
# The clone keeps its Library folder, so after the first import (about 8 minutes) a run only recompiles what changed.
# Only committed work is tested (git pull from this repository), which also catches files that were forgotten in the commit.
# Usage:
#   pwsh -File Tools/qa_quick.ps1 -Platform PlayMode -Filter Deadzone.Tests.PlayMode.WorldMapViewPlayModeTests
#   pwsh -File Tools/qa_quick.ps1 -Platform EditMode            # all EditMode tests
# Output: <work>\Reports\quick\<platform>.xml / .log and a one-line result. Exit code 0 = no failed tests and no compile errors.
# One Unity instance can hold a project at a time: when several tools or agents test at once, give each its own clone with -Work (a second Unity on
# the same clone exits at once and reports 'no result file'). Example: -Work $env:USERPROFILE\dz-qa-b (the first run imports the project, about 10 minutes).
param(
    [ValidateSet('EditMode', 'PlayMode')][string]$Platform = 'EditMode',
    [string]$Filter = '',
    [string]$Work = (Join-Path $env:USERPROFILE 'dz-qa'),
    [int]$TimeoutMinutes = 40
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$version = (Select-String -Path (Join-Path $root 'ProjectSettings\ProjectVersion.txt') -Pattern '^m_EditorVersion:\s*(\S+)').Matches[0].Groups[1].Value
$unity = if ($env:DEADZONE_UNITY) { $env:DEADZONE_UNITY } else { "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe" }
if (-not (Test-Path $unity)) { Write-Host "[BLOCKED] Unity $version not found"; exit 3 }

if (-not (Test-Path (Join-Path $Work '.git'))) {
    Write-Host "Creating work clone at $Work (first import is slow)"
    git clone --local --quiet $root $Work
}
else {
    # The work clone is disposable: files that earlier test runs wrote (screenshots, reports) must not block the update.
    git -C $Work reset --hard --quiet
    git -C $Work clean -fd --quiet
    git -C $Work pull --quiet --ff-only $root HEAD
    if ($LASTEXITCODE -ne 0) { Write-Host "[BLOCKED] could not update the work clone"; exit 6 }
}
$commit = (git -C $Work rev-parse --short HEAD).Trim()
$out = Join-Path $Work 'Reports\quick'
New-Item -ItemType Directory -Force $out | Out-Null
$xml = Join-Path $out "$Platform.xml"
$log = Join-Path $out "$Platform.log"
Remove-Item $xml -ErrorAction SilentlyContinue

$unityArgs = @('-batchmode', '-projectPath', "`"$Work`"", '-runTests', '-testPlatform', $Platform, '-testResults', "`"$xml`"", '-logFile', "`"$log`"")
if ($Platform -eq 'EditMode') { $unityArgs = @('-nographics') + $unityArgs }
if ($Filter) { $unityArgs += @('-testFilter', "`"$Filter`"") }
$process = Start-Process -FilePath $unity -ArgumentList $unityArgs -PassThru
if (-not $process.WaitForExit($TimeoutMinutes * 60 * 1000)) { Stop-Process -Id $process.Id -Force; Write-Host "[BLOCKED] timeout after $TimeoutMinutes min, see $log"; exit 4 }
if (-not (Test-Path $xml)) { Write-Host "[BLOCKED] no result file (exit $($process.ExitCode)), see $log"; exit 5 }

[xml]$doc = Get-Content -LiteralPath $xml -Raw
$run = $doc.'test-run'
$compile = (Select-String -Path $log -Pattern 'error CS\d+' -ErrorAction SilentlyContinue | Measure-Object).Count
$status = if ([int]$run.failed -eq 0 -and $compile -eq 0) { 'PASS' } else { 'FAIL' }
Write-Host ("[{0}] {1} @ {2}: {3} total, {4} passed, {5} failed, {6} skipped, {7} compile errors" -f $status, $Platform, $commit, $run.total, $run.passed, $run.failed, $run.skipped, $compile)
if ($status -ne 'PASS') {
    foreach ($case in $doc.SelectNodes("//test-case[@result='Failed']")) { Write-Host ("  FAILED: " + $case.fullname) }
    exit 1
}
exit 0

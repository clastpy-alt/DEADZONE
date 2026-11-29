# Guarded staging -> isolated smoke -> promotion. Does not close any user application.
[CmdletBinding()]
param([ValidateRange(10,120)][int]$SmokeSeconds = 20)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'heavy_operation_guard.ps1')
$lease = Enter-HeavyOperation -ProjectRoot $root
try {
    $unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe'
    $logs = Join-Path $root 'Logs'
    $buildLog = Join-Path $logs 'windows_recovery_build.log'
    $staging = Join-Path $root 'Builds\Windows\_Staging'
    $playtest = Join-Path $root 'Builds\Windows\Playtest'
    $previous = Join-Path $root 'Builds\Windows\_Previous'
    if (Test-Path $previous) { throw 'A previous build backup exists; inspect it before another promotion.' }
    if (Get-Process DEADZONE -ErrorAction SilentlyContinue) { throw 'The game is running; no replacement attempted.' }

    $build = Start-Process -FilePath $unity -ArgumentList @('-batchmode', '-quit', '-job-worker-count', '2',
        '-projectPath', "`"$root`"", '-executeMethod', 'Deadzone.EditorTools.WindowsBuildTools.BuildStagedBatch',
        '-logFile', "`"$buildLog`"") -PassThru
    if (-not $build.WaitForExit(2400000)) { throw 'Build exceeded 40 minutes; left running for inspection, no promotion.' }
    if ($build.ExitCode -ne 0) { throw "Unity build exit $($build.ExitCode); old playtest preserved." }
    $candidate = Join-Path $staging 'DEADZONE.exe'
    if (-not (Test-Path $candidate)) { throw 'Staged executable missing.' }
    $bytes = (Get-ChildItem $staging -Recurse -File | Measure-Object Length -Sum).Sum
    if ($bytes -gt 5000000000) { throw 'Staged build exceeds the 5 GB ceiling.' }

    $smokeLog = Join-Path $logs ('windows_smoke_' + [guid]::NewGuid().ToString('N') + '.log')
    $smoke = Start-Process -FilePath $candidate -WorkingDirectory $staging -ArgumentList @(
        '-batchmode', '-nographics', '-deadzone-smoke', '-logFile', "`"$smokeLog`"") -PassThru
    try {
        if ($smoke.WaitForExit($SmokeSeconds * 1000)) { throw "Candidate exited early ($($smoke.ExitCode)); no promotion." }
        if (-not (Test-Path $smokeLog)) { throw 'Smoke log missing.' }
        $text = [System.IO.File]::ReadAllText($smokeLog)
        if (-not $text.Contains('[DEADZONE_SMOKE] Bootstrap initialized with isolated saves.')) {
            throw 'Bootstrap readiness marker missing; no promotion.'
        }
        if ($text -match '(?im)(Exception|error CS\d+|\bERROR\b|Failed to load)') {
            throw 'Smoke log contains an error; inspect the log, old build preserved.'
        }
    } finally {
        # Only the candidate process started above is stopped; never an existing user game or editor.
        if (-not $smoke.HasExited) { $smoke.Kill(); $smoke.WaitForExit() }
        $smoke.Dispose()
    }

    if (Get-Process DEADZONE -ErrorAction SilentlyContinue) { throw 'A game opened during verification; candidate kept in staging.' }
    $hadOld = Test-Path $playtest
    try {
        if ($hadOld) { Move-Item $playtest $previous }
        Move-Item $staging $playtest
    } catch {
        if ($hadOld -and -not (Test-Path $playtest) -and (Test-Path $previous)) { Move-Item $previous $playtest }
        throw
    }
    # Keep the old working build as a rollback, rather than deleting it immediately.
    Write-Output "PASS: staging smoke passed; installed $bytes bytes. Previous build retained in _Previous."
} finally {
    $lease.Dispose()
}

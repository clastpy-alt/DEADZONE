# Runs Unity tests in batch mode on THIS working tree (uncommitted changes included). The Editor must be closed.
# Usage: pwsh -NoProfile -ExecutionPolicy Bypass -File Tools/_run_em_local.ps1 [-Platform EditMode|PlayMode] [-Filter 'Ns.Class;Ns.Class2'] [-TimeoutMinutes 40]
# Exit: 0 pass, 1 failed tests, 2 no result (compile errors are printed), 3 Unity already running / not found, 4 timeout.
param(
    [ValidateSet('EditMode', 'PlayMode')][string]$Platform = 'EditMode',
    [string]$Filter = '',
    [int]$TimeoutMinutes = 40
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$version = (Select-String -Path (Join-Path $root 'ProjectSettings\ProjectVersion.txt') -Pattern '^m_EditorVersion:\s*(\S+)').Matches[0].Groups[1].Value
$unity = if ($env:DEADZONE_UNITY) { $env:DEADZONE_UNITY } else { "C:/Program Files/Unity/Hub/Editor/$version/Editor/Unity.exe" }
if (-not (Test-Path $unity)) { Write-Host "[BLOCKED] Unity $version not found"; exit 3 }
$tag = if ($Platform -eq 'EditMode') { 'em' } else { 'pm' }
$xml = Join-Path $root "Logs/${tag}_local.xml"
$log = Join-Path $root "Logs/${tag}_local.log"
if (Get-Process Unity -ErrorAction SilentlyContinue) { Write-Host '[BLOCKED] a Unity process is already running'; exit 3 }
Remove-Item $xml -ErrorAction SilentlyContinue
$unityArgs = @('-batchmode', '-projectPath', "`"$root`"", '-runTests', '-testPlatform', $Platform, '-testResults', "`"$xml`"", '-logFile', "`"$log`"")
if ($Platform -eq 'EditMode') { $unityArgs = @('-nographics') + $unityArgs }
if ($Filter) { $unityArgs += @('-testFilter', "`"$Filter`"") }
$p = Start-Process -FilePath $unity -ArgumentList $unityArgs -WorkingDirectory $root -PassThru
if (-not $p.WaitForExit($TimeoutMinutes * 60 * 1000)) {
    Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue
    Write-Host "[TIMEOUT] $Platform after $TimeoutMinutes min (see $log)"; exit 4
}
if (-not (Test-Path $xml)) {
    Write-Host "[FAIL] no result xml (see $log)"
    if (Test-Path $log) { Select-String -Path $log -Pattern 'error CS\d+' | Select-Object -ExpandProperty Line -Unique | Select-Object -First 10 | ForEach-Object { "  $_" } }
    exit 2
}
[xml]$doc = Get-Content $xml
$r = $doc.'test-run'
Write-Host "[$(if([int]$r.failed -eq 0){'PASS'}else{'FAIL'})] $Platform $($r.passed)/$($r.total) passed, $($r.failed) failed, $($r.skipped) skipped (exit $($p.ExitCode))"
$doc.SelectNodes("//test-case[@result='Failed']") | Select-Object -First 15 | ForEach-Object { "  FAILED $($_.fullname): $($_.failure.message.InnerText.Trim() -replace '\s+', ' ')" }
exit $(if ([int]$r.failed -eq 0) { 0 } else { 1 })

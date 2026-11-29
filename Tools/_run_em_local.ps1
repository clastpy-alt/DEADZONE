param(
    [ValidateSet('EditMode', 'PlayMode')][string]$Platform = 'EditMode',
    [string]$Filter = ''
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$unity = 'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'
$tag = if ($Platform -eq 'EditMode') { 'em' } else { 'pm' }
$xml = Join-Path $root "Logs/${tag}_local.xml"
$log = Join-Path $root "Logs/${tag}_local.log"
if (Get-Process Unity -ErrorAction SilentlyContinue) { Write-Host '[BLOCKED] a Unity process is already running'; exit 3 }
Remove-Item $xml -ErrorAction SilentlyContinue
$unityArgs = @('-batchmode', '-projectPath', "`"$root`"", '-runTests', '-testPlatform', $Platform, '-testResults', "`"$xml`"", '-logFile', "`"$log`"")
if ($Platform -eq 'EditMode') { $unityArgs = @('-nographics') + $unityArgs }
if ($Filter) { $unityArgs += @('-testFilter', "`"$Filter`"") }
$p = Start-Process -FilePath $unity -ArgumentList $unityArgs -WorkingDirectory $root -PassThru -Wait
if (-not (Test-Path $xml)) { Write-Host "[FAIL] no result xml (see $log)"; exit 2 }
[xml]$doc = Get-Content $xml
$r = $doc.'test-run'
Write-Host "[$(if([int]$r.failed -eq 0){'PASS'}else{'FAIL'})] $Platform $($r.passed)/$($r.total) passed, $($r.failed) failed, $($r.skipped) skipped (exit $($p.ExitCode))"
exit $(if ([int]$r.failed -eq 0) { 0 } else { 1 })

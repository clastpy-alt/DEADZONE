$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$unity = 'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'
$xml = Join-Path $root 'Logs/em_local.xml'
$log = Join-Path $root 'Logs/em_local.log'
Remove-Item $xml -ErrorAction SilentlyContinue
$args = @('-batchmode', '-nographics', '-projectPath', "`"$root`"", '-runTests', '-testPlatform', 'EditMode', '-testResults', "`"$xml`"", '-logFile', "`"$log`"")
$p = Start-Process -FilePath $unity -ArgumentList $args -WorkingDirectory $root -PassThru -Wait
if (-not (Test-Path $xml)) { Write-Host '[FAIL] no result xml'; exit 2 }
[xml]$doc = Get-Content $xml
$rootNode = $doc.'test-run'
$failed = [int]$rootNode.failed
$passed = [int]$rootNode.passed
$total = [int]$rootNode.total
Write-Host "[$(if($failed -eq 0){'PASS'}else{'FAIL'})] EditMode $passed/$total passed, $failed failed (exit $($p.ExitCode))"
exit $(if ($failed -eq 0 -and $p.ExitCode -eq 0) { 0 } else { 1 })
# DEADZONE - frame-time measurement of the Windows playtest build (PC only; NOT a mobile measurement).
# Usage: powershell -ExecutionPolicy Bypass -File measure_windows.ps1 [-Seconds 20] [-Scene Base]
param([int]$Seconds = 20, [string]$Scene = 'Base')
$exe = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) 'Builds\Windows\Playtest\DEADZONE.exe'
$report = Join-Path $env:USERPROFILE 'AppData\LocalLow\DefaultCompany\DEADZONE_ LAST EMPIRE\perf_report.json'
if (Test-Path $report) { Remove-Item $report }
$p = Start-Process -FilePath $exe -ArgumentList '-perfprobe', $Seconds, '-perfscene', $Scene, '-perfquit' -PassThru
if (-not $p.WaitForExit(($Seconds + 60) * 1000)) { Stop-Process -Id $p.Id -Force; Write-Host 'TIMEOUT'; exit 1 }
Get-Content $report

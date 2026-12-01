# Waits until heavy_operation_guard allows build, then runs build_windows.ps1 (max ~45 min).
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
. (Join-Path $project 'Tools\heavy_operation_guard.ps1')
$deadline = (Get-Date).AddMinutes(45)
$attempt = 0
while ((Get-Date) -lt $deadline) {
    $attempt++
    $snap = Get-HeavyOperationSnapshot
    $gate = Test-HeavyOperationCapacity -Snapshot $snap
    $free = $snap.FreePhysicalMB
    Write-Host "[wait_build] attempt $attempt freeRAM=${free}MB allowed=$($gate.Allowed)"
    if ($gate.Allowed) {
        & (Join-Path $project 'build_windows.ps1')
        exit $LASTEXITCODE
    }
    Start-Sleep -Seconds 90
}
Write-Host '[wait_build] timeout: still below RAM gate'
exit 2
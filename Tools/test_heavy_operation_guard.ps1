$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'heavy_operation_guard.ps1')
function Assert-Gate([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
}
$healthy = [pscustomobject]@{
    FreePhysicalMB = 8192; TotalPhysicalMB = 16384
    FreeCommitMB = 16384; CommitLimitMB = 32768
    FreeDiskMB = 51200; Engines = @()
}
Assert-Gate (Test-HeavyOperationCapacity $healthy).Allowed 'Healthy snapshot should pass'
foreach ($field in @('FreePhysicalMB', 'FreeCommitMB', 'FreeDiskMB')) {
    $copy = $healthy.PSObject.Copy()
    $copy.$field = 1024
    Assert-Gate (-not (Test-HeavyOperationCapacity $copy).Allowed) "$field pressure should defer"
}
foreach ($name in @('Unity.exe', 'UnrealEditor.exe', 'blender.exe')) {
    $copy = $healthy.PSObject.Copy()
    $copy.Engines = @([pscustomobject]@{ Name = $name; ProcessId = 123 })
    Assert-Gate (-not (Test-HeavyOperationCapacity $copy).Allowed) "$name should block parallel work"
}
Write-Output 'PASS: healthy, low RAM, low commit, low disk, Unity, Unreal and Blender gates (7 cases)'

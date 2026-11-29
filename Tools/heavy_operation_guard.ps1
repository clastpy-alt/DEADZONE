# Dot-source from build/test/asset tools. No processes are stopped and no OS settings are changed.
Set-StrictMode -Version Latest

function Get-HeavyOperationSnapshot {
    $os = Get-CimInstance Win32_OperatingSystem -ErrorAction Stop
    $drive = Get-PSDrive -Name C -ErrorAction Stop
    $engines = @(Get-CimInstance Win32_Process -ErrorAction Stop | Where-Object {
        $_.Name -in @('Unity.exe', 'UnrealEditor.exe', 'blender.exe')
    } | Select-Object Name, ProcessId)
    [pscustomobject]@{
        FreePhysicalMB = [math]::Floor($os.FreePhysicalMemory / 1024)
        TotalPhysicalMB = [math]::Floor($os.TotalVisibleMemorySize / 1024)
        FreeCommitMB = [math]::Floor($os.FreeVirtualMemory / 1024)
        CommitLimitMB = [math]::Floor($os.TotalVirtualMemorySize / 1024)
        FreeDiskMB = [math]::Floor($drive.Free / 1MB)
        Engines = $engines
    }
}

function Test-HeavyOperationCapacity {
    param(
        [Parameter(Mandatory)]$Snapshot,
        [int]$MinimumFreePhysicalMB = 6144,
        [int]$MinimumFreeCommitMB = 8192,
        [int]$MinimumFreeDiskMB = 10240
    )
    $reasons = [System.Collections.Generic.List[string]]::new()
    if ($Snapshot.FreePhysicalMB -lt $MinimumFreePhysicalMB) {
        $reasons.Add("Free RAM $($Snapshot.FreePhysicalMB) MB < $MinimumFreePhysicalMB MB")
    }
    if ($Snapshot.FreeCommitMB -lt $MinimumFreeCommitMB) {
        $reasons.Add("Free commit $($Snapshot.FreeCommitMB) MB < $MinimumFreeCommitMB MB")
    }
    if ($Snapshot.FreeDiskMB -lt $MinimumFreeDiskMB) {
        $reasons.Add("Free disk $($Snapshot.FreeDiskMB) MB < $MinimumFreeDiskMB MB")
    }
    foreach ($engine in @($Snapshot.Engines)) {
        $reasons.Add("Engine already running: $($engine.Name) PID $($engine.ProcessId)")
    }
    [pscustomobject]@{ Allowed = ($reasons.Count -eq 0); Reasons = $reasons.ToArray() }
}

function Enter-HeavyOperation {
    param([Parameter(Mandatory)][string]$ProjectRoot)
    # All cooperating project tools use one lock. FileShare.None closes the check/start race between them.
    # Non-cooperating user apps can still start later: the lock never grants permission to close them.
    $folder = Join-Path $ProjectRoot 'Logs'
    [System.IO.Directory]::CreateDirectory($folder) | Out-Null
    $path = Join-Path $folder 'heavy_operation.lock'
    $handle = $null
    try {
        $handle = [System.IO.File]::Open($path, [System.IO.FileMode]::OpenOrCreate,
            [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
        $snapshot = Get-HeavyOperationSnapshot
        $gate = Test-HeavyOperationCapacity -Snapshot $snapshot
        if (-not $gate.Allowed) { throw ($gate.Reasons -join '; ') }
        return $handle
    } catch {
        if ($null -ne $handle) { $handle.Dispose() }
        throw "Heavy operation blocked: $($_.Exception.Message)"
    }
}

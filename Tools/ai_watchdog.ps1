# Tek tarama: pwsh -File Tools/ai_watchdog.ps1
# Sürekli izleme: pwsh -File Tools/ai_watchdog.ps1 -Continuous -IntervalSec 60
[CmdletBinding(DefaultParameterSetName = 'Finite')]
param(
    [Parameter(ParameterSetName = 'Finite')]
    [ValidateRange(1, 10080)]
    [int]$Cycles = 1,
    [Parameter(Mandatory, ParameterSetName = 'Continuous')]
    [switch]$Continuous,
    [ValidateRange(1, 3600)]
    [int]$IntervalSec = 60
)

$logDir = Join-Path (Split-Path -Parent $PSScriptRoot) 'Logs'
New-Item -ItemType Directory -Force -Path $logDir -ErrorAction Stop | Out-Null
$log = Join-Path $logDir 'ai_watchdog.log'

function Write-Log([string]$Level, [string]$Message) {
    $line = '{0:yyyy-MM-dd HH:mm:ss} [{1}] {2}' -f (Get-Date), $Level, $Message
    Add-Content -LiteralPath $log -Value $line -Encoding utf8 -ErrorAction Stop
    Write-Output $line
}

function Get-LoopbackProbeAttempt([int]$Port) {
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        if ($attempt -gt 1) { Start-Sleep -Seconds ($attempt - 1) }
        $client = [Net.Sockets.TcpClient]::new()
        try {
            if ($client.ConnectAsync('127.0.0.1', $Port).Wait(500) -and $client.Connected) {
                return $attempt
            }
        } catch [System.AggregateException] {
            # Kapalı bir yerel port ConnectAsync üzerinden bu hatayı döndürür.
        } catch [System.Net.Sockets.SocketException] {
            # Sonraki deneme yeni bir TCP bağlantısı açar.
        } finally {
            $client.Dispose()
        }
    }
    return 0
}

function Write-LocalServiceStatus([string]$Name, [int]$Port) {
    $attempt = Get-LoopbackProbeAttempt $Port
    $endpoint = "$Name 127.0.0.1:${Port}"
    switch ($attempt) {
        0 { Write-Log 'WARN' "$endpoint üç denemede erişilemedi" }
        1 { Write-Log 'OK' $endpoint }
        default { Write-Log 'RECOVERED' "$endpoint $attempt. denemede yeniden erişilebilir" }
    }
}

function Write-AcSleepStatus {
    $settings = & powercfg.exe /q SCHEME_CURRENT SUB_SLEEP STANDBYIDLE 2>$null
    $powercfgExit = $LASTEXITCODE
    $acIndex = $settings | Select-String 'Current AC Power Setting Index:\s*0x([0-9a-f]+)\s*$'
    if ($powercfgExit -ne 0 -or -not $acIndex) {
        Write-Log 'WARN' 'AC uyku durumu okunamadı'
    } elseif ([Convert]::ToUInt32($acIndex.Matches[0].Groups[1].Value, 16) -eq 0) {
        Write-Log 'OK' 'AC uyku modu kapalı'
    } else {
        Write-Log 'WARN' 'AC uyku modu açık'
    }
}

. (Join-Path $PSScriptRoot 'heavy_operation_guard.ps1')

function Write-MemoryStatus {
    try {
        $snapshot = Get-HeavyOperationSnapshot
        $gate = Test-HeavyOperationCapacity -Snapshot $snapshot
        $level = if ($gate.Allowed) { 'OK' } else { 'WARN' }
        Write-Log $level ("RAM free {0}/{1} MB; commit free {2}/{3} MB; disk free {4} MB; engines {5}" -f
            $snapshot.FreePhysicalMB, $snapshot.TotalPhysicalMB, $snapshot.FreeCommitMB,
            $snapshot.CommitLimitMB, $snapshot.FreeDiskMB, @($snapshot.Engines).Count)
        if (-not $gate.Allowed) { Write-Log 'DEFER' ($gate.Reasons -join '; ') }
    } catch {
        Write-Log 'DEFER' "Memory snapshot unavailable; do not start heavy work: $($_.Exception.Message)"
    }
}

$mode = if ($Continuous) { 'sürekli' } else { "$Cycles tarama" }
Write-Log 'START' "Watchdog PID $PID · $mode · aralık $IntervalSec sn"

for ($cycle = 1; $Continuous -or $cycle -le $Cycles; $cycle++) {
    Write-LocalServiceStatus 'OmniRoute' 20128

    $unityWindows = Get-Process -Name Unity -ErrorAction SilentlyContinue |
        Where-Object { $_.MainWindowHandle -ne 0 }
    if ($unityWindows) {
        foreach ($editor in $unityWindows) {
            if ($editor.Responding) {
                Write-Log 'OK' "Unity Editor yanıt veriyor (PID $($editor.Id))"
            } else {
                Write-Log 'WARN' "Unity Editor yanıt vermiyor (PID $($editor.Id))"
            }
        }
        Write-LocalServiceStatus 'Unity MCP' 8080
    } else {
        Write-Log 'INFO' 'Etkileşimli Unity Editor penceresi yok'
    }

    Write-MemoryStatus
    Write-AcSleepStatus
    Write-Log 'HEARTBEAT' "Tarama $cycle tamamlandı (PID $PID)"
    if ($Continuous -or $cycle -lt $Cycles) { Start-Sleep -Seconds $IntervalSec }
}

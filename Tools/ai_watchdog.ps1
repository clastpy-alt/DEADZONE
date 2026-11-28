# DEADZONE AI watchdog — yalnız izler ve kaydeder (yeniden başlatma/push/harcama yok).
# Kullanım: pwsh Tools/ai_watchdog.ps1 [-Cycles 1] [-IntervalSec 60]
# Kontroller: OmniRoute portu (127.0.0.1:20128), Unity MCP portu (8080, yalnız Unity açıkken),
# Unity Editor donma (Process.Responding), uyku modu (AC standby). Sınırlı yeniden deneme: 3 deneme, 2 sn ara.
# Kayıt: Logs/ai_watchdog.log (gizli anahtar yazılmaz).
param([int]$Cycles = 1, [int]$IntervalSec = 60)
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
$logDir = Join-Path $root 'Logs'
New-Item -ItemType Directory -Force $logDir | Out-Null
$log = Join-Path $logDir 'ai_watchdog.log'

function Write-Log([string]$level, [string]$msg) {
    $line = '{0:yyyy-MM-dd HH:mm:ss} [{1}] {2}' -f (Get-Date), $level, $msg
    Add-Content -Path $log -Value $line -Encoding utf8
    Write-Output $line
}

function Test-Port([int]$port) {
    for ($i = 1; $i -le 3; $i++) {
        $c = [Net.Sockets.TcpClient]::new()
        try {
            if ($c.ConnectAsync('127.0.0.1', $port).Wait(500) -and $c.Connected) { return $true }
        } catch {} finally { $c.Dispose() }
        Start-Sleep -Seconds 2
    }
    return $false
}

for ($n = 1; $n -le $Cycles; $n++) {
    Write-Log $(if (Test-Port 20128) { 'OK' } else { 'WARN' }) 'OmniRoute 127.0.0.1:20128'

    $unity = Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 }
    if ($unity) {
        foreach ($p in $unity) {
            if ($p.Responding) { Write-Log 'OK' "Unity Editor yanıt veriyor (PID $($p.Id))" }
            else { Write-Log 'WARN' "Unity Editor DONMUŞ olabilir (PID $($p.Id)); otomatik sonlandırma yapılmaz" }
        }
        Write-Log $(if (Test-Port 8080) { 'OK' } else { 'WARN' }) 'Unity MCP 127.0.0.1:8080'
    } else {
        Write-Log 'INFO' 'Unity Editor kapalı (MCP beklenen şekilde kapalı)'
    }

    $sleep = powercfg /q SCHEME_CURRENT SUB_SLEEP STANDBYIDLE 2>$null | Select-String 'Current AC Power Setting Index: 0x([0-9a-f]+)'
    if ($sleep -and [Convert]::ToInt32($sleep.Matches[0].Groups[1].Value, 16) -ne 0) {
        Write-Log 'WARN' 'AC uyku modu açık: uzun geliştirmede bilgisayar uyuyabilir'
    } else { Write-Log 'OK' 'AC uyku modu kapalı' }

    if ($n -lt $Cycles) { Start-Sleep -Seconds $IntervalSec }
}

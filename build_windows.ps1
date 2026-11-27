# DEADZONE - Windows playtest build + desktop shortcut.
# Usage (Unity Editor must be closed for this project): powershell -ExecutionPolicy Bypass -File build_windows.ps1
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $MyInvocation.MyCommand.Path
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe'
$exe = Join-Path $project 'Builds\Windows\Playtest\DEADZONE.exe'
$log = Join-Path $project 'Logs\windows_build.log'

New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null
$process = Start-Process -FilePath $unity -ArgumentList @('-batchmode', '-quit', '-projectPath', "`"$project`"", '-executeMethod', 'Deadzone.EditorTools.WindowsBuildTools.BuildPlaytestBatch', '-logFile', "`"$log`"") -Wait -PassThru
if ($process.ExitCode -ne 0) {
    Write-Host "Build FAILED (exit $($process.ExitCode)); the previous playtest build was kept. See $log"
    exit $process.ExitCode
}

# Desktop shortcut (uses the exe's own icon).
$desktop = [Environment]::GetFolderPath('Desktop')
$shell = New-Object -ComObject WScript.Shell
$link = $shell.CreateShortcut((Join-Path $desktop 'DEADZONE - PLAY.lnk'))
$link.TargetPath = $exe
$link.WorkingDirectory = Split-Path $exe
$link.IconLocation = "$exe,0"
$link.Description = 'DEADZONE: LAST EMPIRE - playtest'
$link.Save()
Write-Host "Build OK: $exe"

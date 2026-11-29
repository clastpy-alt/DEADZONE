@echo off
rem DEADZONE devamm launcher. Starts Claude Code in this project with the /devamm command.
rem   devamm            -> autonomous loop (normal permission mode; nothing is auto-approved)
rem   devamm dry-run    -> task selection and safety checks only, no Claude session, nothing changed
cd /d "%~dp0"
if /i "%~1"=="dry-run" (
    pwsh -NoProfile -File "%~dp0Tools\devamm.ps1" -Mode DryRun
    exit /b %errorlevel%
)
claude "/devamm %*"

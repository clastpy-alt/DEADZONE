---
name: build-management
description: Use to build, install and verify the Windows playtest build of DEADZONE and keep the previous build when a build fails.
---

# build-management

Project: DEADZONE: LAST EMPIRE (Unity 6000.6.10f1, URP, C#, uGUI/TMP, new Input System). Read CLAUDE.md first, then NEXT_TASK.md and TASK_STATUS.md.
Never open a second Unity editor on this project. Unity tests run in batch mode with the editor closed:
`"C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/em.xml -logFile Logs/em.log` (PlayMode: same without -nographics).

`powershell -ExecutionPolicy Bypass -File build_windows.ps1` builds Builds/Windows/Playtest/DEADZONE.exe (development, 540x960), installs only on success, keeps the previous build otherwise, installs a pending _Staging build when the game was running, and refreshes the desktop shortcut "DEADZONE - PLAY". `measure_windows.ps1` measures frame time (PC only, not a mobile result). Update bundleVersion in ProjectSettings for each stage. Builds/ is git-ignored; never upload it. Keep total size within 5 GB (PERFORMANCE_BUDGET.md).

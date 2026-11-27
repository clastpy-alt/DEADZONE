---
name: project-memory
description: Use at the start and end of every DEADZONE work session to keep the project memory (Obsidian vault = repo root) consistent.
---

# project-memory

Project: DEADZONE: LAST EMPIRE (Unity 6000.6.10f1, URP, C#, uGUI/TMP, new Input System). Read CLAUDE.md first, then NEXT_TASK.md and TASK_STATUS.md.
Never open a second Unity editor on this project. Unity tests run in batch mode with the editor closed:
`"C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/em.xml -logFile Logs/em.log` (PlayMode: same without -nographics).

Start: read CLAUDE.md, NEXT_TASK.md, TASK_STATUS.md and the last entry of DEVELOPMENT_LOG.md only. End of each verified step: update TASK_STATUS.md, NEXT_TASK.md, DEVELOPMENT_LOG.md, OBSIDIAN_TEST.md/00_DASHBOARD.md (version, phase, test numbers), then a local git commit containing only your own changes (never the user's Packages/manifest or Settings changes). Keep reports in Turkish and short. Docs are Markdown with [[wiki links]].

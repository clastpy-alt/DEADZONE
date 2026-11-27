---
name: bug-fixing
description: Use when a test fails or behaviour is wrong in DEADZONE: find the root cause, fix it, keep the test strict.
---

# bug-fixing

Project: DEADZONE: LAST EMPIRE (Unity 6000.6.10f1, URP, C#, uGUI/TMP, new Input System). Read CLAUDE.md first, then NEXT_TASK.md and TASK_STATUS.md.
Never open a second Unity editor on this project. Unity tests run in batch mode with the editor closed:
`"C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/em.xml -logFile Logs/em.log` (PlayMode: same without -nographics).

Process: reproduce with the smallest test, read the failing assertion and stack line, search symbols (Serena find_symbol / find_referencing_symbols) instead of reading files, fix the cause (not the symptom), re-run only the affected fixture first, then the full suite. Never delete, skip or loosen a test to make it pass. If the cause is unknown after two attempts, write it to BUG_TRACKER.md with the next step and move to an independent task.
Known traps: Unity batch runs fail silently when another editor has the project open; Windows file locks block the Playtest swap while DEADZONE.exe runs; CRLF files need newline-preserving edits.

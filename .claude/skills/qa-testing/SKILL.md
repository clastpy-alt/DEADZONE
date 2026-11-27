---
name: qa-testing
description: Use to verify DEADZONE changes: which tests to run, how to read results, what a good new test looks like.
---

# qa-testing

Project: DEADZONE: LAST EMPIRE (Unity 6000.6.10f1, URP, C#, uGUI/TMP, new Input System). Read CLAUDE.md first, then NEXT_TASK.md and TASK_STATUS.md.
Never open a second Unity editor on this project. Unity tests run in batch mode with the editor closed:
`"C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/em.xml -logFile Logs/em.log` (PlayMode: same without -nographics).

Suites: EditMode (pure rules, save/migration, economy, data validation), PlayMode (real Base scene: panels, save/load, full first-session loop). Read results with the XML in Logs/em.xml and Logs/pm.xml (look at test-case result=Failed). A result file older than the run means Unity did not start: check Logs/*.log for compile errors.
New feature checklist: happy path, invalid input changes nothing, double-claim pays once, offline/time jump, save round trip, migration from the previous version, Sanitize of broken data, wallet-full case. Tests are never weakened.

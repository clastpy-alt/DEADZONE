---
name: csharp-architecture
description: Use when designing or refactoring C# modules in DEADZONE: service boundaries, save data, data-driven content, testability.
---

# csharp-architecture

Project: DEADZONE: LAST EMPIRE (Unity 6000.6.10f1, URP, C#, uGUI/TMP, new Input System). Read CLAUDE.md first, then NEXT_TASK.md and TASK_STATUS.md.
Never open a second Unity editor on this project. Unity tests run in batch mode with the editor closed:
`"C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/em.xml -logFile Logs/em.log` (PlayMode: same without -nographics).

Pattern used everywhere: a pure service class (no MonoBehaviour) owns the rules, validates first, charges through ResourceWallet.TrySpendAll (all-or-nothing), records the claim BEFORE paying (so repeats cannot double-pay), then raises events/saves via an onChanged callback. Time comes from IGameClock so offline progress and tests are deterministic.
Data-driven content lives in Resources/*.json (Events, ArmsRace, RadarTables, Localization packs); LiveDataValidator checks them.
Do not rewrite working code; make targeted edits. Add the save field + migration + Sanitize + version bump + version tests when persisted data changes.

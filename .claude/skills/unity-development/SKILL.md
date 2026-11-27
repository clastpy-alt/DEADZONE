---
name: unity-development
description: Use when changing Unity code, scenes, prefabs, editor tools or project settings in DEADZONE. Covers project layout, batch-mode test/build commands and the rules that keep the project safe.
---

# unity-development

Project: DEADZONE: LAST EMPIRE (Unity 6000.6.10f1, URP, C#, uGUI/TMP, new Input System). Read CLAUDE.md first, then NEXT_TASK.md and TASK_STATUS.md.
Never open a second Unity editor on this project. Unity tests run in batch mode with the editor closed:
`"C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/em.xml -logFile Logs/em.log` (PlayMode: same without -nographics).

Layout: Assets/_Game/{Scripts,Scenes,Prefabs,Art,ScriptableObjects,Resources,Tests}. Namespaces Deadzone.*. UI is built from code in MilitaryPanel (partial files) plus prefab-driven HUD.
Rules: small modules, no single GameManager; fixed data in ScriptableObject/JSON, player data in PlayerData (versioned Save, migration + Sanitize required for every new field); resources change only through ResourceWallet; every UI string via Loc.T(key) (TR+EN); locked features go through FeatureRouter.
Prefer symbol search (Serena) over reading whole files. Use Context7 for current Unity/package API docs. Use the Unity plugin skills (/unity:using-unity) for engine practices.
After code changes: compile + run EditMode, then PlayMode for UI/scene work, then commit locally. Never push.

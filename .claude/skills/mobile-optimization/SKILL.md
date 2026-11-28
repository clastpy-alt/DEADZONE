---
name: mobile-optimization
description: Use when optimizing DEADZONE for Android/mobile: budgets, pooling, LOD, texture compression, UI cost.
---

# mobile-optimization

Project: DEADZONE: LAST EMPIRE (Unity 6000.6.10f1, URP, C#, uGUI/TMP, new Input System). Read CLAUDE.md first, then NEXT_TASK.md and TASK_STATUS.md.
Never open a second Unity editor on this project. Unity tests run in batch mode with the editor closed:
`"C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/em.xml -logFile Logs/em.log` (PlayMode: same without -nographics).

Targets (PERFORMANCE_BUDGET.md): 4 GB RAM minimum, 30 FPS low / 60 FPS high, hard mobile installed-total limit of 5,000,000,000 bytes including all downloaded content (4.5 GB planned and 0.5 GB reserved), initial download target of 300-500 MB. Targets are UNMEASURED until run on a real device: never report them as met. Use ObjectPool for repeated UI/effect objects, LOD groups, GPU instancing, ASTC compression, atlases, fewer redraws (HasLiveTimers in MilitaryPanel). PerformanceProbe (-perfprobe) gives frame-time statistics on any build.

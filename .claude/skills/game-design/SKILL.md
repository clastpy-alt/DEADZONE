---
name: game-design
description: Use when designing or balancing DEADZONE features: progression, economy, events, alliance/territory/season rules.
---

# game-design

Project: DEADZONE: LAST EMPIRE (Unity 6000.6.10f1, URP, C#, uGUI/TMP, new Input System). Read CLAUDE.md first, then NEXT_TASK.md and TASK_STATUS.md.
Never open a second Unity editor on this project. Unity tests run in batch mode with the editor closed:
`"C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/em.xml -logFile Logs/em.log` (PlayMode: same without -nographics).

Read STRATEGIC_EXPANSION.md (permanent design), GAME_DESIGN.md, ECONOMY_TABLES.md. Inspiration from Warline-style games is allowed for mechanics only: names, art, characters and balance must be original.
Multiplayer-looking systems (alliance, territory, season) are OFFLINE SIMULATIONS until a real authoritative server exists: label them SIMULATED and never report them as finished multiplayer.
Fair-play rule: a free player must earn at least 35% of a paying player's daily income (EconomyBalanceTests); VIP gives conveniences, never decisive power. No fake discounts or forced purchases. Real payments/IAP need the user's approval.

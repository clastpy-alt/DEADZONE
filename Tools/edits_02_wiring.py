from apply_edits import edit

edit("Scripts/UI/MilitaryPanel.cs", [
    ("Pass, Alliance, Season }", "Pass, Alliance, Season, Convoy }"),
    ("            AddTab(tabs2, Tab.Radar, \"radar.title\");\n", "            AddTab(tabs2, Tab.Radar, \"radar.title\");\n            AddTab(tabs2, Tab.Convoy, \"fuelrun.title\");\n"),
    ("t == Tab.Season || t == Tab.Radar;", "t == Tab.Season || t == Tab.Radar || t == Tab.Convoy;"),
    ("                case Tab.Season: return Game.Season.CanClaimFront || Game.Season.CanClaimServerReward;\n", "                case Tab.Season: return Game.Season.CanClaimFront || Game.Season.CanClaimServerReward;\n                case Tab.Convoy: return ConvoyNeedsAttention();\n"),
    ("                case Tab.Season: DrawSeason(); break;\n", "                case Tab.Season: DrawSeason(); break;\n                case Tab.Convoy: DrawConvoy(); break;\n"),
])
edit("Scripts/UI/MilitaryPanel.World.cs", [
    ("            radar.EnsureMissions();\n", "            radar.EnsureMissions();\n            if (Game.FuelRuns != null && Game.FuelRuns.CurrentDepot().available) NewText(content, Loc.T(\"radar.depot.hint\"), 24, UIColors.Gold);\n"),
])
edit("Scripts/Core/Game.cs", [
    ("        public static RadarService Radar { get; private set; }\n", "        public static RadarService Radar { get; private set; }\n        public static FuelRunService FuelRuns { get; private set; }\n"),
    ("            Radar = null;\n", "            Radar = null;\n            FuelRuns = null;\n"),
    ("            Marches.Process();\n", "            Marches.Process();\n            FuelRuns.Process();\n"),
    ("            ArmsRace = new ArmsRaceService(",
     "            FuelRuns = new FuelRunService(Player, Wallet, Clock, () => TrainingBuildingLevel(BuildingType.ConvoyGarage), () => TrainingBuildingLevel(BuildingType.RadarStation), Boost, Battles,\n                Inventory.Count, Inventory.TryRemove, Inventory.Add, SaveCombatChange);\n            ArmsRace = new ArmsRaceService("),
])

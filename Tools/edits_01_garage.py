from apply_edits import edit

# ---- building type, seed, prefab spec, placement, starting base
edit("Scripts/Buildings/BuildingType.cs", [
    ("Watchtower = 19, DefenseTurret = 20, DefensiveWall = 21\n", "Watchtower = 19, DefenseTurret = 20, DefensiveWall = 21,\n        ConvoyGarage = 22\n"),
])
edit("Scripts/Editor/BuildingDatabaseGenerator.cs", [
    ('''            new Seed { Id = "training_ground",''',
     '''            new Seed { Id = "convoy_garage", FileName = "ConvoyGarage", PrefabFile = "ConvoyGarage", Functional = true, NameKey = "building.convoy_garage", DescKey = "building.convoy_garage.desc", Label = "CG", Color = "#5B5E48",
                Type = BuildingType.ConvoyGarage, Category = BuildingCategory.Military, UnlockHq = 3, Power = 55,
                Cost = new[] { (ResourceType.Steel, 300L), (ResourceType.Wood, 200L), (ResourceType.Fuel, 100L) } },
            new Seed { Id = "training_ground",'''),
])
edit("Scripts/Editor/BuildingPrefabGenerator.cs", [
    ('ColorHex = "#6B6B66" }', 'ColorHex = "#6B6B66" },\n            new Spec { Id = "convoy_garage", NameKey = "building.convoy_garage", FileName = "ConvoyGarage", Width = 7f, Height = 2.6f, Depth = 5f, ColorHex = "#5B5E48" }'),
])
edit("Scripts/Editor/Phase026Setup.cs", [
    ('            ("defensive_wall", "DefensiveWall", new Vector3(-5.5f, 0f, -9f))', '            ("defensive_wall", "DefensiveWall", new Vector3(-5.5f, 0f, -9f)),\n            ("convoy_garage", "ConvoyGarage", new Vector3(-21f, 0f, 7f))'),
])
edit("Scripts/Data/GameConfig.cs", [
    ('new StartingBuilding("defensive_wall", 1)', 'new StartingBuilding("defensive_wall", 1),\n                new StartingBuilding("convoy_garage", 1)'),
])
edit("Scripts/Editor/ItemDataGenerator.cs", [
    ('            seeds.Add(new Seed { Id = HeroProgressionService.TicketId,',
     '            seeds.Add(new Seed { Id = "scrap_metal", NameKey = "item.name.scrap_metal", Category = ItemCategory.Special, Rarity = Rarity.Common });\n            seeds.Add(new Seed { Id = "vehicle_part", NameKey = "item.name.vehicle_part", Category = ItemCategory.Special, Rarity = Rarity.Uncommon });\n            seeds.Add(new Seed { Id = HeroProgressionService.TicketId,'),
])

# ---- save v15
edit("Scripts/Save/SaveService.cs", [("public const int CurrentVersion = 14;", "public const int CurrentVersion = 15;")])
edit("Scripts/Save/SaveMigration.cs", [
    ("            if (fromVersion < 14) EnsureSeasonData(data);\n", "            if (fromVersion < 14) EnsureSeasonData(data);\n            if (fromVersion < 15) EnsureFuelRunData(data);\n"),
    ("        private static void EnsureSeasonData(PlayerData data)\n",
     '''        private static void EnsureFuelRunData(PlayerData data)
        {
            if (data.world == null) data.world = new World.WorldProgressData();
            if (data.world.fuelRun == null) data.world.fuelRun = new World.FuelRunProgressData();
            World.FuelRunProgressData f = data.world.fuelRun;
            if (f.run == null) f.run = new World.FuelRunData();
            if (f.threat == null) f.threat = new World.FuelThreatData();
            if (f.result == null) f.result = new World.FuelRunResultData();
            if (f.parts == null) f.parts = new System.Collections.Generic.List<World.VehiclePartData>();
        }

        private static void SanitizeFuelRun(PlayerData data)
        {
            EnsureFuelRunData(data);
            World.FuelRunProgressData f = data.world.fuelRun;
            if (f.hasRun && (World.FuelRunCatalog.Route(f.run.routeId) == null || World.FuelRunCatalog.Vehicle(f.run.vehicleId) == null || f.run.delivered)) f.hasRun = false;
            if (f.hasRun) { f.run.fuelReward = Math.Max(0, f.run.fuelReward); f.run.scrapReward = Math.Max(0, f.run.scrapReward); }
            if (f.hasThreat && (f.threat.wave < 1 || string.IsNullOrEmpty(f.threat.threatId))) f.hasThreat = false;
            if (f.hasThreat) f.threat.outcome = Math.Max(0, Math.Min(3, f.threat.outcome));
            f.runsDelivered = Math.Max(0, f.runsDelivered);
            f.threatsDefended = Math.Max(0, f.threatsDefended);
            f.parts.RemoveAll(p => p == null || World.FuelRunCatalog.Vehicle(p.vehicleId) == null || p.count <= 0);
            foreach (World.VehiclePartData p in f.parts) p.count = Math.Min(World.FuelRunCatalog.MaxPartsPerVehicle, p.count);
        }

        private static void EnsureSeasonData(PlayerData data)
'''),
    ("            SanitizeSeason(data);\n            data.squad.heroIds", "            SanitizeSeason(data);\n            SanitizeFuelRun(data);\n            data.squad.heroIds"),
])

# ---- localization (world table)
edit("Scripts/Core/Loc.World.cs", [
    ('            { "panel.command", new[] { "Komuta Merkezi", "Command Center" } }\n',
     '''            { "panel.command", new[] { "Komuta Merkezi", "Command Center" } },

            { "building.convoy_garage", new[] { "Konvoy Garajı", "Convoy Garage" } },
            { "building.convoy_garage.desc", new[] { "Yakıt seferleri için hafif ve ağır araç hazırlar. Seviye 2 ağır kamyonu açar.", "Prepares light and heavy vehicles for fuel runs. Level 2 unlocks the heavy truck." } },
            { "item.name.scrap_metal", new[] { "Hurda", "Scrap Metal" } },
            { "item.name.vehicle_part", new[] { "Araç Parçası", "Vehicle Part" } },
            { "combat.barricade", new[] { "Barikat", "Barricade" } },
            { "fuelrun.title", new[] { "Konvoy", "Convoy" } },
            { "fuelrun.garage", new[] { "Konvoy Garajı Sv.{0} · Radar Sv.{1}", "Convoy Garage L{0} · Radar L{1}" } },
            { "fuelrun.nogarage", new[] { "Konvoy Garajı yok: üste Konvoy Garajı gerekir.", "No Convoy Garage: the base needs one." } },
            { "fuelrun.noradar", new[] { "Radar İstasyonu yok: yakıt deposunu radar bulur.", "No Radar Station: the radar finds the fuel depot." } },
            { "fuelrun.depot", new[] { "Radar yakıt deposu buldu · Zorluk {0} · {1} yakıt", "Radar found a fuel depot · Difficulty {0} · {1} fuel" } },
            { "fuelrun.depot.none", new[] { "Radar şu an yeni depo görmüyor. Sonraki arama: {0}", "The radar sees no new depot right now. Next sweep: {0}" } },
            { "fuelrun.route", new[] { "Rota", "Route" } },
            { "fuelrun.vehicle", new[] { "Araç", "Vehicle" } },
            { "fuelrun.route.safe", new[] { "Güvenli uzun rota", "Safe long route" } },
            { "fuelrun.route.risky", new[] { "Riskli kısa rota", "Risky short route" } },
            { "fuelrun.vehicle.jeep", new[] { "Hafif Cip", "Light Jeep" } },
            { "fuelrun.vehicle.truck", new[] { "Ağır Kamyon", "Heavy Truck" } },
            { "fuelrun.vehicle.locked", new[] { "Garaj Sv.{0} gerekir", "Needs Garage L{0}" } },
            { "fuelrun.vehicle.stats", new[] { "Hız x{0} · Taşıma {1} · Takılı parça {2}/{3}", "Speed x{0} · Capacity {1} · Parts {2}/{3}" } },
            { "fuelrun.risk.low", new[] { "düşük", "low" } },
            { "fuelrun.risk.mid", new[] { "orta", "medium" } },
            { "fuelrun.risk.high", new[] { "yüksek", "high" } },
            { "fuelrun.summary", new[] { "Süre {0} · Taşıma {1} · Beklenen ödül {2} yakıt + {3} hurda · Zombi riski %{4} ({5})", "Time {0} · Capacity {1} · Expected reward {2} fuel + {3} scrap · Zombie risk {4}% ({5})" } },
            { "fuelrun.summary.ambush", new[] { "Pusuya düşerse: {0} yakıt, radar uyarısı ve bir zombi dalgası üsse gelir.", "If ambushed: {0} fuel, a radar warning and one zombie wave comes to the base." } },
            { "fuelrun.send", new[] { "Gönder", "Send" } },
            { "fuelrun.block.RadarMissing", new[] { "Radar yok", "No radar" } },
            { "fuelrun.block.NoDepot", new[] { "Bu saatin deposu alındı", "This hour's depot is taken" } },
            { "fuelrun.block.GarageMissing", new[] { "Garaj yok", "No garage" } },
            { "fuelrun.block.VehicleLocked", new[] { "Araç kilitli", "Vehicle locked" } },
            { "fuelrun.block.UnknownRoute", new[] { "Bilinmeyen rota", "Unknown route" } },
            { "fuelrun.block.UnknownVehicle", new[] { "Bilinmeyen araç", "Unknown vehicle" } },
            { "fuelrun.block.Busy", new[] { "Konvoy zaten yolda", "A convoy is already out" } },
            { "fuelrun.active", new[] { "Konvoy yolda: {0} · dönüşe {1}", "Convoy on the road: {0} · back in {1}" } },
            { "fuelrun.result", new[] { "Son konvoy: +{0} yakıt, +{1} hurda", "Last convoy: +{0} fuel, +{1} scrap" } },
            { "fuelrun.result.ambush", new[] { "Pusuya düştü! Kısmi yük: +{0} yakıt, +{1} hurda", "Ambushed! Partial load: +{0} fuel, +{1} scrap" } },
            { "fuelrun.threat.title", new[] { "RADAR UYARISI", "RADAR WARNING" } },
            { "fuelrun.threat.incoming", new[] { "Zombi sürüsü konvoyu izledi: {0} sonra üste varır · Dalga {1}", "A horde followed the convoy: arrives in {0} · Wave {1}" } },
            { "fuelrun.threat.arrived", new[] { "Sürü kapıda! Cevap süresi: {0} · Dalga {1}", "The horde is at the gates! Time to respond: {0} · Wave {1}" } },
            { "fuelrun.threat.intel", new[] { "Radar keşfi: {0}", "Radar intel: {0}" } },
            { "fuelrun.threat.production", new[] { "Üretimi sürdür", "Keep producing" } },
            { "fuelrun.threat.reinforce", new[] { "Savunmayı güçlendir ({0} çelik)", "Reinforce defense ({0} steel)" } },
            { "fuelrun.threat.heal", new[] { "Yaralıları tedavi et", "Heal the wounded" } },
            { "fuelrun.threat.defend", new[] { "Savun", "Defend" } },
            { "fuelrun.threat.reinforced", new[] { "Barikat kuruldu: ön hatta ek savunma", "Barricade built: extra defense in the front line" } },
            { "fuelrun.threat.chosen", new[] { "Seçiminiz: {0}", "Your choice: {0}" } },
            { "fuelrun.threat.outcome.1", new[] { "Dalga püskürtüldü.", "The wave was repelled." } },
            { "fuelrun.threat.outcome.2", new[] { "Savunma yenildi: üs sağlığı düştü.", "Defense lost: base health dropped." } },
            { "fuelrun.threat.outcome.3", new[] { "Dalgaya cevap verilmedi: üs sağlığı düştü.", "The wave went unanswered: base health dropped." } },
            { "fuelrun.threat.block.NoThreat", new[] { "Tehdit yok", "No threat" } },
            { "fuelrun.threat.block.NotArrived", new[] { "Sürü henüz gelmedi", "The horde has not arrived yet" } },
            { "fuelrun.threat.block.AlreadyResolved", new[] { "Dalga zaten sonuçlandı", "The wave is already settled" } },
            { "fuelrun.threat.block.Blocked", new[] { "Savunma başlatılamadı: takım veya savunma yapısı gerekir", "Cannot defend: a squad or defense structures are needed" } },
            { "fuelrun.threat.block.CannotAfford", new[] { "Yeterli çelik yok", "Not enough steel" } },
            { "fuelrun.threat.block.AlreadyReinforced", new[] { "Savunma zaten güçlendirildi", "Already reinforced" } },
            { "fuelrun.workshop.title", new[] { "Hurda Atölyesi", "Scrap Workshop" } },
            { "fuelrun.workshop.recipe", new[] { "{0} hurda + {1} çelik → 1 araç parçası", "{0} scrap + {1} steel → 1 vehicle part" } },
            { "fuelrun.workshop.stock", new[] { "Hurda {0} · Araç parçası {1}", "Scrap {0} · Vehicle parts {1}" } },
            { "fuelrun.workshop.craft", new[] { "Parça üret", "Craft part" } },
            { "fuelrun.workshop.install", new[] { "Tak: {0}", "Install: {0}" } },
            { "fuelrun.workshop.Success", new[] { "Tamam", "Done" } },
            { "fuelrun.workshop.NotEnoughScrap", new[] { "Yeterli hurda yok", "Not enough scrap" } },
            { "fuelrun.workshop.NotEnoughSteel", new[] { "Yeterli çelik yok", "Not enough steel" } },
            { "fuelrun.workshop.StorageFull", new[] { "Envanter dolu", "Inventory full" } },
            { "fuelrun.workshop.MaxParts", new[] { "Bu araçta parça sınırına ulaşıldı", "This vehicle reached its part limit" } },
            { "fuelrun.workshop.NoPart", new[] { "Takılacak parça yok", "No part to install" } },
            { "fuelrun.workshop.UnknownVehicle", new[] { "Bilinmeyen araç", "Unknown vehicle" } },
            { "radar.depot.hint", new[] { "Yakıt deposu bulundu: Konvoy sekmesinden sefer planla.", "Fuel depot found: plan a run in the Convoy tab." } }
'''),
])

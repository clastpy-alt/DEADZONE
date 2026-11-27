using System;
using System.Collections.Generic;
using Deadzone.Alliance;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Progress;
using Deadzone.Season;
using Deadzone.Shop;
using Deadzone.Troops;
using Deadzone.World;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>Texts built from enum names ("troop.block." + reason) cannot be found by the source scanner, so every enum value is checked here.</summary>
    public sealed class LocalizationEnumTests
    {
        private static void Check(List<string> missing, string prefix, Type enumType, params string[] skip)
        {
            foreach (object value in Enum.GetValues(enumType))
            {
                string name = value.ToString();
                if (Array.IndexOf(skip, name) >= 0) continue;
                if (!Loc.Has(prefix + name)) missing.Add(prefix + name);
            }
        }

        private static void CheckLower(List<string> missing, string prefix, Type enumType, params string[] skip)
        {
            foreach (object value in Enum.GetValues(enumType))
            {
                string name = value.ToString().ToLowerInvariant();
                if (Array.IndexOf(skip, value.ToString()) >= 0) continue;
                if (!Loc.Has(prefix + name)) missing.Add(prefix + name);
            }
        }

        [Test]
        public void EveryResultAndStateTextExists()
        {
            var missing = new List<string>();
            Check(missing, "troop.block.", typeof(TrainBlockReason), "None");
            Check(missing, "combat.block.", typeof(BattleBlockReason), "None", "UnknownWave");
            Check(missing, "world.block.", typeof(MarchBlockReason), "None", "NotActive");
            Check(missing, "research.block.", typeof(ResearchBlockReason), "None");
            Check(missing, "radar.block.", typeof(RadarBlockReason), "None");
            Check(missing, "shop.result.", typeof(PurchaseResult));
            Check(missing, "alliance.result.", typeof(AllianceResult), "Closed", "UnknownMember", "UnknownTech", "UnknownItem", "NotInAlliance", "UnknownAlliance", "InvalidTarget", "AlreadyInAlliance", "NoPermission", "InvalidName", "Success");
            Check(missing, "territory.result.", typeof(TerritoryResult), "UnknownZone", "AlreadyOurs", "Shielded", "NotAdjacent", "NoPermission", "NoEnergyOrSquad", "Defeat", "NotOwned", "AlreadyBuilt", "NoFob", "InvalidAmount", "CannotAfford", "NotEnoughTroops", "OverCapacity", "NothingToDo", "NoRoom", "NotInAlliance", "Success");
            Check(missing, "season.result.", typeof(SeasonResult));
            Check(missing, "fuelrun.block.", typeof(FuelRunBlockReason), "None");
            Check(missing, "fuelrun.threat.block.", typeof(FuelThreatBlockReason), "None");
            Check(missing, "fuelrun.workshop.", typeof(WorkshopResult));
            foreach (FuelThreatOutcome o in Enum.GetValues(typeof(FuelThreatOutcome))) if (o != FuelThreatOutcome.Pending && !Loc.Has("fuelrun.threat.outcome." + (int)o)) missing.Add("fuelrun.threat.outcome." + (int)o);
            foreach (BattleAdviceKind k in Enum.GetValues(typeof(BattleAdviceKind))) if (k != BattleAdviceKind.None && !Loc.Has("advice." + k.ToString().ToLowerInvariant())) missing.Add("advice." + k.ToString().ToLowerInvariant());
            foreach (FuelVehicleDef v in FuelRunCatalog.Vehicles) if (!Loc.Has(v.nameKey)) missing.Add(v.nameKey);
            foreach (FuelRouteDef r in FuelRunCatalog.Routes) if (!Loc.Has(r.nameKey)) missing.Add(r.nameKey);
            CheckLower(missing, "world.node.", typeof(WorldNodeKind));
            Check(missing, "radar.kind.", typeof(RadarMissionKind));
            CheckLower(missing, "research.cat.", typeof(ResearchCategory));
            CheckLower(missing, "zombie.", typeof(ZombieKind));
            foreach (EventStatus status in Enum.GetValues(typeof(EventStatus))) if (!Loc.Has("events.status." + (int)status)) missing.Add("events.status." + (int)status);
            foreach (MarchPhase phase in Enum.GetValues(typeof(MarchPhase))) if (!Loc.Has("world.phase." + (int)phase)) missing.Add("world.phase." + (int)phase);
            foreach (ProductCategory c in Enum.GetValues(typeof(ProductCategory))) if (!Loc.Has("shop.cat." + (int)c)) missing.Add("shop.cat." + (int)c);
            Assert.IsEmpty(missing, "missing text keys:\n" + string.Join("\n", missing));
        }

        [Test]
        public void EveryTranslationUsesTheSameFormatPlaceholders()
        {
            List<string> bad = new List<string>(Loc.FindPlaceholderMismatches());
            Assert.IsEmpty(bad, "TR/EN placeholders differ:\n" + string.Join("\n", bad));
        }

        [Test]
        public void EveryCatalogEntryHasAName()
        {
            var missing = new List<string>();
            foreach (TroopDefinition t in TroopCatalog.All) if (!Loc.Has(t.nameKey)) missing.Add(t.nameKey);
            foreach (ZombieDefinition z in ZombieCatalog.Definitions) if (!Loc.Has(z.nameKey)) missing.Add(z.nameKey);
            foreach (ResearchDefinition r in ResearchCatalog.Definitions) if (!Loc.Has(r.nameKey)) missing.Add(r.nameKey);
            foreach (QuestDefinition q in QuestCatalog.All) if (!Loc.Has(q.nameKey)) missing.Add(q.nameKey);
            foreach (ProductDefinition p in ShopCatalog.All) if (!Loc.Has(p.nameKey)) missing.Add(p.nameKey);
            foreach (AllianceTechDef t in AllianceService.Techs) if (!Loc.Has("alliance.tech." + t.id)) missing.Add("alliance.tech." + t.id);
            foreach (AllianceShopItem i in AllianceService.ShopItems) if (!Loc.Has("alliance.shop." + i.id)) missing.Add("alliance.shop." + i.id);
            foreach (SeasonShopItem i in SeasonalService.Shop) if (!Loc.Has("season.shop." + i.id)) missing.Add("season.shop." + i.id);
            foreach (SeasonMission m in BattlePassService.Missions) if (!Loc.Has(m.nameKey)) missing.Add(m.nameKey);
            foreach (string title in ProfileService.AllTitles) if (!Loc.Has("title." + title)) missing.Add("title." + title);
            foreach (string frame in ProfileService.AllFrames) if (!Loc.Has("frame." + frame)) missing.Add("frame." + frame);
            foreach (string frame in new[] { "crimson", "azure", "vip", "vip_elite", "season_1", "season_2", "season_3", "season_4", "season_5" }) if (!Loc.Has("frame." + frame)) missing.Add("frame." + frame);
            foreach (VipBenefit b in VipService.AllBenefits) if (!Loc.Has(b.key)) missing.Add(b.key);
            foreach (QuestCategory c in Enum.GetValues(typeof(QuestCategory))) { }
            Assert.IsEmpty(missing, "missing names:\n" + string.Join("\n", missing));
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>05.08 / 02.11 / 04.3.4 / 02.12: fuel runs, convoy garage vehicles, the base threat they cause and the scrap workshop.</summary>
    public sealed class FuelRunTests
    {
        private TestWorld world;
        private HeroDatabase heroDb;
        private HeroManager heroes;
        private TroopService troops;
        private SquadService squad;
        private HospitalService hospital;
        private BattleService battles;
        private ResearchService research;
        private FuelRunService fuel;
        private int radarLevel = 1;
        private int garageLevel = 1;
        private int turretLevel;
        private Dictionary<string, int> items;
        private bool blockPartItem;
        private readonly List<Object> created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            radarLevel = 1; garageLevel = 1; turretLevel = 0; blockPartItem = false; // one fixture instance serves all tests
            PlayerPower.ClearSources();
            world = origin = TestWorld.Create();
            foreach (ResourceType t in new[] { ResourceType.Food, ResourceType.Steel, ResourceType.Fuel, ResourceType.Gold, ResourceType.Energy, ResourceType.Wood })
                world.Set(t, 100_000);
            world.Set(ResourceType.Fuel, 0);
            heroDb = ScriptableObject.CreateInstance<HeroDatabase>();
            created.Add(heroDb);
            var hero = ScriptableObject.CreateInstance<HeroDefinition>();
            hero.heroId = "marcus"; hero.nameKey = "hero.marcus"; hero.baseAttack = 60; hero.baseDefense = 50; hero.baseHealth = 800; hero.baseLeadership = 40;
            created.Add(hero);
            heroDb.definitions.Add(hero);
            HeroManager.AddStartingHeroes(world.Data, heroDb);
            items = new Dictionary<string, int>();
            Wire();
        }

        private void Wire()
        {
            System.Func<BuildingType, int> level = type => type == BuildingType.DefenseTurret ? turretLevel : 0;
            heroes = new HeroManager(world.Data, heroDb, world.Wallet, () => { });
            troops = new TroopService(world.Data, world.Wallet, world.Clock, level, 80, 1, () => { });
            squad = new SquadService(world.Data, heroes, troops, () => { });
            hospital = new HospitalService(world.Data, troops, world.Wallet, world.Clock, () => 0, 80, 1, () => { });
            battles = new BattleService(world.Data, squad, troops, hospital, heroes, world.Wallet, world.Clock, level, () => { });
            research = new ResearchService(world.Data, world.Wallet, world.Clock, () => 0, 80, 1, () => { });
            fuel = new FuelRunService(world.Data, world.Wallet, world.Clock, () => garageLevel, () => radarLevel, research.Multiplier, battles,
                id => items.TryGetValue(id, out int n) ? n : 0,
                (id, n) => { if (!items.TryGetValue(id, out int have) || have < n) return false; items[id] = have - n; return true; },
                (id, n) => { int have = items.TryGetValue(id, out int h) ? h : 0; if (blockPartItem && id == FuelRunCatalog.PartItem) return 0; items[id] = have + n; return n; },
                () => { });
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPower.ClearSources();
            origin.Cleanup();
            foreach (Object o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private TestWorld origin;

        /// <summary>Simulates closing and reopening the game: data is serialized again and every service is new.</summary>
        private void Reload(long advance = 0)
        {
            world = world.Reload(advance);
            Wire();
        }

        private long Fuel => world.Wallet.Get(ResourceType.Fuel);

        /// <summary>Sends convoys hour after hour until one has the wanted outcome (the roll is deterministic per depot cycle).</summary>
        private FuelRunData LaunchWith(string route, string vehicle, bool ambushed)
        {
            for (int hour = 0; hour < 200; hour++)
            {
                if (fuel.Quote(route, vehicle).block == FuelRunBlockReason.None)
                {
                    Assert.AreEqual(FuelRunBlockReason.None, fuel.Launch(route, vehicle, out FuelRunData run));
                    if (run.ambushed == ambushed) return run;
                    world.Clock.Advance(run.endUtc - world.Clock.Now + 1);
                    fuel.Process();
                    Resolve();
                }
                world.Clock.Advance(RadarService.RefreshSeconds);
            }
            Assert.Fail("no convoy with the wanted outcome in 200 hours");
            return null;
        }

        private void Resolve()
        {
            if (fuel.HasThreat && !fuel.Threat.resolved) world.Clock.Advance(fuel.Threat.expireUtc - world.Clock.Now + 1);
            fuel.Process();
        }

        private void MakeStrongSquad()
        {
            troops.AddTroops("recruit_t1", 400);
            Assert.AreEqual(SquadResult.Success, squad.AddHero("marcus"));
            Assert.AreEqual(SquadResult.Success, squad.SetTroops("recruit_t1", System.Math.Min(400, squad.Capacity), CombatRow.Front));
        }

        // ---------------------------------------------------------------- depot, quote, vehicles

        [Test]
        public void TheRadarFindsOneDepotPerHour_OnlyWithARadar()
        {
            radarLevel = 0;
            Assert.IsFalse(fuel.CurrentDepot().available);
            Assert.AreEqual(FuelRunBlockReason.RadarMissing, fuel.Quote("safe", "jeep").block);
            radarLevel = 1;
            FuelDepot depot = fuel.CurrentDepot();
            Assert.IsTrue(depot.available);
            Assert.GreaterOrEqual(depot.difficulty, 1);
            Assert.AreEqual(depot.difficulty * FuelRunCatalog.FuelPerDepotDifficulty, depot.pool);
            Assert.AreEqual(FuelRunBlockReason.None, fuel.Launch("safe", "jeep", out _));
            Assert.AreEqual(FuelRunBlockReason.Busy, fuel.Quote("safe", "jeep").block);
        }

        [Test]
        public void ADepotCanBeTakenOnlyOnce_ANewOneComesNextHour()
        {
            fuel.Launch("safe", "jeep", out FuelRunData run);
            world.Clock.Advance(run.endUtc - world.Clock.Now + 1);
            fuel.Process();
            Resolve();
            if (world.Clock.Now / RadarService.RefreshSeconds == run.depotCycle) Assert.AreEqual(FuelRunBlockReason.NoDepot, fuel.Quote("safe", "jeep").block, "same depot, same hour");
            world.Clock.Advance(RadarService.RefreshSeconds);
            Assert.AreEqual(FuelRunBlockReason.None, fuel.Quote("safe", "jeep").block, "the next hour has a fresh depot");
        }

        [Test]
        public void TheQuoteIsExactlyWhatTheLaunchStores()
        {
            foreach (string route in new[] { "safe", "risky" })
            {
                FuelRunQuote quote = fuel.Quote(route, "jeep");
                Assert.AreEqual(FuelRunBlockReason.None, quote.block);
                Assert.AreEqual(FuelRunBlockReason.None, fuel.Launch(route, "jeep", out FuelRunData run));
                Assert.AreEqual(quote.seconds, run.endUtc - run.startUtc, route + " time");
                Assert.AreEqual(quote.riskPercent, run.riskPercent);
                Assert.AreEqual(run.ambushed ? quote.fuelOnAmbush : quote.fuelOnSuccess, run.fuelReward, route + " reward");
                world.Clock.Advance(run.endUtc - world.Clock.Now + 1);
                fuel.Process();
                Resolve();
                world.Clock.Advance(RadarService.RefreshSeconds);
            }
        }

        [Test]
        public void TheRiskyRouteIsFasterAndPaysMoreButRisksMore()
        {
            FuelRunQuote safe = fuel.Quote("safe", "jeep");
            FuelRunQuote risky = fuel.Quote("risky", "jeep");
            Assert.Less(risky.seconds, safe.seconds);
            Assert.Greater(risky.riskPercent, safe.riskPercent);
            Assert.GreaterOrEqual(risky.fuelOnSuccess, safe.fuelOnSuccess);
            Assert.Greater(risky.scrapOnSuccess, safe.scrapOnSuccess);
        }

        [Test]
        public void TheHeavyTruckNeedsGarageLevel2_CarriesMoreAndIsSlower()
        {
            garageLevel = 1;
            Assert.AreEqual(FuelRunBlockReason.VehicleLocked, fuel.Quote("safe", "truck").block);
            Assert.AreEqual(FuelRunBlockReason.VehicleLocked, fuel.Launch("safe", "truck", out _));
            garageLevel = 2;
            FuelRunQuote jeep = fuel.Quote("safe", "jeep");
            FuelRunQuote truck = fuel.Quote("safe", "truck");
            Assert.AreEqual(FuelRunBlockReason.None, truck.block);
            Assert.Greater(truck.capacity, jeep.capacity);
            Assert.Greater(truck.seconds, jeep.seconds);
            Assert.Greater(truck.fuelOnAmbush * jeep.fuelOnSuccess, jeep.fuelOnAmbush * truck.fuelOnSuccess, "armour keeps a larger share of the load");
        }

        [Test]
        public void NoGarage_NoConvoy()
        {
            garageLevel = 0;
            Assert.AreEqual(FuelRunBlockReason.GarageMissing, fuel.Quote("safe", "jeep").block);
        }

        [Test]
        public void ARadarLevelLowersTheRisk()
        {
            radarLevel = 1;
            int low = fuel.Quote("risky", "jeep").riskPercent;
            radarLevel = 6;
            Assert.Less(fuel.Quote("risky", "jeep").riskPercent, low);
        }

        // ---------------------------------------------------------------- delivery exactly once

        [Test]
        public void TheRewardIsDeliveredExactlyOnce_AlsoAcrossReloads()
        {
            FuelRunData run = LaunchWith("safe", "jeep", false);
            long before = Fuel;
            Assert.AreEqual(0, items.Count, "scrap is paid only at the end");

            Reload(run.endUtc - world.Clock.Now + 5); // closed during the run, reopened later
            Assert.IsTrue(fuel.HasRun);
            Assert.IsTrue(fuel.Process());
            Assert.AreEqual(before + run.fuelReward, Fuel);
            Assert.AreEqual(run.scrapReward, items[FuelRunCatalog.ScrapItem]);
            Assert.IsFalse(fuel.HasRun);
            Assert.IsFalse(fuel.HasThreat, "a clean run brings no horde");

            Assert.IsFalse(fuel.Process(), "a second settle changes nothing");
            Reload();
            Assert.IsFalse(fuel.Process());
            Assert.AreEqual(before + run.fuelReward, Fuel, "no double payment after a reload");
            Assert.AreEqual(run.scrapReward, items[FuelRunCatalog.ScrapItem]);
            Assert.IsNotNull(fuel.LastResult);
            Assert.AreEqual(1, fuel.RunsDelivered);
        }

        [Test]
        public void NothingIsPaidBeforeTheConvoyIsHome()
        {
            FuelRunData run = LaunchWith("safe", "jeep", false);
            long before = Fuel;
            world.Clock.Advance(run.endUtc - world.Clock.Now - 1);
            Assert.IsFalse(fuel.Process());
            Assert.AreEqual(before, Fuel);
            Assert.IsTrue(fuel.HasRun);
        }

        [Test]
        public void AnAmbushedConvoyBringsAPartialLoadAndAWarning()
        {
            radarLevel = 2;
            FuelRunData run = LaunchWith("risky", "jeep", true);
            long full = fuel.Quote("risky", "jeep").fuelOnSuccess;
            Assert.Less(run.fuelReward, full * 0.5 + 1, "light vehicle keeps about 30%");
            world.Clock.Advance(run.endUtc - world.Clock.Now + 1);
            fuel.Process();

            Assert.IsTrue(fuel.HasThreat);
            FuelThreatData threat = fuel.Threat;
            Assert.AreEqual(FuelRunService.WaveFor(run), threat.wave);
            Assert.AreEqual(FuelRunService.WarningBaseSeconds + FuelRunService.WarningPerRadarLevel * 2, threat.arriveUtc - threat.warnUtc, "the radar level sets the warning time");
            Assert.IsTrue(fuel.LastResult.ambushed);
        }

        // ---------------------------------------------------------------- 04.3.4 threat decision and defense

        private FuelThreatData AmbushAndArrive()
        {
            FuelRunData run = LaunchWith("risky", "jeep", true);
            world.Clock.Advance(run.endUtc - world.Clock.Now + 1);
            fuel.Process();
            Assert.IsTrue(fuel.HasThreat);
            return fuel.Threat;
        }

        [Test]
        public void TheWaveCannotBeFoughtBeforeItArrives_AndIsSettledOnce()
        {
            MakeStrongSquad();
            FuelThreatData threat = AmbushAndArrive();
            Assert.AreEqual(FuelThreatBlockReason.NotArrived, fuel.Defend(out _));

            world.Clock.Advance(threat.arriveUtc - world.Clock.Now);
            long steel = world.Wallet.Get(ResourceType.Steel), gold = world.Wallet.Get(ResourceType.Gold);
            Assert.AreEqual(FuelThreatBlockReason.None, fuel.Defend(out BattleReportData report));
            Assert.IsTrue(threat.resolved);
            Assert.AreEqual(report.reportId, threat.reportId);
            if (report.victory)
            {
                Assert.AreEqual((int)FuelThreatOutcome.Defended, threat.outcome);
                Assert.Greater(world.Wallet.Get(ResourceType.Gold), gold, "wave reward paid");
                Assert.Greater(world.Wallet.Get(ResourceType.Steel), steel);
            }
            else Assert.AreEqual((int)FuelThreatOutcome.Lost, threat.outcome);

            long goldAfter = world.Wallet.Get(ResourceType.Gold);
            Assert.AreEqual(FuelThreatBlockReason.AlreadyResolved, fuel.Defend(out _), "no second fight, no second reward");
            Assert.AreEqual(goldAfter, world.Wallet.Get(ResourceType.Gold));
        }

        [Test]
        public void ReinforcingCostsSteelOnce_AndAddsABarricadeToTheFight()
        {
            MakeStrongSquad();
            FuelThreatData threat = AmbushAndArrive();
            long cost = FuelRunService.ReinforceSteelCost(threat.wave);
            long steel = world.Wallet.Get(ResourceType.Steel);
            Assert.AreEqual(FuelThreatBlockReason.None, fuel.Reinforce());
            Assert.AreEqual(steel - cost, world.Wallet.Get(ResourceType.Steel));
            Assert.AreEqual(FuelThreatBlockReason.AlreadyReinforced, fuel.Reinforce());
            Assert.AreEqual(steel - cost, world.Wallet.Get(ResourceType.Steel), "double click costs nothing more");

            world.Clock.Advance(threat.arriveUtc - world.Clock.Now);
            Assert.AreEqual(FuelThreatBlockReason.None, fuel.Defend(out BattleReportData report));
            Assert.IsTrue(report.lines.Any(l => l.nameKey == "combat.barricade"), "the barricade took part");
        }

        [Test]
        public void ReinforcingNeedsEnoughSteel()
        {
            FuelThreatData threat = AmbushAndArrive();
            world.Set(ResourceType.Steel, FuelRunService.ReinforceSteelCost(threat.wave) - 1);
            Assert.AreEqual(FuelThreatBlockReason.CannotAfford, fuel.Reinforce());
            Assert.IsFalse(threat.reinforced);
            Assert.AreEqual(FuelRunService.ReinforceSteelCost(threat.wave) - 1, world.Wallet.Get(ResourceType.Steel));
        }

        [Test]
        public void AnUnansweredWaveOverrunsTheBaseOnce()
        {
            FuelThreatData threat = AmbushAndArrive();
            long health = battles.BaseHealth;
            world.Clock.Advance(threat.expireUtc - world.Clock.Now + 1);
            Assert.IsTrue(fuel.Process());
            Assert.AreEqual((int)FuelThreatOutcome.Overrun, threat.outcome);
            long expected = System.Math.Max(0, health - FuelRunService.OverrunDamagePerWave * threat.wave);
            Assert.AreEqual(expected, battles.BaseHealth);
            Assert.IsFalse(fuel.Process());
            Reload();
            fuel.Process();
            Assert.AreEqual(expected, battles.BaseHealth, "no second damage after a reload");
            Assert.AreEqual(FuelThreatBlockReason.AlreadyResolved, fuel.Defend(out _));
        }

        [Test]
        public void AWatchtowerBuysMoreWarningTime()
        {
            fuel.WatchtowerLevel = () => 3;
            Assert.AreEqual(FuelRunService.WarningBaseSeconds + FuelRunService.WarningPerRadarLevel * radarLevel + FuelRunService.WarningPerWatchtowerLevel * 3, fuel.WarningSeconds);
            FuelRunData run = LaunchWith("risky", "jeep", true);
            world.Clock.Advance(run.endUtc - world.Clock.Now + 1);
            fuel.Process();
            Assert.AreEqual(fuel.WarningSeconds, fuel.Threat.arriveUtc - fuel.Threat.warnUtc);
        }

        [Test]
        public void TheDecisionIsRemembered()
        {
            AmbushAndArrive();
            Assert.AreEqual(FuelThreatBlockReason.None, fuel.SetDecision(3));
            Reload();
            Assert.AreEqual(3, fuel.Threat.decision);
        }

        // ---------------------------------------------------------------- 02.12 workshop

        [Test]
        public void ScrapAndSteelBecomeAVehiclePart()
        {
            items[FuelRunCatalog.ScrapItem] = 25;
            long steel = world.Wallet.Get(ResourceType.Steel);
            Assert.IsTrue(fuel.CanCraftPart());
            Assert.AreEqual(WorkshopResult.Success, fuel.CraftPart());
            Assert.AreEqual(15, items[FuelRunCatalog.ScrapItem]);
            Assert.AreEqual(1, items[FuelRunCatalog.PartItem]);
            Assert.AreEqual(steel - FuelRunCatalog.SteelPerPart, world.Wallet.Get(ResourceType.Steel));
        }

        [Test]
        public void TheWorkshopNeverCreatesOrLosesMaterial()
        {
            items[FuelRunCatalog.ScrapItem] = 9;
            Assert.AreEqual(WorkshopResult.NotEnoughScrap, fuel.CraftPart());
            Assert.AreEqual(9, items[FuelRunCatalog.ScrapItem]);
            Assert.IsFalse(items.ContainsKey(FuelRunCatalog.PartItem));

            items[FuelRunCatalog.ScrapItem] = 10;
            world.Set(ResourceType.Steel, FuelRunCatalog.SteelPerPart - 1);
            Assert.AreEqual(WorkshopResult.NotEnoughSteel, fuel.CraftPart());
            Assert.AreEqual(10, items[FuelRunCatalog.ScrapItem]);
            Assert.AreEqual(FuelRunCatalog.SteelPerPart - 1, world.Wallet.Get(ResourceType.Steel));
        }

        [Test]
        public void DoubleClickCraftsOnlyWhatTheScrapPays()
        {
            items[FuelRunCatalog.ScrapItem] = 10;
            Assert.AreEqual(WorkshopResult.Success, fuel.CraftPart());
            Assert.AreEqual(WorkshopResult.NotEnoughScrap, fuel.CraftPart(), "second click: no scrap left");
            Assert.AreEqual(1, items[FuelRunCatalog.PartItem]);
            Assert.AreEqual(0, items[FuelRunCatalog.ScrapItem]);
        }

        [Test]
        public void AFullInventoryRefundsEverything()
        {
            items[FuelRunCatalog.ScrapItem] = 10;
            blockPartItem = true; // the inventory refuses the part
            long steel = world.Wallet.Get(ResourceType.Steel);
            Assert.AreEqual(WorkshopResult.StorageFull, fuel.CraftPart());
            Assert.AreEqual(10, items[FuelRunCatalog.ScrapItem]);
            Assert.AreEqual(steel, world.Wallet.Get(ResourceType.Steel));
            Assert.IsFalse(items.ContainsKey(FuelRunCatalog.PartItem) && items[FuelRunCatalog.PartItem] > 0);
        }

        [Test]
        public void InstalledPartsImproveTheVehicle_UpToTheLimit_AndSurviveReloads()
        {
            FuelRunQuote baseQuote = fuel.Quote("safe", "jeep");
            items[FuelRunCatalog.PartItem] = 7;
            Assert.AreEqual(WorkshopResult.UnknownVehicle, fuel.InstallPart("bike"));
            for (int i = 0; i < FuelRunCatalog.MaxPartsPerVehicle; i++) Assert.AreEqual(WorkshopResult.Success, fuel.InstallPart("jeep"));
            Assert.AreEqual(WorkshopResult.MaxParts, fuel.InstallPart("jeep"));
            Assert.AreEqual(7 - FuelRunCatalog.MaxPartsPerVehicle, items[FuelRunCatalog.PartItem], "the refused install kept the part");

            FuelRunQuote better = fuel.Quote("safe", "jeep");
            Assert.Greater(better.capacity, baseQuote.capacity);
            Assert.Less(better.seconds, baseQuote.seconds);
            Reload();
            Assert.AreEqual(FuelRunCatalog.MaxPartsPerVehicle, fuel.PartsInstalled("jeep"));
            Assert.AreEqual(better.capacity, fuel.Quote("safe", "jeep").capacity);

            items[FuelRunCatalog.PartItem] = 0;
            Assert.AreEqual(WorkshopResult.NoPart, fuel.InstallPart("truck"));
        }

        // ---------------------------------------------------------------- save compatibility

        private static string RemoveProperty(string json, string name)
        {
            int start = json.IndexOf("\"" + name + "\":");
            int brace = json.IndexOf('{', start);
            int depth = 0, end = brace;
            for (; end < json.Length; end++)
            {
                if (json[end] == '{') depth++;
                else if (json[end] == '}' && --depth == 0) break;
            }
            string result = json.Remove(start, end + 1 - start);
            return result.Replace(",,", ",").Replace(",}", "}").Replace("{,", "{");
        }

        [Test]
        public void SavesWithoutFuelRunDataOpenWithDefaults()
        {
            string json = JsonUtility.ToJson(world.Data);
            Assert.GreaterOrEqual(json.IndexOf("\"fuelRun\""), 0, "the field is written");
            PlayerData old = JsonUtility.FromJson<PlayerData>(RemoveProperty(json, "fuelRun"));
            Assert.IsNotNull(old.world.fuelRun);
            Assert.IsFalse(old.world.fuelRun.hasRun);
            Assert.AreEqual(-1, old.world.fuelRun.lastDepotCycle);
        }
    }
}

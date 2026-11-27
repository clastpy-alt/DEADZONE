using System;
using System.Collections;
using System.IO;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.SaveSystem;
using Deadzone.UI;
using Deadzone.World;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>The playable loop of the fuel run in the real Base scene: radar depot → route/vehicle quote → convoy → ambush → radar warning → base defense → reward → scrap workshop.</summary>
    public sealed class FuelRunPlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private string saveDirectory;
        private TestClock clock;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-fuelrun-" + Guid.NewGuid().ToString("N"));
            clock = new TestClock();
            Game.ResetForTests(saveDirectory, clock);
        }

        [TearDown]
        public void TearDown()
        {
            MilitaryPanel.Close();
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static IEnumerator LoadBase()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;
        }

        private static string AllText()
        {
            var panel = UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>();
            return panel == null ? "" : string.Join("\n", panel.GetComponentsInChildren<TMP_Text>().Select(t => t.text));
        }

        [UnityTest]
        public IEnumerator NewPlayer_HasTheGarageAndRadarAndSeesAFullQuoteBeforeSending()
        {
            yield return LoadBase();
            Assert.IsNotNull(Game.FuelRuns);
            Assert.GreaterOrEqual(Game.FuelRuns.GarageLevel, 1, "the Convoy Garage is part of the starting base");
            Assert.GreaterOrEqual(Game.FuelRuns.RadarLevel, 1);
            FuelRunQuote quote = Game.FuelRuns.Quote("risky", "jeep");
            Assert.AreEqual(FuelRunBlockReason.None, quote.block);
            Assert.Greater(quote.seconds, 0);
            Assert.Greater(quote.fuelOnSuccess, 0);
            Assert.Greater(quote.riskPercent, 0);

            MilitaryPanel.Open(MilitaryPanel.Tab.Convoy);
            yield return null;
            string text = AllText();
            StringAssert.Contains(Loc.T("fuelrun.route.safe"), text);
            StringAssert.Contains(Loc.T("fuelrun.route.risky"), text);
            StringAssert.Contains(Loc.T("fuelrun.vehicle.jeep"), text);
            StringAssert.Contains(Loc.T("fuelrun.vehicle.truck"), text, "the heavy truck is listed (locked until Garage level 2)");
            StringAssert.Contains(Loc.T("fuelrun.workshop.title"), text);

            MilitaryPanel.Open(MilitaryPanel.Tab.Radar);
            yield return null;
            StringAssert.Contains(Loc.T("radar.depot.hint"), AllText(), "the radar tab points to the depot it found");
        }

        [UnityTest]
        public IEnumerator RadarRouteConvoyAmbushDefenseReward_PlaysEndToEnd_AndSurvivesASaveLoad()
        {
            yield return LoadBase();
            Game.Wallet.Add(ResourceType.Food, 5000);
            Game.Wallet.Add(ResourceType.Steel, 20000);
            Game.Wallet.Add(ResourceType.Energy, 100);
            Assert.AreEqual(Deadzone.Troops.TrainBlockReason.None, Game.Troops.Train("recruit_t1", Deadzone.Troops.TroopService.BatchLimit(Game.Buildings.GetLevel("barracks"))));
            clock.Now += 100_000;
            Game.Tick();
            Assert.AreEqual(SquadResult.Success, Game.Squad.AddHero("marcus"));
            Assert.AreEqual(SquadResult.Success, Game.Squad.SetTroops("recruit_t1", Math.Min(Game.Troops.GetCount("recruit_t1"), Game.Squad.Capacity), CombatRow.Front));

            // risky route until the deterministic roll is an ambush
            FuelRunData run = null;
            for (int hour = 0; hour < 100 && (run == null || !run.ambushed); hour++)
            {
                clock.Now += 3600;
                Game.Tick();
                Assert.AreEqual(FuelRunBlockReason.None, Game.FuelRuns.Launch("risky", "jeep", out run));
                if (run.ambushed) break;
                clock.Now = run.endUtc + 1;
                Game.Tick();
                Assert.IsFalse(Game.FuelRuns.HasRun, "the convoy was delivered");
            }
            Assert.IsNotNull(run);
            Assert.IsTrue(run.ambushed);

            long fuelBefore = Game.Wallet.Get(ResourceType.Fuel);
            int scrapBefore = Game.Inventory.Count(FuelRunCatalog.ScrapItem);
            clock.Now = run.endUtc + 1;
            Game.Tick();
            Assert.IsTrue(Game.FuelRuns.HasThreat, "the ambush brought the radar warning");
            Assert.Greater(Game.Wallet.Get(ResourceType.Fuel), fuelBefore - 1, "the partial load arrived");
            Assert.Greater(Game.Inventory.Count(FuelRunCatalog.ScrapItem), scrapBefore - 1);

            MilitaryPanel.Open(MilitaryPanel.Tab.Convoy);
            yield return null;
            StringAssert.Contains(Loc.T("fuelrun.threat.title"), AllText());

            int delivered = Game.FuelRuns.RunsDelivered;
            Game.Save(true);
            Game.ResetForTests(saveDirectory, clock);
            Game.EnsureInitialized();
            Assert.IsTrue(Game.FuelRuns.HasThreat, "the warning survives a reload");
            Assert.AreEqual(delivered, Game.FuelRuns.RunsDelivered);

            long fuelAfterReload = Game.Wallet.Get(ResourceType.Fuel);
            Game.Tick();
            Assert.AreEqual(fuelAfterReload, Game.Wallet.Get(ResourceType.Fuel), "the load is not paid a second time");

            FuelThreatData threat = Game.FuelRuns.Threat;
            Assert.AreEqual(FuelThreatBlockReason.None, Game.FuelRuns.Reinforce());
            clock.Now = threat.arriveUtc;
            Assert.AreEqual(FuelThreatBlockReason.None, Game.FuelRuns.Defend(out BattleReportData report));
            Assert.AreEqual(report.reportId, Game.FuelRuns.Threat.reportId);
            Assert.IsTrue(Game.FuelRuns.Threat.resolved);
            Assert.AreEqual(FuelThreatBlockReason.AlreadyResolved, Game.FuelRuns.Defend(out _));
        }

        [UnityTest]
        public IEnumerator ScrapWorkshop_TurnsConvoyScrapIntoAVehiclePart_WithTheRealInventory()
        {
            yield return LoadBase();
            Game.Wallet.Add(ResourceType.Steel, 5000);
            Assert.AreEqual(25, Game.Inventory.Add(FuelRunCatalog.ScrapItem, 25));
            Assert.AreEqual(WorkshopResult.Success, Game.FuelRuns.CraftPart());
            Assert.AreEqual(15, Game.Inventory.Count(FuelRunCatalog.ScrapItem));
            Assert.AreEqual(1, Game.Inventory.Count(FuelRunCatalog.PartItem));
            Assert.AreEqual(WorkshopResult.Success, Game.FuelRuns.InstallPart("jeep"));
            Assert.AreEqual(0, Game.Inventory.Count(FuelRunCatalog.PartItem));
            Assert.AreEqual(1, Game.FuelRuns.PartsInstalled("jeep"));

            Game.Save(true);
            Game.ResetForTests(saveDirectory, clock);
            Game.EnsureInitialized();
            Assert.AreEqual(15, Game.Inventory.Count(FuelRunCatalog.ScrapItem), "scrap survives the save");
            Assert.AreEqual(1, Game.FuelRuns.PartsInstalled("jeep"));
            Assert.AreEqual(WorkshopResult.NoPart, Game.FuelRuns.InstallPart("jeep"));
        }
    }
}

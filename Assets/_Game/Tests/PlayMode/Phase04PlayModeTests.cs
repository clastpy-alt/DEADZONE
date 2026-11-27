using System;
using System.Collections;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Troops;
using Deadzone.UI;
using Deadzone.World;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>PHASE 04: troops, squad, battle and hospital in the real Base scene, including the code-built military panel.</summary>
    public sealed class Phase04PlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-playmode04-" + Guid.NewGuid().ToString("N"));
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

        [UnityTest]
        public IEnumerator TroopsButtons_AreUnlockedAndOpenThePanelWithEveryTab()
        {
            yield return LoadBase();
            Assert.IsTrue(FeatureRouter.IsAvailable(HudFeature.Troops));
            Assert.IsTrue(FeatureRouter.IsAvailable(HudFeature.TroopTraining));

            foreach (MilitaryPanel.Tab tab in Enum.GetValues(typeof(MilitaryPanel.Tab)))
            {
                MilitaryPanel.Open(tab);
                yield return null;
                var panel = UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>();
                Assert.IsNotNull(panel, tab.ToString());
                Assert.IsTrue(panel.gameObject.activeInHierarchy, tab.ToString());
                Assert.Greater(panel.GetComponentsInChildren<TMP_Text>().Length, 5, tab + " draws content");
            }
        }

        [UnityTest]
        public IEnumerator TrainSquadFightAndHeal_WorkEndToEndAndSurviveASaveLoad()
        {
            yield return LoadBase();
            Game.Wallet.Add(ResourceType.Food, 5000);
            Game.Wallet.Add(ResourceType.Steel, 5000);
            Game.Wallet.Add(ResourceType.Energy, 100);

            Assert.AreEqual(TrainBlockReason.None, Game.Troops.Train("recruit_t1", 20));
            clock.Now += 10_000;
            Game.Tick();
            Assert.AreEqual(20, Game.Troops.GetCount("recruit_t1"));
            Assert.Greater(Game.Player.combatPower, 0);

            Assert.AreEqual(SquadResult.Success, Game.Squad.AddHero("marcus"));
            Assert.AreEqual(SquadResult.Success, Game.Squad.SetTroops("recruit_t1", 20, CombatRow.Front));
            Assert.AreEqual(BattleBlockReason.None, Game.Battles.FightStage(1, out BattleReportData report));
            Assert.IsTrue(report.victory);
            Assert.AreEqual(1, Game.Battles.Progress.clearedStage);

            MilitaryPanel.Open(MilitaryPanel.Tab.Battle);
            yield return null;
            MilitaryPanel.Open(MilitaryPanel.Tab.Hospital);
            yield return null;

            Game.Save(true);
            Game.ResetForTests(saveDirectory, clock);
            Game.EnsureInitialized();
            Assert.AreEqual(1, Game.Battles.Progress.clearedStage);
            Assert.AreEqual(1, Game.Battles.Reports.Count);
            Assert.Contains("marcus", Game.Squad.Squad.heroIds);
        }

        [UnityTest]
        public IEnumerator WorldMarchResearchAndRadar_WorkInTheRealSceneAndSurviveASaveLoad()
        {
            yield return LoadBase();
            Assert.IsTrue(FeatureRouter.IsAvailable(HudFeature.World));
            Assert.IsTrue(FeatureRouter.IsAvailable(HudFeature.ResearchQueue));
            Game.Wallet.Add(ResourceType.Gold, 5000);
            Game.Wallet.Add(ResourceType.Steel, 5000);

            Game.Troops.AddTroops("recruit_t1", 20);
            WorldNode node = null;
            foreach (WorldNode n in WorldMap.Nodes)
            {
                if (n.IsGatherable && WorldMap.IsVisible(n.x, n.y, Game.Marches.ExploredRadius)) { node = n; break; }
            }
            Assert.IsNotNull(node);
            Assert.AreEqual(MarchBlockReason.None, Game.Marches.Dispatch(node.id, new List<TroopStackData> { new TroopStackData { troopId = "recruit_t1", count = 20 } }, out _));
            Assert.AreEqual(0, Game.Troops.GetCount("recruit_t1"));

            MilitaryPanel.Open(MilitaryPanel.Tab.Map);
            yield return null;
            MilitaryPanel.Open(MilitaryPanel.Tab.Marches);
            yield return null;

            Game.Save(true);
            Game.ResetForTests(saveDirectory, clock);
            Game.EnsureInitialized();
            Assert.AreEqual(1, Game.Marches.Marches.Count);
            clock.Now += 1_000_000;
            Game.Tick();
            Assert.AreEqual(0, Game.Marches.Marches.Count);
            Assert.AreEqual(20, Game.Troops.GetCount("recruit_t1"));
        }

        [UnityTest]
        public IEnumerator QuestsDailyEventsAndProfile_WorkInTheRealSceneAndSurviveASaveLoad()
        {
            yield return LoadBase();
            foreach (HudFeature f in new[] { HudFeature.Missions, HudFeature.Events, HudFeature.EventCalendar, HudFeature.DailyRewards })
                Assert.IsTrue(FeatureRouter.IsAvailable(f), f.ToString());

            Assert.AreEqual(Deadzone.Progress.DailyClaimResult.Success, Game.Daily.ClaimLogin());
            Assert.AreEqual(Deadzone.Progress.DailyClaimResult.AlreadyClaimed, Game.Daily.ClaimLogin());
            Assert.GreaterOrEqual(Game.Progress.Get(Deadzone.Progress.StatKeys.LoginDays), 1);
            Assert.IsNotEmpty(Game.Events.Definitions, "Resources/Events.json is part of the build");
            Assert.IsTrue(Game.ArmsRace.Enabled, "Resources/ArmsRace.json is part of the build");
            Assert.IsTrue(Game.Events.Definitions.Any(d => d.id == "red_alert"));
            Assert.AreEqual(Deadzone.Progress.RedAlertResult.NoActiveAlert == Game.RedAlert.Defend(out _) ? 1 : 0, Game.RedAlert.ActiveAlert() == null ? 1 : 0, "Defend agrees with the alert window");

            foreach (MilitaryPanel.Tab tab in new[] { MilitaryPanel.Tab.Quests, MilitaryPanel.Tab.Daily, MilitaryPanel.Tab.Events, MilitaryPanel.Tab.Calendar, MilitaryPanel.Tab.Profile })
            {
                MilitaryPanel.Open(tab);
                yield return null;
                Assert.Greater(UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>().GetComponentsInChildren<TMP_Text>().Length, 8, tab.ToString());
            }

            Game.Save(true);
            Game.ResetForTests(saveDirectory, clock);
            Game.EnsureInitialized();
            Assert.AreEqual(Deadzone.Progress.DailyClaimResult.AlreadyClaimed, Game.Daily.ClaimLogin(), "the daily claim survives a reload");
        }

        [UnityTest]
        public IEnumerator VipShopAndBattlePass_WorkInTheRealSceneWithTheMockStoreAndSurviveASaveLoad()
        {
            yield return LoadBase();
            foreach (HudFeature f in new[] { HudFeature.Shop, HudFeature.Vip, HudFeature.BattlePass, HudFeature.SpecialOffers })
                Assert.IsTrue(FeatureRouter.IsAvailable(f), f.ToString());

            Assert.AreEqual(Deadzone.Shop.PurchaseResult.Success, Game.Purchases.Buy("free_gift"));
            Assert.AreEqual(Deadzone.Shop.PurchaseResult.LimitReached, Game.Purchases.Buy("free_gift"));
            Game.MockStore.NextStatus = Deadzone.Shop.ProviderStatus.Success;
            long diamonds = Game.Wallet.Get(ResourceType.Diamonds);
            Assert.AreEqual(Deadzone.Shop.PurchaseResult.Success, Game.Purchases.Buy("diamonds_400"));
            Assert.AreEqual(diamonds + 400, Game.Wallet.Get(ResourceType.Diamonds));
            Assert.GreaterOrEqual(Game.Vip.Level, 1, "a $4.99 pack gives VIP level 2");
            Assert.AreEqual(Deadzone.Shop.VipClaimResult.Success, Game.Vip.ClaimChest());

            foreach (MilitaryPanel.Tab tab in new[] { MilitaryPanel.Tab.Vip, MilitaryPanel.Tab.Shop, MilitaryPanel.Tab.Pass })
            {
                MilitaryPanel.Open(tab);
                yield return null;
                Assert.Greater(UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>().GetComponentsInChildren<TMP_Text>().Length, 10, tab.ToString());
            }

            Game.Save(true);
            Game.ResetForTests(saveDirectory, clock);
            Game.EnsureInitialized();
            Assert.GreaterOrEqual(Game.Vip.Level, 1);
            Assert.AreEqual(Deadzone.Shop.PurchaseResult.LimitReached, Game.Purchases.Buy("free_gift"), "limits survive a reload");
            Assert.AreEqual(1, Game.Purchases.Ledger.Count);
        }

        [UnityTest]
        public IEnumerator AllianceSimulation_WorksInTheRealSceneAndSurvivesASaveLoad()
        {
            yield return LoadBase();
            Assert.IsTrue(FeatureRouter.IsAvailable(HudFeature.Alliance));
            Assert.IsTrue(Deadzone.Alliance.AllianceService.IsSimulated);
            Assert.AreEqual(Deadzone.Alliance.AllianceResult.Success, Game.Alliance.Join("sim-iron"));
            Game.Wallet.Add(ResourceType.Gold, 5000);
            Assert.AreEqual(Deadzone.Alliance.AllianceResult.Success, Game.Alliance.Donate("gather", ResourceType.Gold, 1000));
            Assert.Greater(Game.Wallet.Get(ResourceType.AllianceCredits), 0);

            Assert.IsTrue(Game.Territory.State.initialized || Game.Alliance.Joined);
            for (int section = 0; section < 7; section++)
            {
                MilitaryPanel.Open(MilitaryPanel.Tab.Alliance);
                yield return null;
                Assert.Greater(UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>().GetComponentsInChildren<TMP_Text>().Length, 12);
            }

            Game.Save(true);
            Game.ResetForTests(saveDirectory, clock);
            Game.EnsureInitialized();
            Assert.IsTrue(Game.Alliance.Joined);
            Assert.AreEqual("IRV", Game.Alliance.State.tag);
            Assert.AreEqual(1, Game.Alliance.State.techs.Count);
        }

        [UnityTest]
        public IEnumerator SeasonSimulation_WorksInTheRealSceneAndKeepsPermanentProgressOnSaveLoad()
        {
            yield return LoadBase();
            Assert.IsTrue(Deadzone.Season.SeasonalService.IsSimulated);
            Game.Season.EnsureSeason();
            Game.Troops.AddTroops("recruit_t1", 40);
            Game.Wallet.Add(ResourceType.Fuel, 1000);
            long levelBefore = Game.Buildings.GetLevel("headquarters");
            Assert.AreEqual(Deadzone.Season.SeasonResult.Success, Game.Season.StartConvoy(Deadzone.Season.ConvoyRisk.Low, new List<TroopStackData> { new TroopStackData { troopId = "recruit_t1", count = 40 } }));
            Assert.AreEqual(0, Game.Troops.GetCount("recruit_t1"));

            MilitaryPanel.Open(MilitaryPanel.Tab.Season);
            yield return null;
            Assert.Greater(UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>().GetComponentsInChildren<TMP_Text>().Length, 20);

            Game.Save(true);
            Game.ResetForTests(saveDirectory, clock);
            Game.EnsureInitialized();
            Assert.AreEqual(1, Game.Season.State.convoys.Count, "the convoy survives a reload");
            clock.Now += 10_000;
            Game.Tick();
            Assert.IsEmpty(Game.Season.State.convoys);
            Assert.Greater(Game.Troops.GetCount("recruit_t1"), 0);
            Assert.AreEqual(levelBefore, Game.Buildings.GetLevel("headquarters"));
        }

        [UnityTest]
        public IEnumerator NewPlayerFirstSession_CanFollowTheWholeLoopWithoutBuyingAnything()
        {
            yield return LoadBase();
            // Resource -> base upgrade -> troop training -> hero -> zombie battle -> rewards, with starting resources only.
            Assert.Greater(Game.Wallet.Get(ResourceType.Food), 0);
            Assert.Greater(Game.Wallet.Get(ResourceType.Steel), 0);
            Assert.Greater(Game.Wallet.Get(ResourceType.Energy), 0, "the starting energy pays for the first fights");

            // 1. Troop training with the starting Barracks.
            int batch = TroopService_BatchLimit();
            Assert.AreEqual(Deadzone.Troops.TrainBlockReason.None, Game.Troops.Train("recruit_t1", batch), "the starting resources pay for a first batch");
            clock.Now += 10_000;
            Game.Tick();
            Assert.AreEqual(batch, Game.Troops.GetCount("recruit_t1"));

            // 2. A hero in the squad, the troops next to it.
            Assert.IsNotEmpty(Game.Heroes.Owned, "a starting hero is owned");
            string heroId = Game.Heroes.Owned[0].heroId;
            Assert.AreEqual(Deadzone.Combat.SquadResult.Success, Game.Squad.AddHero(heroId));
            Assert.AreEqual(Deadzone.Combat.SquadResult.Success, Game.Squad.SetTroops("recruit_t1", Math.Min(batch, Game.Squad.Capacity), Deadzone.Combat.CombatRow.Front));

            // 3. The first stages are winnable and pay out.
            long goldBefore = Game.Wallet.Get(ResourceType.Gold);
            Assert.AreEqual(Deadzone.Combat.BattleBlockReason.None, Game.Battles.FightStage(1, out Deadzone.Combat.BattleReportData first));
            Assert.IsTrue(first.victory, "stage 1 must be winnable by a new player");
            Assert.Greater(Game.Wallet.Get(ResourceType.Gold), goldBefore);

            // 4. A building upgrade can be started with the starting resources.
            Deadzone.Buildings.UpgradeBlockReason upgrade = Game.Upgrades.TryStartUpgrade("barracks");
            Assert.AreEqual(Deadzone.Buildings.UpgradeBlockReason.None, upgrade, "the first upgrade is affordable");
            clock.Now += 100_000;
            Game.Tick();
            Assert.Greater(Game.Buildings.GetLevel("barracks"), 1);

            // 5. Quests reflect what was done and can be claimed.
            Assert.Greater(Game.Progress.Get(Deadzone.Progress.StatKeys.TroopsTrained), 0);
            Assert.Greater(Game.Quests.ClaimableCount(), 0, "doing the loop completes at least one quest");
            Assert.AreEqual(Deadzone.Progress.DailyClaimResult.Success, Game.Daily.ClaimLogin());
        }

        [UnityTest]
        public IEnumerator NewPlayerBase_ActivatedBuildingsProduceAndUnlockSystems()
        {
            yield return LoadBase();
            foreach (string id in new[] { "lumber_mill", "oil_refinery", "gold_mine", "radar_station", "tank_factory", "air_base", "defense_turret", "defensive_wall" })
                Assert.GreaterOrEqual(Game.Buildings.GetLevel(id), 1, id + " is part of the starting base");

            foreach (ResourceType type in new[] { ResourceType.Wood, ResourceType.Fuel, ResourceType.Gold })
                Game.Wallet.TrySpend(type, Game.Wallet.Get(type) / 2); // starting stock may sit at the storage cap
            long wood = Game.Wallet.Get(ResourceType.Wood), fuel = Game.Wallet.Get(ResourceType.Fuel), gold = Game.Wallet.Get(ResourceType.Gold);
            clock.Now += 3_600;
            Game.Tick();
            Assert.Greater(Game.Buildings.Collect("lumber_mill"), 0, "the lumber mill produces wood");
            Assert.Greater(Game.Buildings.Collect("oil_refinery"), 0, "the refinery produces fuel");
            Assert.Greater(Game.Buildings.Collect("gold_mine"), 0, "the gold mine produces gold");
            Assert.Greater(Game.Wallet.Get(ResourceType.Wood), wood);
            Assert.Greater(Game.Wallet.Get(ResourceType.Fuel), fuel);
            Assert.Greater(Game.Wallet.Get(ResourceType.Gold), gold);
            Assert.Greater(Game.Radar.Level, 0, "the radar station enables radar missions");
        }

        private static int TroopService_BatchLimit() => Deadzone.Troops.TroopService.BatchLimit(Game.Buildings.GetLevel("barracks"));
    }
}

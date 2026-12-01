using System;
using System.Linq;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.Tests
{
    /// <summary>BattleResultScreen: what the summary takes from a report, how the screen fills, and that it is built to the layout rules.</summary>
    public sealed class BattleResultScreenTests
    {
        private BattleResultScreen screen;
        private bool reduceBefore;

        [SetUp]
        public void SetUp()
        {
            reduceBefore = AccessibilitySettings.ReduceMotion;
            AccessibilitySettings.ReduceMotion = false;
            screen = BattleResultScreen.CreateDetached();
        }

        [TearDown]
        public void TearDown()
        {
            AccessibilitySettings.ReduceMotion = reduceBefore;
            if (screen != null) UnityEngine.Object.DestroyImmediate(screen.gameObject);
        }

        private static BattleReportData Report(bool victory, int heroes = 2, int troopTypes = 2)
        {
            var report = new BattleReportData { victory = victory, title = "Stage 3", rounds = 7, heroExperience = 120 };
            for (int i = 0; i < heroes; i++)
                report.lines.Add(new BattleReportLine { nameKey = "hero.h" + i, side = CombatSide.Player, isHero = true, initial = 1, lost = i == 0 ? 1 : 0 });
            for (int i = 0; i < troopTypes; i++)
                report.lines.Add(new BattleReportLine { nameKey = "troop.t" + i, side = CombatSide.Player, initial = 100, lost = 30 + i });
            report.lines.Add(new BattleReportLine { nameKey = "base.wall", side = CombatSide.Player, isStructure = true, initial = 1, lost = 1 });
            report.lines.Add(new BattleReportLine { nameKey = "zombie.walker", side = CombatSide.Zombie, initial = 500, lost = 500 });
            report.casualties.Add(new TroopStackData { troopId = "recruit_t1", count = 61 });
            report.injured.Add(new TroopStackData { troopId = "recruit_t1", count = 14 });
            report.rewards.Add(new ResourceAmount { type = ResourceType.Food, amount = 1500 });
            report.rewards.Add(new ResourceAmount { type = ResourceType.Steel, amount = 0 });
            report.rewards.Add(new ResourceAmount { type = ResourceType.Gold, amount = 40 });
            return report;
        }

        [Test]
        public void Summary_TakesOwnHeroesAndTroopLosses_AndIgnoresStructuresZombiesAndEmptyRewards()
        {
            BattleResultSummary s = BattleResultSummary.From(Report(true));
            Assert.IsTrue(s.victory);
            Assert.AreEqual(7, s.rounds);
            Assert.AreEqual(2, s.heroes.Count);
            Assert.AreEqual(1, s.heroes[0].lost, "first hero fell");
            Assert.AreEqual(0, s.heroes[1].lost, "second hero stands");
            Assert.AreEqual(2, s.troopLosses.Count);
            Assert.AreEqual(61, s.troopsLost);
            Assert.AreEqual(14, s.troopsInjured);
            Assert.AreEqual(2, s.rewards.Count, "the zero reward is not shown");
            Assert.AreEqual(120, s.heroExperience);
            Assert.AreEqual(0, s.HiddenTroopRows);
        }

        [Test]
        public void Summary_OfNothing_IsEmptyAndSafe()
        {
            BattleResultSummary s = BattleResultSummary.From(null);
            Assert.IsFalse(s.victory);
            Assert.AreEqual(0, s.heroes.Count + s.troopLosses.Count + s.rewards.Count);
        }

        [Test]
        public void Summary_CapsTheLossRows_AndCountsTheHiddenOnes()
        {
            BattleResultSummary s = BattleResultSummary.From(Report(false, heroes: 1, troopTypes: 12));
            Assert.AreEqual(12, s.troopLosses.Count);
            Assert.AreEqual(12 - (BattleResultSummary.MaxLossRows - 1), s.HiddenTroopRows);
        }

        [Test]
        public void Screen_IsAnOverlayAboveThePanels_WithAScaleInPanel()
        {
            var canvas = screen.GetComponent<Canvas>();
            Assert.AreEqual(BattleResultScreen.SortingOrder, canvas.sortingOrder);
            Assert.GreaterOrEqual(canvas.sortingOrder, 10);
            Assert.Greater(canvas.sortingOrder, 60, "above MilitaryPanel");
            Assert.AreEqual(0.3f, BattleResultScreen.ScaleInSeconds, 1e-6f);
            Assert.IsNotNull(screen.GetComponent<UIPanel>());
            Assert.IsNotNull(screen.GetComponent<CanvasGroup>());
        }

        [Test]
        public void Fill_ShowsVictoryHeader_RowsForHeroesAndTroops_AndRewardCountersStartAtZero()
        {
            screen.Fill(BattleResultSummary.From(Report(true)), () => { });

            Assert.AreEqual(Loc.T("combat.victory"), screen.TitleText);
            // 2 heroes + 2 troop types + the wounded line
            Assert.AreEqual(5, screen.LossList.childCount);
            Assert.AreEqual(3, screen.RewardList.childCount, "food, gold, hero experience");
            Assert.AreEqual(3, screen.PendingRewards.Count);
            Assert.IsTrue(screen.PendingRewards.All(p => p.counter.Shown == 0));
            Assert.IsTrue(screen.CanRepeat);
        }

        [Test]
        public void Fill_ShowsDefeatHeader_AndNoRepeatWhenThereIsNothingToRepeat()
        {
            screen.Fill(BattleResultSummary.From(Report(false)), null);
            Assert.AreEqual(Loc.T("combat.defeat"), screen.TitleText);
            Assert.IsFalse(screen.CanRepeat);
        }

        [Test]
        public void RevealRewards_RollsEveryRewardUpToItsExactAmount()
        {
            screen.Fill(BattleResultSummary.From(Report(true)), null);
            screen.RevealRewards();
            foreach ((AnimatedCounter counter, long amount) in screen.PendingRewards.ToList())
            {
                Assert.IsTrue(counter.IsAnimating);
                counter.Step(1f);
                Assert.AreEqual(amount, counter.Shown);
            }
        }

        [Test]
        public void Fill_Twice_ReplacesTheRows_ItDoesNotPileUp()
        {
            BattleResultSummary summary = BattleResultSummary.From(Report(true));
            screen.Fill(summary, null);
            int loss = screen.LossList.childCount, rewards = screen.RewardList.childCount;
            screen.Fill(summary, null);
            Assert.AreEqual(loss, screen.LossList.childCount);
            Assert.AreEqual(rewards, screen.RewardList.childCount);
            Assert.AreEqual(rewards, screen.PendingRewards.Count);
        }

        [Test]
        public void Fill_WithNoLossesAndNoRewards_SaysSoInsteadOfLeavingEmptyColumns()
        {
            screen.Fill(BattleResultSummary.From(new BattleReportData { victory = true }), null);
            Assert.AreEqual(1, screen.LossList.childCount);
            Assert.AreEqual(1, screen.RewardList.childCount);
        }

        [Test]
        public void GeneratedPrefab_IsLoadableFromResources_WithTheScreenComponentAndEverySerializedPart()
        {
            var prefab = Resources.Load<GameObject>(BattleResultScreen.ResourcePath);
            Assert.IsNotNull(prefab, "run Tools > DEADZONE > UI > Generate Battle Result Screen");
            var component = prefab.GetComponent<BattleResultScreen>();
            Assert.IsNotNull(component);
            Assert.AreEqual(BattleResultScreen.SortingOrder, prefab.GetComponent<Canvas>().sortingOrder);
            var so = new UnityEditor.SerializedObject(component);
            foreach (string field in new[] { "panel", "group", "window", "titleText", "subtitleText", "emblem", "emblemOuter", "emblemInner", "lossList", "rewardList", "lossHeader", "rewardHeader", "repeatButton", "closeButton" })
                Assert.IsNotNull(so.FindProperty(field).objectReferenceValue, field + " is not wired in the prefab");
        }

        [Test]
        public void LocalizationKeys_ExistInBothLanguages()
        {
            Language previous = Loc.Current;
            try
            {
                foreach (Language language in new[] { Language.Turkish, Language.English })
                {
                    Loc.SetLanguage(language);
                    foreach (string key in new[]
                    {
                        "ui.battleresult.losses", "ui.battleresult.rewards", "ui.battleresult.heroes", "ui.battleresult.hero.fallen",
                        "ui.battleresult.hero.alive", "ui.battleresult.troops", "ui.battleresult.injured", "ui.battleresult.nolosses",
                        "ui.battleresult.norewards", "ui.battleresult.more", "ui.battleresult.xp", "ui.battleresult.repeat", "ui.battleresult.close"
                    })
                    {
                        Assert.IsTrue(Loc.Has(key), key);
                        Assert.IsFalse(string.IsNullOrWhiteSpace(Loc.T(key)), language + " " + key);
                    }
                }
            }
            finally { Loc.SetLanguage(previous); }
        }
    }
}

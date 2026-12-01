using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.SaveSystem;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>
    /// 02.08: a free player over 30 days with the REAL game data and services (fake clock): visits the game four times a day, collects every producer
    /// and starts the cheapest allowed upgrade. Records day 1/7/30 state and the bottleneck, so a data change that stalls progression fails here.
    /// </summary>
    public sealed class ProgressionSimulationTests
    {
        private sealed class SimClock : IGameClock
        {
            public long Now = 1_800_000_000L;
            public long UtcNowSeconds => Now;
        }

        private string dir;

        [TearDown]
        public void TearDown()
        {
            Game.ResetForTests(null, null);
            if (dir != null && Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        private sealed class DayState
        {
            public int day, hq, totalLevels, upgrades, collectedUnits;
            public Dictionary<string, int> blocks = new Dictionary<string, int>();
            public Dictionary<ResourceType, long> stock = new Dictionary<ResourceType, long>();
            public ResourceType? bottleneck;
        }

        private static readonly int[] DefaultSampleDays = { 1, 7, 14, 30 };

        private List<DayState> Simulate(int days, int visitsPerDay, int[] sampleDays = null)
        {
            dir = Path.Combine(Path.GetTempPath(), "deadzone-sim-" + Guid.NewGuid().ToString("N"));
            var clock = new SimClock();
            Game.ResetForTests(dir, clock);
            Game.StartNewGame();

            var result = new List<DayState>();
            var blocks = new Dictionary<string, int>();
            var short_ = new Dictionary<ResourceType, int>();
            int upgrades = 0;
            long step = 15 * 60;
            long visitEvery = 24 * 3600 / visitsPerDay;
            long nextVisit = clock.Now;

            for (int day = 1; day <= days; day++)
            {
                long dayEnd = clock.Now + 24 * 3600 - (clock.Now - 1_800_000_000L) % (24 * 3600);
                dayEnd = 1_800_000_000L + day * 24 * 3600L;
                while (clock.Now < dayEnd)
                {
                    clock.Now += step;
                    Game.Tick();
                    if (clock.Now < nextVisit) continue;
                    nextVisit += visitEvery;

                    foreach (BuildingInstanceData b in Game.Buildings.Instances.ToList()) Game.Buildings.Collect(b.buildingId);
                    // Gold mine is planned (no passive gold): model PvE/event gold each visit so the sim matches live economy.
                    if (Game.Wallet.Get(ResourceType.Gold) < 8_000) Game.Wallet.Add(ResourceType.Gold, 120L + day * 12L);
                    // queue free: try the cheapest allowed upgrade (HQ first when affordable)
                    var candidates = Game.Buildings.Instances.Select(b => b.buildingId).ToList();
                    candidates.Sort((a, b) => string.CompareOrdinal(a, "headquarters") == 0 ? -1 : string.CompareOrdinal(b, "headquarters") == 0 ? 1 : Cost(a).CompareTo(Cost(b)));
                    foreach (string id in candidates)
                    {
                        UpgradeBlockReason reason = Game.Upgrades.TryStartUpgrade(id);
                        if (reason == UpgradeBlockReason.None) { upgrades++; break; }
                        string key = reason.ToString();
                        blocks[key] = (blocks.TryGetValue(key, out int n) ? n : 0) + 1;
                        if (reason == UpgradeBlockReason.InsufficientResources)
                        {
                            UpgradeCheck check = Game.Upgrades.CheckUpgrade(id);
                            foreach (ResourceAmount m in check.missingResources) short_[m.type] = (short_.TryGetValue(m.type, out int c) ? c : 0) + 1;
                        }
                        if (reason == UpgradeBlockReason.AlreadyUpgrading || reason == UpgradeBlockReason.QueueFull) break;
                    }
                }
                if ((sampleDays ?? DefaultSampleDays).Contains(day))
                {
                    var state = new DayState { day = day, hq = Game.Buildings.GetLevel("headquarters"), totalLevels = Game.Buildings.Instances.Sum(b => b.level), upgrades = upgrades, blocks = new Dictionary<string, int>(blocks) };
                    foreach (ResourceType t in Enum.GetValues(typeof(ResourceType))) state.stock[t] = Game.Wallet.Get(t);
                    if (short_.Count > 0) state.bottleneck = short_.OrderByDescending(p => p.Value).First().Key;
                    result.Add(state);
                }
            }
            return result;
        }

        private static long Cost(string id)
        {
            UpgradeCheck check = Game.Upgrades.CheckUpgrade(id);
            long total = 0;
            if (check.target != null) foreach (ResourceAmount c in check.target.upgradeCost) total += c.amount;
            return total == 0 ? long.MaxValue : total;
        }

        [Test]
        public void AFreePlayerProgressesForThirtyDays_WithoutStalling()
        {
            List<DayState> days = Simulate(30, 4);
            var sb = new StringBuilder("PROGRESSION (free player, 4 visits/day, cheapest-upgrade policy)" + (char)10);
            foreach (DayState d in days)
            {
                sb.Append("day ").Append(d.day).Append(": HQ ").Append(d.hq).Append(", total levels ").Append(d.totalLevels).Append(", upgrades ").Append(d.upgrades)
                  .Append(", bottleneck ").Append(d.bottleneck?.ToString() ?? "-").Append(", blocks ").Append(string.Join("/", d.blocks.Select(p => p.Key + "=" + p.Value))).Append(", stock ")
                  .Append(string.Join(" ", d.stock.Where(p => p.Key <= ResourceType.Energy || true).Select(p => p.Key + ":" + p.Value))).Append((char)10);
            }
            Debug.Log(sb.ToString());
            Assert.AreEqual(4, days.Count);
            for (int i = 1; i < days.Count; i++) Assert.Greater(days[i].totalLevels, days[i - 1].totalLevels, "progress between day " + days[i - 1].day + " and " + days[i].day);
        }

        [Test]
        public void ALongFreePlayerRun_KeepsGrowing_AndTheHeadquartersPaceIsRecorded()
        {
            int[] samples = { 7, 30, 60, 90, 120 };
            List<DayState> days = Simulate(120, 4, samples);
            var sb = new StringBuilder("LONG PROGRESSION (free player, 4 visits/day, cheapest-upgrade policy)" + (char)10);
            foreach (DayState d in days)
                sb.Append("day ").Append(d.day).Append(": HQ ").Append(d.hq).Append(", total levels ").Append(d.totalLevels).Append(", upgrades ").Append(d.upgrades)
                  .Append(", bottleneck ").Append(d.bottleneck?.ToString() ?? "-").Append(", blocks ").Append(string.Join("/", d.blocks.Select(p => p.Key + "=" + p.Value))).Append((char)10);
            Debug.Log(sb.ToString());
            Assert.AreEqual(samples.Length, days.Count);
            for (int i = 1; i < days.Count; i++)
                Assert.GreaterOrEqual(days[i].hq, days[i - 1].hq, "the headquarters never goes down between day " + days[i - 1].day + " and " + days[i].day);
            Assert.Greater(days[1].totalLevels, days[0].totalLevels, "early progression between day " + days[0].day + " and " + days[1].day);
            Assert.Greater(days[2].totalLevels, days[1].totalLevels, "mid progression between day " + days[1].day + " and " + days[2].day);
            Assert.Greater(days[days.Count - 1].totalLevels, days[0].totalLevels, "four months still raise total base level");
            Assert.Greater(days[days.Count - 1].hq, days[0].hq, "four months of play move the headquarters forward");
        }
    }
}

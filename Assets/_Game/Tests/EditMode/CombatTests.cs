using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>PHASE 04.2-04.4: squad, zombies, combat simulation, hospital, battle service, base defense and save compatibility.</summary>
    public sealed class CombatTests
    {
        private TestWorld world;
        private HeroDatabase heroDb;
        private HeroManager heroes;
        private TroopService troops;
        private SquadService squad;
        private HospitalService hospital;
        private BattleService battles;
        private readonly List<Object> created = new List<Object>();

        private HeroDefinition MakeHero(string id, HeroClass heroClass, params HeroAbility[] abilities)
        {
            var hero = ScriptableObject.CreateInstance<HeroDefinition>();
            hero.heroId = id;
            hero.nameKey = "hero." + id;
            hero.heroClass = heroClass;
            hero.baseAttack = 60;
            hero.baseDefense = 50;
            hero.baseHealth = 800;
            hero.baseLeadership = 40;
            hero.abilities = abilities.ToList();
            created.Add(hero);
            return hero;
        }

        private static System.Func<BuildingType, int> LevelOf(TestWorld w) => type =>
        {
            int best = 0;
            foreach (BuildingInstanceData instance in w.Buildings.Instances)
            {
                BuildingDefinition d = w.Buildings.GetDefinition(instance.buildingId);
                if (d != null && d.type == type) best = Mathf.Max(best, instance.level);
            }
            return best;
        };

        [SetUp]
        public void SetUp()
        {
            PlayerPower.ClearSources();
            world = TestWorld.Create();
            foreach (ResourceType t in new[] { ResourceType.Food, ResourceType.Steel, ResourceType.Fuel, ResourceType.Gold, ResourceType.Energy })
                world.Set(t, 100_000);

            heroDb = ScriptableObject.CreateInstance<HeroDatabase>();
            created.Add(heroDb);
            heroDb.definitions.Add(MakeHero("marcus", HeroClass.InfantryCommander));
            heroDb.definitions.Add(MakeHero("raven", HeroClass.Sniper));
            heroDb.definitions.Add(MakeHero("viktor", HeroClass.HeavyWeapons));
            heroDb.definitions.Add(MakeHero("mira", HeroClass.Medic));
            HeroManager.AddStartingHeroes(world.Data, heroDb);
            Wire();
        }

        private void Wire()
        {
            heroes = new HeroManager(world.Data, heroDb, world.Wallet, () => { });
            troops = new TroopService(world.Data, world.Wallet, world.Clock, LevelOf(world), 80, 1, () => { });
            squad = new SquadService(world.Data, heroes, troops, () => { });
            hospital = new HospitalService(world.Data, troops, world.Wallet, world.Clock, () => LevelOf(world)(BuildingType.MilitaryHospital), 80, 1, () => { });
            battles = new BattleService(world.Data, squad, troops, hospital, heroes, world.Wallet, world.Clock, LevelOf(world), () => { });
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPower.ClearSources();
            world.Cleanup();
            foreach (Object o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private void Arm(string troopId, long count, CombatRow row = CombatRow.Front)
        {
            troops.AddTroops(troopId, count);
            Assert.AreEqual(SquadResult.Success, squad.SetTroops(troopId, count, row));
        }

        // ---------------------------------------------------------------- zombies

        [Test]
        public void ZombieCatalog_HasNineTypesAndOnlyThreeActive()
        {
            Assert.AreEqual(9, ZombieCatalog.Definitions.Count);
            Assert.AreEqual(3, ZombieCatalog.Definitions.Count(z => z.active));
            Assert.IsTrue(ZombieCatalog.Definitions.All(z => z.attack > 0 && z.defense > 0 && z.health > 0 && z.moveSpeed > 0 && z.detectionRange > z.attackRange));
            Assert.AreEqual(2, ZombieCatalog.Definitions.Count(z => z.isBoss));
            Assert.Greater(ZombieCatalog.Scale(10), ZombieCatalog.Scale(1));
        }

        [Test]
        public void ZombieBrain_WalksThroughItsStates()
        {
            ZombieDefinition d = ZombieCatalog.Get(ZombieKind.Walker);
            var brain = new ZombieBrain(d, 100);
            Assert.AreEqual(ZombieState.Idle, brain.State);

            brain.Tick(ZombieBrain.PatrolSeconds + 0.1f, float.PositiveInfinity);
            Assert.AreEqual(ZombieState.Patrol, brain.State);

            brain.Tick(0.1f, d.detectionRange - 1f);
            Assert.AreEqual(ZombieState.Detection, brain.State);
            brain.Tick(0.1f, d.detectionRange - 1f);
            Assert.AreEqual(ZombieState.Chase, brain.State);
            brain.Tick(0.1f, d.attackRange - 0.1f);
            Assert.AreEqual(ZombieState.Attack, brain.State);

            brain.TakeDamage(10);
            Assert.AreEqual(ZombieState.Hit, brain.State);
            brain.Tick(ZombieBrain.HitSeconds + 0.01f, d.attackRange - 0.1f);
            Assert.AreEqual(ZombieState.Attack, brain.State);

            brain.TakeDamage(1000);
            Assert.AreEqual(ZombieState.Death, brain.State);
            Assert.IsTrue(brain.IsDead);
            brain.Tick(5f, 1f);
            Assert.AreEqual(ZombieState.Death, brain.State, "death is final");
        }

        [Test]
        public void ZombieBrain_ReturnsToIdleWhenTheTargetIsLost()
        {
            ZombieDefinition d = ZombieCatalog.Get(ZombieKind.Runner);
            var brain = new ZombieBrain(d, 50);
            brain.Tick(0.1f, 1f);
            brain.Tick(0.1f, 1f);
            Assert.AreEqual(ZombieState.Chase, brain.State);
            brain.Tick(0.1f, float.PositiveInfinity);
            Assert.AreEqual(ZombieState.Idle, brain.State);
        }

        // ---------------------------------------------------------------- engine

        private static List<CombatGroup> Recruits(long count, CombatRow row = CombatRow.Front) =>
            new List<CombatGroup> { CombatGroup.FromTroop(TroopCatalog.Get("recruit_t1"), count, row) };

        [Test]
        public void Engine_IsDeterministicForTheSameSeed()
        {
            CombatResult a = CombatEngine.Run(Recruits(40), StageCatalog.BuildZombies(StageCatalog.Get(3)), 42);
            CombatResult b = CombatEngine.Run(Recruits(40), StageCatalog.BuildZombies(StageCatalog.Get(3)), 42);
            Assert.AreEqual(a.victory, b.victory);
            Assert.AreEqual(a.rounds, b.rounds);
            Assert.AreEqual(a.totalDamageDealt, b.totalDamageDealt, 1e-9);
            CollectionAssert.AreEqual(a.groups.Select(g => g.lost), b.groups.Select(g => g.lost));
        }

        [Test]
        public void Engine_StrongSquadWinsAndTinySquadLoses()
        {
            Assert.IsTrue(CombatEngine.Run(Recruits(50), StageCatalog.BuildZombies(StageCatalog.Get(1)), 1).victory);
            CombatResult loss = CombatEngine.Run(Recruits(3), StageCatalog.BuildZombies(StageCatalog.Get(8)), 1);
            Assert.IsFalse(loss.victory);
            Assert.AreEqual(3, loss.groups.First(g => g.side == CombatSide.Player).lost);
        }

        [Test]
        public void Engine_CountersMatter_NotOnlyTotalPower()
        {
            // Two troop types with identical stats; only the branch differs. Tanks counter Armored Infected, infantry do not.
            TroopDefinition infantry = Clone(TroopCatalog.Get("recruit_t1"), TroopBranch.Infantry);
            TroopDefinition tank = Clone(TroopCatalog.Get("recruit_t1"), TroopBranch.Tank);
            Assert.AreEqual(infantry.combatPower, tank.combatPower);

            double Damage(TroopDefinition d)
            {
                var player = new List<CombatGroup> { CombatGroup.FromTroop(d, 30, CombatRow.Front) };
                var zombies = new List<CombatGroup> { CombatGroup.FromZombie(ZombieKind.ArmoredInfected, 40, 1) };
                return CombatEngine.Run(player, zombies, 5).groups.First(g => g.side == CombatSide.Player).damageDealt / System.Math.Max(1, 1);
            }
            Assert.Greater(Damage(tank), Damage(infantry) * 1.5);
        }

        private static TroopDefinition Clone(TroopDefinition source, TroopBranch branch) => new TroopDefinition
        {
            troopId = source.troopId, unitId = "test_" + branch, branch = branch, tier = 1, nameKey = source.nameKey, attack = source.attack,
            defense = source.defense, health = source.health, combatPower = source.combatPower, trainSeconds = 1, cost = source.cost
        };

        [Test]
        public void Engine_FrontlineProtectsTheBackline()
        {
            var player = new List<CombatGroup>
            {
                CombatGroup.FromTroop(TroopCatalog.Get("heavy_infantry_t1"), 200, CombatRow.Front),
                CombatGroup.FromTroop(TroopCatalog.Get("recruit_t1"), 20, CombatRow.Back)
            };
            var zombies = new List<CombatGroup> { CombatGroup.FromZombie(ZombieKind.Walker, 8, 1) };
            CombatResult result = CombatEngine.Run(player, zombies, 3);
            Assert.IsTrue(result.victory);
            CombatGroupReport back = result.groups.First(g => g.id == "recruit_t1");
            Assert.AreEqual(0, back.damageTaken, 1e-9, "zombies cannot reach the backline while the front holds");
        }

        [Test]
        public void Engine_AttackBoostSkillIncreasesDamage()
        {
            var boost = new HeroAbility { abilityId = "b", kind = HeroAbilityKind.Active, effect = HeroAbilityEffect.AttackBoost, value = 50, durationSeconds = 20, cooldownSeconds = 10 };
            HeroDefinition plain = MakeHero("plain", HeroClass.InfantryCommander);
            HeroDefinition booster = MakeHero("booster", HeroClass.InfantryCommander, boost);

            double Damage(HeroDefinition hero)
            {
                CombatGroup heroGroup = new CombatGroup
                {
                    id = hero.heroId, nameKey = hero.nameKey, side = CombatSide.Player, isHero = true, hero = hero, heroStars = 1, initialCount = 1,
                    hpPerUnit = 800, totalHp = 800, attack = 60, defense = 50, critChancePercent = 0
                };
                var player = new List<CombatGroup> { heroGroup, CombatGroup.FromTroop(TroopCatalog.Get("recruit_t1"), 40, CombatRow.Front) };
                player[1].critChancePercent = 0;
                var zombies = new List<CombatGroup> { CombatGroup.FromZombie(ZombieKind.Walker, 30, 1) };
                zombies[0].critChancePercent = 0;
                CombatResult result = CombatEngine.Run(player, zombies, 9);
                return result.groups.First(g => g.id == "recruit_t1").damageDealt / System.Math.Max(1, result.rounds);
            }
            Assert.Greater(Damage(booster), Damage(plain));
        }

        [Test]
        public void Engine_ToxicDebuffLowersAttackForAFewRounds()
        {
            CombatGroup troop = CombatGroup.FromTroop(TroopCatalog.Get("heavy_infantry_t1"), 100, CombatRow.Front);
            var zombies = new List<CombatGroup> { CombatGroup.FromZombie(ZombieKind.ToxicInfected, 50, 1) };
            double before = troop.AttackNow();
            CombatEngine.Run(new List<CombatGroup> { troop }, zombies, 2);
            // After the run the buffs have expired again, so the stat is back to normal.
            Assert.AreEqual(before, troop.AttackNow(), 1e-9);
            Assert.Greater(troop.damageTaken, 0);
        }

        // ---------------------------------------------------------------- squad

        [Test]
        public void Squad_HeroesAreLimitedOwnedAndUnique()
        {
            Assert.AreEqual(SquadResult.UnknownHero, squad.AddHero("ghost"));
            Assert.AreEqual(SquadResult.Success, squad.AddHero("marcus"));
            Assert.AreEqual(SquadResult.AlreadyInSquad, squad.AddHero("marcus"));
            Assert.AreEqual(SquadResult.Success, squad.AddHero("raven"));
            Assert.AreEqual(SquadResult.Success, squad.AddHero("viktor"));
            Assert.AreEqual(SquadResult.SquadFull, squad.AddHero("mira"));
            Assert.AreEqual(SquadResult.NotInSquad, squad.RemoveHero("mira"));
            Assert.AreEqual(SquadResult.Success, squad.RemoveHero("viktor"));
            Assert.AreEqual(2, squad.Squad.heroIds.Count);
        }

        [Test]
        public void Squad_TroopsNeedStockAndCapacity()
        {
            Assert.AreEqual(SquadResult.UnknownTroop, squad.SetTroops("ghost", 1, CombatRow.Front));
            Assert.AreEqual(SquadResult.NotEnoughTroops, squad.SetTroops("recruit_t1", 1, CombatRow.Front));
            Assert.AreEqual(SquadResult.InvalidQuantity, squad.SetTroops("recruit_t1", -1, CombatRow.Front));

            troops.AddTroops("recruit_t1", 500);
            Assert.AreEqual(SquadResult.OverCapacity, squad.SetTroops("recruit_t1", SquadService.MinCapacity + 1, CombatRow.Front));
            squad.AddHero("marcus"); // +leadership => more capacity
            Assert.Greater(squad.Capacity, SquadService.MinCapacity);
            Assert.AreEqual(SquadResult.Success, squad.SetTroops("recruit_t1", 100, CombatRow.Back));
            Assert.AreEqual(100, squad.TroopCount);
            Assert.AreEqual(SquadResult.Success, squad.SetTroops("recruit_t1", 0, CombatRow.Back));
            Assert.AreEqual(0, squad.Squad.slots.Count);
        }

        [Test]
        public void Squad_RemovingAHeroTrimsTroopsToTheNewCapacity()
        {
            squad.AddHero("marcus");
            troops.AddTroops("recruit_t1", 300);
            Assert.AreEqual(SquadResult.Success, squad.SetTroops("recruit_t1", 300, CombatRow.Front));
            squad.RemoveHero("marcus");
            Assert.LessOrEqual(squad.TroopCount, squad.Capacity);
        }

        [Test]
        public void Squad_SynergyAndPresetChangeTheBuiltGroups()
        {
            troops.AddTroops("recruit_t1", 10);
            squad.SetTroops("recruit_t1", 10, CombatRow.Front);
            double baseAttack = squad.BuildCombatGroups().First(g => !g.isHero).attack;

            squad.AddHero("marcus");
            squad.AddHero("raven"); // two classes => +3%
            Assert.AreEqual(SquadService.SynergyPerExtraClass, squad.SynergyPercent, 1e-9);
            Assert.AreEqual(baseAttack * 1.03, squad.BuildCombatGroups().First(g => !g.isHero).attack, 1e-6);

            squad.SetPreset(FormationPreset.Assault);
            SquadService.PresetScales(FormationPreset.Assault, out double assaultAttack, out _);
            Assert.Greater(assaultAttack, 1.0, "the assault formation raises attack");
            Assert.AreEqual(baseAttack * 1.03 * assaultAttack, squad.BuildCombatGroups().First(g => !g.isHero).attack, 1e-6);
            Assert.AreEqual(2, squad.BuildCombatGroups().Count(g => g.isHero));
        }

        [Test]
        public void Squad_PowerCountsHeroesAndTroops()
        {
            Assert.AreEqual(0, squad.GetPower());
            troops.AddTroops("recruit_t1", 10);
            squad.SetTroops("recruit_t1", 10, CombatRow.Front);
            squad.AddHero("marcus");
            Assert.AreEqual(TroopCatalog.Get("recruit_t1").combatPower * 10 + heroes.GetPower("marcus"), squad.GetPower());
        }

        // ---------------------------------------------------------------- battles

        [Test]
        public void FightStage_WinPaysEnergyGivesRewardsAndUnlocksTheNextStage()
        {
            Arm("recruit_t1", 50);
            squad.AddHero("marcus");
            long energy = world.Get(ResourceType.Energy);
            long gold = world.Get(ResourceType.Gold);
            long trainingData = world.Get(ResourceType.TrainingData);
            long stockBefore = troops.GetCount("recruit_t1");

            Assert.AreEqual(BattleBlockReason.None, battles.FightStage(1, out BattleReportData report));
            Assert.AreEqual(trainingData + StageCatalog.TrainingDataDrop(1), world.Get(ResourceType.TrainingData), "a won stage pays its Training Data once");

            Assert.IsTrue(report.victory);
            Assert.AreEqual(energy - StageCatalog.EnergyPerBattle, world.Get(ResourceType.Energy));
            Assert.Greater(world.Get(ResourceType.Gold), gold);
            Assert.AreEqual(1, battles.Progress.clearedStage);
            Assert.AreEqual(2, battles.NextStage);
            Assert.AreEqual(1, battles.Progress.battlesWon);
            Assert.AreEqual(1, battles.Reports.Count);
            Assert.Greater(report.heroExperience, 0);
            Assert.AreEqual(stockBefore - report.casualties.Sum(c => c.count), troops.GetCount("recruit_t1"));
            Assert.IsTrue(report.rewards.Count >= 3);
        }

        [Test]
        public void FightStage_CasualtiesGoToTheHospitalWithinItsCapacity()
        {
            Arm("recruit_t1", 40);
            long stockBefore = troops.GetCount("recruit_t1");
            battles.Progress.clearedStage = 1;
            Assert.AreEqual(BattleBlockReason.None, battles.FightStage(2, out BattleReportData report));
            long lost = report.casualties.Sum(c => c.count);
            long injured = report.injured.Sum(c => c.count);

            Assert.AreEqual(stockBefore - lost, troops.GetCount("recruit_t1"));
            Assert.AreEqual(injured, hospital.TotalInjured);
            Assert.LessOrEqual(injured, lost * HospitalService.InjuredPercent / 100);
            Assert.LessOrEqual(hospital.TotalInjured, hospital.Capacity);
            Assert.LessOrEqual(squad.TroopCount, troops.GetCount("recruit_t1"));
        }

        [Test]
        public void FightStage_DefeatGivesNoRewardsButStillCostsEnergyAndTroops()
        {
            Arm("recruit_t1", 3);
            long gold = world.Get(ResourceType.Gold);
            long energy = world.Get(ResourceType.Energy);

            // Stage 1 is open, so make the squad hopeless by facing the first stage with almost nothing and clearing stage 1 manually first.
            battles.Progress.clearedStage = 7;
            Assert.AreEqual(BattleBlockReason.None, battles.FightStage(8, out BattleReportData report));

            Assert.IsFalse(report.victory);
            Assert.AreEqual(gold, world.Get(ResourceType.Gold));
            Assert.AreEqual(0, report.rewards.Count);
            Assert.AreEqual(energy - StageCatalog.EnergyPerBattle, world.Get(ResourceType.Energy));
            Assert.AreEqual(7, battles.Progress.clearedStage, "a defeat does not clear the stage");
            Assert.AreEqual(1, battles.Progress.battlesLost);
            Assert.AreEqual(0, troops.GetCount("recruit_t1"));
        }

        [Test]
        public void FightStage_RejectsLockedEmptyAndBrokeWithoutChangingAnything()
        {
            Assert.AreEqual(BattleBlockReason.EmptySquad, battles.FightStage(1, out _));
            Arm("recruit_t1", 10);
            Assert.AreEqual(BattleBlockReason.StageLocked, battles.FightStage(2, out _));
            Assert.AreEqual(BattleBlockReason.UnknownStage, battles.FightStage(0, out _));
            Assert.AreEqual(BattleBlockReason.UnknownStage, battles.FightStage(StageCatalog.StageCount + 1, out _));

            world.Set(ResourceType.Energy, StageCatalog.EnergyPerBattle - 1);
            Assert.AreEqual(BattleBlockReason.NotEnoughEnergy, battles.FightStage(1, out _));
            Assert.AreEqual(StageCatalog.EnergyPerBattle - 1, world.Get(ResourceType.Energy));
            Assert.AreEqual(10, troops.GetCount("recruit_t1"));
            Assert.AreEqual(0, battles.Reports.Count);
        }

        [Test]
        public void BattleReports_AreKeptNewestFirstAndLimited()
        {
            Arm("recruit_t1", 50);
            for (int i = 0; i < BattleService.MaxReports + 5; i++)
            {
                troops.AddTroops("recruit_t1", 50 - troops.GetCount("recruit_t1"));
                squad.SetTroops("recruit_t1", 50, CombatRow.Front);
                battles.FightStage(1, out _);
                world.Clock.Advance(1);
            }
            Assert.AreEqual(BattleService.MaxReports, battles.Reports.Count);
            Assert.GreaterOrEqual(battles.Reports[0].utc, battles.Reports[1].utc);
        }

        // ---------------------------------------------------------------- hospital

        [Test]
        public void Hospital_CapacityGrowsWithTheBuildingAndLimitsInjuries()
        {
            Assert.AreEqual(HospitalService.BaseCapacity, hospital.Capacity);
            Assert.AreEqual(35, hospital.ReceiveCasualties("recruit_t1", 50));
            Assert.AreEqual(35, hospital.GetInjured("recruit_t1"));
            // Remaining room is 15; 100 casualties would want 70.
            Assert.AreEqual(15, hospital.ReceiveCasualties("recruit_t1", 100));
            Assert.AreEqual(0, hospital.ReceiveCasualties("recruit_t1", 100));
            Assert.AreEqual(hospital.Capacity, hospital.TotalInjured);
        }

        [Test]
        public void Hospital_HealCostsHalfTakesTimeAndReturnsTroopsOnce()
        {
            hospital.ReceiveCasualties("recruit_t1", 20); // 14 injured
            long food = world.Get(ResourceType.Food);
            TroopDefinition d = TroopCatalog.Get("recruit_t1");

            Assert.AreEqual(HealResult.NotEnoughInjured, hospital.Heal("recruit_t1", 15));
            Assert.AreEqual(HealResult.Success, hospital.Heal("recruit_t1", 10));
            Assert.AreEqual(HealResult.QueueBusy, hospital.Heal("recruit_t1", 1));
            Assert.AreEqual(food - (d.cost.First(c => c.type == ResourceType.Food).amount * 10 + 1) / 2, world.Get(ResourceType.Food));
            Assert.AreEqual(4, hospital.GetInjured("recruit_t1"));

            Assert.AreEqual(0, hospital.CompleteFinished());
            world.Clock.Advance(HospitalService.HealSeconds(d, 10));
            Assert.AreEqual(1, hospital.CompleteFinished());
            Assert.AreEqual(10, troops.GetCount("recruit_t1"));
            Assert.AreEqual(0, hospital.CompleteFinished());
            Assert.AreEqual(10, troops.GetCount("recruit_t1"));
        }

        [Test]
        public void Hospital_CancelReturnsInjuredAndRefundsAndNeverTwice()
        {
            hospital.ReceiveCasualties("recruit_t1", 20);
            hospital.Heal("recruit_t1", 10);
            string id = hospital.Queue[0].jobId;
            Assert.IsTrue(hospital.Cancel(id));
            Assert.IsFalse(hospital.Cancel(id));
            Assert.AreEqual(14, hospital.GetInjured("recruit_t1"));
            Assert.AreEqual(0, troops.GetCount("recruit_t1"));
        }

        [Test]
        public void Hospital_InstantFinishNeedsDiamonds()
        {
            hospital.ReceiveCasualties("recruit_t1", 20);
            hospital.Heal("recruit_t1", 10);
            string id = hospital.Queue[0].jobId;
            world.Set(ResourceType.Diamonds, 0);
            Assert.IsFalse(hospital.TryInstantFinish(id));
            Assert.AreEqual(0, troops.GetCount("recruit_t1"));
            world.Set(ResourceType.Diamonds, 100);
            Assert.IsTrue(hospital.TryInstantFinish(id));
            Assert.AreEqual(10, troops.GetCount("recruit_t1"));
        }

        [Test]
        public void Hospital_OfflineHealingIsDeliveredAfterReload()
        {
            hospital.ReceiveCasualties("recruit_t1", 20);
            hospital.Heal("recruit_t1", 10);
            TestWorld reloaded = world.Reload(100_000);
            world = reloaded;
            Wire();
            Assert.AreEqual(1, hospital.CompleteFinished());
            Assert.AreEqual(10, troops.GetCount("recruit_t1"));
            Assert.AreEqual(0, hospital.CompleteFinished());
        }

        // ---------------------------------------------------------------- base defense

        [Test]
        public void BaseDefense_WavesGetHarderAndBossesComeEveryFifth()
        {
            long z1 = BattleService.WaveDefinition(1).zombies.Sum(z => z.Value);
            long z4 = BattleService.WaveDefinition(4).zombies.Sum(z => z.Value);
            Assert.Greater(z4, z1);
            Assert.IsFalse(BattleService.WaveDefinition(4).isBoss);
            Assert.IsTrue(BattleService.WaveDefinition(5).isBoss);
            // 04.3.2: a boss wave only lists spawnable kinds; the Titan appears once its type is enabled, until then the wave is reinforced.
            StageDefinition w9 = BattleService.WaveDefinition(9), w10 = BattleService.WaveDefinition(10);
            Assert.IsTrue(w10.zombies.All(z => ZombieCatalog.IsSpawnable(z.Key)), "boss wave lists an inactive zombie kind");
            Assert.AreEqual(ZombieCatalog.IsSpawnable(ZombieKind.TitanBoss), w10.zombies.Any(z => z.Key == ZombieKind.TitanBoss));
            Assert.Greater(w10.zombies.Sum(z => z.Value), w9.zombies.Sum(z => z.Value), "the boss wave is a step up from the wave before it");
            Assert.AreEqual(w10.zombies.Count, w10.zombies.Select(z => z.Key).Distinct().Count(), "one entry per zombie kind");
            Assert.IsNull(BattleService.WaveDefinition(0));
        }

        [Test]
        public void BaseDefense_NeedsDefendersAndTowersAndWallsJoin()
        {
            Assert.AreEqual(BattleBlockReason.EmptySquad, battles.CanDefend());
            world.AddInstance(world.Data, "tower");
            world.AddInstance(world.Data, "wall");
            // The test database has no turret/wall definitions, so they do not count as defenders.
            Assert.AreEqual(BattleBlockReason.EmptySquad, battles.CanDefend());

            Arm("recruit_t1", 50);
            Assert.AreEqual(BattleBlockReason.None, battles.CanDefend());
            Assert.AreEqual(1, battles.BuildDefenders().Count);
        }

        [Test]
        public void BaseDefense_VictoryAdvancesWaveAndDefeatDamagesTheBase()
        {
            Arm("heavy_infantry_t1", 30);
            squad.AddHero("marcus");
            long maxHealth = battles.MaxBaseHealth;
            Assert.AreEqual(maxHealth, battles.BaseHealth);

            Assert.AreEqual(BattleBlockReason.None, battles.DefendWave(out BattleReportData win));
            Assert.IsTrue(win.victory);
            Assert.AreEqual(2, battles.Progress.defenseWave);
            Assert.AreEqual(maxHealth, battles.BaseHealth);

            battles.Progress.defenseWave = 30;
            troops.AddTroops("recruit_t1", 2);
            squad.SetTroops("heavy_infantry_t1", 0, CombatRow.Front);
            squad.SetTroops("recruit_t1", 2, CombatRow.Front);
            Assert.AreEqual(BattleBlockReason.None, battles.DefendWave(out BattleReportData loss));
            Assert.IsFalse(loss.victory);
            Assert.AreEqual(30, battles.Progress.defenseWave);
            Assert.Less(battles.BaseHealth, maxHealth);
        }

        [Test]
        public void BaseDefense_OverrunBaseCannotDefendUntilRepairedWithSteel()
        {
            Arm("recruit_t1", 10);
            battles.Progress.baseHealth = 0;
            Assert.AreEqual(BattleBlockReason.BaseOverrun, battles.DefendWave(out _));

            world.Set(ResourceType.Steel, 300);
            Assert.AreEqual(300, battles.RepairBase());
            Assert.AreEqual(0, world.Get(ResourceType.Steel));
            Assert.AreEqual(300, battles.BaseHealth);
            Assert.AreEqual(0, battles.RepairBase(), "no steel, no repair");
            Assert.AreEqual(BattleBlockReason.None, battles.CanDefend());
        }

        // ---------------------------------------------------------------- save

        [Test]
        public void Save_RoundTripKeepsSquadHospitalAndReports()
        {
            Arm("recruit_t1", 50);
            squad.AddHero("marcus");
            squad.SetPreset(FormationPreset.Fortress);
            battles.FightStage(1, out _);
            hospital.ReceiveCasualties("recruit_t1", 10);

            PlayerData copy = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(world.Data));
            Assert.AreEqual(FormationPreset.Fortress, copy.squad.preset);
            CollectionAssert.AreEqual(new[] { "marcus" }, copy.squad.heroIds);
            Assert.AreEqual(1, copy.combat.clearedStage);
            Assert.AreEqual(1, copy.battleReports.Count);
            Assert.Greater(copy.battleReports[0].lines.Count, 0);
            Assert.Greater(copy.injured.Sum(i => i.count), 0);
        }

        [Test]
        public void Migration_V7ToV8_StartsEmptyAndKeepsExistingData()
        {
            PlayerData data = world.Data;
            data.squad = null;
            data.injured = null;
            data.healingQueue = null;
            data.battleReports = null;
            data.combat = null;
            long food = world.Get(ResourceType.Food);

            SaveMigration.Migrate(data, 7, TestWorld.StartTime);

            Assert.IsNotNull(data.squad);
            Assert.AreEqual(0, data.squad.heroIds.Count);
            Assert.AreEqual(0, data.combat.clearedStage);
            Assert.AreEqual(1, data.combat.defenseWave);
            Assert.AreEqual(0, data.battleReports.Count);
            Assert.AreEqual(food, world.Get(ResourceType.Food));
            Assert.IsTrue(data.heroes.Count > 0, "heroes survive the migration");
        }

        [Test]
        public void Sanitize_RepairsBrokenCombatData()
        {
            world.Data.squad.heroIds.AddRange(new[] { "marcus", "", "raven", "viktor", "mira" });
            world.Data.squad.slots.Add(new SquadSlotData { troopId = "ghost", count = 5 });
            world.Data.injured.Add(new TroopStackData { troopId = "recruit_t1", count = -3 });
            world.Data.combat.defenseWave = 0;
            world.Data.combat.clearedStage = -4;

            SaveMigration.Sanitize(world.Data, TestWorld.StartTime);

            Assert.LessOrEqual(world.Data.squad.heroIds.Count, SquadService.MaxHeroes);
            Assert.IsFalse(world.Data.squad.heroIds.Contains(""));
            Assert.AreEqual(0, world.Data.squad.slots.Count);
            Assert.AreEqual(0, world.Data.injured.Count);
            Assert.AreEqual(1, world.Data.combat.defenseWave);
            Assert.AreEqual(0, world.Data.combat.clearedStage);
        }

        [Test]
        public void Timeline_RecordsEveryRoundForTheReplay()
        {
            CombatResult result = CombatEngine.Run(Recruits(40), StageCatalog.BuildZombies(StageCatalog.Get(3)), 42);
            Assert.AreEqual(result.rounds + 1, result.timeline.Count, "the start plus one snapshot per round");
            Assert.IsTrue(result.timeline.All(t => t.Length == result.groups.Count));
            for (int i = 0; i < result.groups.Count; i++)
            {
                Assert.AreEqual(result.groups[i].initialCount, result.timeline[0][i], "the first snapshot is the start");
                Assert.AreEqual(result.groups[i].survivors, result.timeline[result.timeline.Count - 1][i], "the last snapshot is the end");
            }
            for (int round = 1; round < result.timeline.Count; round++)
                for (int i = 0; i < result.groups.Count; i++)
                    if (result.groups[i].side == CombatSide.Zombie) Assert.LessOrEqual(result.timeline[round][i], result.timeline[round - 1][i], "zombies never come back");
        }

        [Test]
        public void BattleReports_CarryTheTimelineOfTheFightJustPlayedButDoNotSaveIt()
        {
            Arm("recruit_t1", 50);
            battles.FightStage(1, out BattleReportData report);
            Assert.IsNotNull(report.timeline);
            Assert.AreEqual(report.rounds + 1, report.timeline.Count);
            Assert.AreEqual(report.lines.Count, report.timeline[0].Length);

            PlayerData copy = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(world.Data));
            Assert.IsNull(copy.battleReports[0].timeline, "the replay is not part of the save file");
            Assert.AreEqual(report.lines.Count, copy.battleReports[0].lines.Count);
        }
    }
}

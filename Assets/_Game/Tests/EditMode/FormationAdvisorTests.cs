using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Heroes;
using Deadzone.Troops;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>04.2.2 position feedback: the formation hints follow the squad's real rows, capacity and stock, never block anything and stay silent when the squad is fine.</summary>
    public sealed class FormationAdvisorTests
    {
        private static IEnumerable<FormationAdviceKind> Kinds(FormationFacts f) => FormationAdvisor.Analyze(f).Select(a => a.kind);

        private static FormationFacts Facts(long front = 300, long back = 300, int heroes = 3, int frontHeroes = 1, int classes = 3, long capacity = 600, long spare = 0) =>
            new FormationFacts(front, back, heroes, frontHeroes, classes, capacity, spare);

        // ---------------------------------------------------------------- the pure rules

        [Test]
        public void AWellBuiltSquad_GetsNoHints()
        {
            Assert.IsEmpty(FormationAdvisor.Analyze(Facts()));
        }

        [Test]
        public void AnEmptySquad_SaysSo_AndNothingElse()
        {
            CollectionAssert.AreEqual(new[] { FormationAdviceKind.EmptySquad }, Kinds(Facts(0, 0, 0, 0, 0, 50, 500)));
        }

        [Test]
        public void NoHeroes_IsMentioned()
        {
            CollectionAssert.Contains(Kinds(Facts(heroes: 0, frontHeroes: 0, classes: 0)), FormationAdviceKind.NoHeroes);
        }

        [Test]
        public void NobodyInTheFrontRow_WarnsThatTheBackLineIsExposed()
        {
            CollectionAssert.Contains(Kinds(Facts(front: 0, back: 500, frontHeroes: 0, capacity: 500)), FormationAdviceKind.NoFrontline);
        }

        [Test]
        public void AFrontHero_CountsAsHoldingTheFront()
        {
            CollectionAssert.DoesNotContain(Kinds(Facts(front: 0, back: 500, frontHeroes: 1, capacity: 500)), FormationAdviceKind.NoFrontline,
                "an infantry commander or heavy-weapons hero stands in the front row");
        }

        [Test]
        public void ARowAdvice_NeedsASquadBigEnoughToMeanSomething()
        {
            Assert.IsEmpty(FormationAdvisor.Analyze(Facts(front: 0, back: FormationAdvisor.MinTroopsForRowAdvice - 1, frontHeroes: 0, capacity: 100)),
                "a handful of troops is not a formation");
        }

        [Test]
        public void AThinFrontline_IsReportedWithItsShare()
        {
            List<FormationAdvice> advice = FormationAdvisor.Analyze(Facts(front: 40, back: 460, capacity: 500));
            FormationAdvice thin = advice.Single(a => a.kind == FormationAdviceKind.ThinFrontline);
            Assert.AreEqual(8, thin.number, "40 of 500 troops is 8%");

            CollectionAssert.DoesNotContain(Kinds(Facts(front: 75, back: 425, capacity: 500)), FormationAdviceKind.ThinFrontline, "exactly 15% is not thin");
            CollectionAssert.Contains(Kinds(Facts(front: 74, back: 426, capacity: 500)), FormationAdviceKind.ThinFrontline, "just under 15% is");
        }

        [Test]
        public void UnusedCapacity_NeedsBothRoomAndStock_AndAMeaningfulAmount()
        {
            Assert.AreEqual(80, FormationAdvisor.Analyze(Facts(front: 200, back: 200, capacity: 600, spare: 80)).Single(a => a.kind == FormationAdviceKind.UnusedCapacity).number, "stock is the limit");
            Assert.AreEqual(200, FormationAdvisor.Analyze(Facts(front: 200, back: 200, capacity: 600, spare: 5000)).Single(a => a.kind == FormationAdviceKind.UnusedCapacity).number, "room is the limit");
            CollectionAssert.DoesNotContain(Kinds(Facts(capacity: 600, spare: 5000)), FormationAdviceKind.UnusedCapacity, "no room left");
            CollectionAssert.DoesNotContain(Kinds(Facts(front: 200, back: 200, capacity: 600, spare: 0)), FormationAdviceKind.UnusedCapacity, "nothing in stock");
            CollectionAssert.DoesNotContain(Kinds(Facts(front: 200, back: 200, capacity: 405, spare: 5000)), FormationAdviceKind.UnusedCapacity, "only 5 would fit: not worth a line");
        }

        [Test]
        public void TwoHeroesOfOneClass_GetASynergyHint_ButOneHeroDoesNot()
        {
            CollectionAssert.Contains(Kinds(Facts(heroes: 2, classes: 1)), FormationAdviceKind.NoSynergy);
            CollectionAssert.DoesNotContain(Kinds(Facts(heroes: 1, classes: 1)), FormationAdviceKind.NoSynergy);
            CollectionAssert.DoesNotContain(Kinds(Facts(heroes: 2, classes: 2)), FormationAdviceKind.NoSynergy);
        }

        // ---------------------------------------------------------------- on a real squad

        private TestWorld world;
        private HeroDatabase heroDb;
        private HeroManager heroes;
        private TroopService troops;
        private SquadService squad;
        private readonly List<Object> created = new List<Object>();

        private HeroDefinition MakeHero(string id, HeroClass heroClass)
        {
            var hero = ScriptableObject.CreateInstance<HeroDefinition>();
            hero.heroId = id; hero.nameKey = "hero." + id; hero.heroClass = heroClass;
            hero.baseAttack = 60; hero.baseDefense = 50; hero.baseHealth = 800; hero.baseLeadership = 40;
            hero.startsOwned = true;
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
            heroDb = ScriptableObject.CreateInstance<HeroDatabase>();
            created.Add(heroDb);
            heroDb.definitions.Add(MakeHero("marcus", HeroClass.InfantryCommander));
            heroDb.definitions.Add(MakeHero("raven", HeroClass.Sniper));
            heroDb.definitions.Add(MakeHero("viktor", HeroClass.HeavyWeapons));
            HeroManager.AddStartingHeroes(world.Data, heroDb);
            heroes = new HeroManager(world.Data, heroDb, world.Wallet, () => { });
            troops = new TroopService(world.Data, world.Wallet, world.Clock, LevelOf(world), 80, 1, () => { });
            squad = new SquadService(world.Data, heroes, troops, () => { });
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPower.ClearSources();
            world.Cleanup();
            foreach (Object o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        [Test]
        public void TheSquadServiceReadsTheRowsStockAndHeroes_ForItsAdvice()
        {
            Assert.AreEqual(FormationAdviceKind.EmptySquad, squad.Advice().Single().kind);

            squad.AddHero("raven");                                   // a sniper stands in the back row; leadership 40 gives room for 400 troops
            troops.AddTroops("artillery_t1", 200);                    // a support unit that stands in the back row
            Assert.AreEqual(SquadResult.Success, squad.SetTroops("artillery_t1", 100, CombatRow.Back));
            List<FormationAdvice> advice = squad.Advice();
            List<FormationAdviceKind> kinds = advice.Select(a => a.kind).ToList();
            CollectionAssert.Contains(kinds, FormationAdviceKind.NoFrontline, "100 back-row troops, a back-row hero and nobody in front");
            CollectionAssert.DoesNotContain(kinds, FormationAdviceKind.NoHeroes);
            CollectionAssert.DoesNotContain(kinds, FormationAdviceKind.EmptySquad);
            Assert.AreEqual(100, advice.Single(a => a.kind == FormationAdviceKind.UnusedCapacity).number, "room for 300 more, but only 100 artillery are left in stock");
        }

        [Test]
        public void ASquadWithoutHeroes_IsToldSo()
        {
            troops.AddTroops("recruit_t1", 100);
            Assert.AreEqual(SquadResult.Success, squad.SetTroops("recruit_t1", 50, CombatRow.Front));   // minimum capacity is 50
            CollectionAssert.Contains(squad.Advice().Select(a => a.kind), FormationAdviceKind.NoHeroes);
        }

        [Test]
        public void ARealSquadWithAFrontHero_IsNotToldItHasNoFront()
        {
            squad.AddHero("marcus");                                  // infantry commander: front row
            troops.AddTroops("artillery_t1", 100);
            squad.SetTroops("artillery_t1", 100, CombatRow.Back);
            CollectionAssert.DoesNotContain(squad.Advice().Select(a => a.kind), FormationAdviceKind.NoFrontline);
        }

        [Test]
        public void HeroRows_FollowTheSameRuleAsTheBattleGroups()
        {
            foreach (HeroClass heroClass in System.Enum.GetValues(typeof(HeroClass)).Cast<HeroClass>())
            {
                var definition = MakeHero("h_" + heroClass, heroClass);
                var instance = new HeroInstanceData { heroId = definition.heroId };
                CombatGroup group = SquadService.HeroGroup(definition, instance, HeroRules.StatsFor(definition, 1, 1), 1, 1);
                Assert.AreEqual(SquadService.HeroRow(heroClass), group.row, heroClass.ToString());
            }
        }

        [Test]
        public void Advice_ChangesNothing()
        {
            squad.AddHero("raven");
            troops.AddTroops("recruit_t1", 100);
            squad.SetTroops("recruit_t1", 20, CombatRow.Front);
            string before = string.Join(",", squad.Squad.heroIds) + "|" + string.Join(",", squad.Squad.slots.Select(s => s.troopId + s.count + s.row)) + "|" + troops.GetCount("recruit_t1");
            squad.Advice();
            squad.Advice();
            Assert.AreEqual(before, string.Join(",", squad.Squad.heroIds) + "|" + string.Join(",", squad.Squad.slots.Select(s => s.troopId + s.count + s.row)) + "|" + troops.GetCount("recruit_t1"));
        }
    }
}

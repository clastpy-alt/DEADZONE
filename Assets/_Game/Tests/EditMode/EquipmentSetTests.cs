using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.Equipment;
using Deadzone.Heroes;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests.EditMode
{
    /// <summary>03.3.2 equipment sets: steps add up, only the worn pieces count, the equipment screen's preview equals the result, and the shipped data is consistent.</summary>
    public sealed class EquipmentSetTests
    {
        private TestWorld world;
        private HeroDatabase heroDb;
        private HeroManager heroes;
        private EquipmentDatabase db;
        private EquipmentConfig config;
        private EquipmentService equipment;
        private readonly List<Object> created = new List<Object>();

        private void MakeDef(string id, EquipmentSlot slot, string setId, int attack = 10)
        {
            var piece = ScriptableObject.CreateInstance<EquipmentDefinition>();
            piece.equipmentId = id;
            piece.nameKey = "equip." + id;
            piece.slot = slot;
            piece.setId = setId;
            piece.rarity = Rarity.Rare;
            piece.attack = attack;
            created.Add(piece);
            db.definitions.Add(piece);
        }

        [SetUp]
        public void SetUp()
        {
            PlayerPower.ClearSources();
            world = TestWorld.Create();
            heroDb = ScriptableObject.CreateInstance<HeroDatabase>();
            created.Add(heroDb);
            var hero = ScriptableObject.CreateInstance<HeroDefinition>();
            hero.heroId = "marcus"; hero.nameKey = "hero.marcus"; hero.descKey = "hero.marcus.desc"; hero.rarity = Rarity.Rare;
            hero.baseAttack = 60; hero.baseDefense = 50; hero.baseHealth = 800; hero.baseLeadership = 40; hero.levelGrowth = 0.05f;
            created.Add(hero);
            heroDb.definitions.Add(hero);
            HeroManager.AddStartingHeroes(world.Data, heroDb);
            heroes = new HeroManager(world.Data, heroDb, world.Wallet, null);

            db = ScriptableObject.CreateInstance<EquipmentDatabase>();
            created.Add(db);
            config = ScriptableObject.CreateInstance<EquipmentConfig>();
            created.Add(config);
            db.config = config;
            // patrol: 2 pieces = +10 defense +100 health; 4 pieces = +15 attack +15 defense +4 leadership (defaults of EquipmentConfig)
            MakeDef("p_weapon", EquipmentSlot.Weapon, "patrol");
            MakeDef("p_helmet", EquipmentSlot.Helmet, "patrol");
            MakeDef("p_armor", EquipmentSlot.Armor, "patrol");
            MakeDef("p_gloves", EquipmentSlot.Gloves, "patrol");
            MakeDef("p_boots", EquipmentSlot.Boots, "patrol");
            MakeDef("r_weapon", EquipmentSlot.Weapon, "recon");
            MakeDef("r_helmet", EquipmentSlot.Helmet, "recon");
            MakeDef("loose_armor", EquipmentSlot.Armor, null);

            equipment = new EquipmentService(world.Data, db, heroes, world.Wallet, () => { });
            heroes.Equipment = equipment;
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPower.ClearSources();
            world.Cleanup();
            foreach (Object o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private string Wear(string definitionId)
        {
            EquipmentInstanceData piece = equipment.Grant(definitionId);
            Assert.AreEqual(EquipmentResult.Success, equipment.Equip("marcus", piece.instanceId));
            return piece.instanceId;
        }

        private HeroStats Stats() => heroes.GetStats("marcus");

        [Test]
        public void TwoPiecesOfASet_AddTheFirstStep_AndOnePieceAddsNothing()
        {
            HeroStats bare = Stats();
            Wear("p_weapon");
            HeroStats one = Stats();
            Assert.AreEqual(bare.attack + 10, one.attack, "one piece: only its own stat");
            Assert.AreEqual(bare.defense, one.defense);

            Wear("p_helmet");
            HeroStats two = Stats();
            Assert.AreEqual(bare.attack + 20, two.attack, "two pieces: their own stats");
            Assert.AreEqual(bare.defense + 10, two.defense, "the 2-piece step: +10 defense");
            Assert.AreEqual(bare.health + 100, two.health, "the 2-piece step: +100 health");
        }

        [Test]
        public void TheStepsAddUp_AtFourPieces_AndThreePiecesStillGiveOnlyTheFirstStep()
        {
            HeroStats bare = Stats();
            Wear("p_weapon"); Wear("p_helmet"); Wear("p_armor");
            HeroStats three = Stats();
            Assert.AreEqual(bare.attack + 30, three.attack, "three pieces: still only the 2-piece step");
            Assert.AreEqual(bare.defense + 10, three.defense);

            Wear("p_gloves");
            HeroStats four = Stats();
            Assert.AreEqual(bare.attack + 40 + 15, four.attack, "four pieces: own stats + 15 from the 4-piece step");
            Assert.AreEqual(bare.defense + 10 + 15, four.defense, "both steps count");
            Assert.AreEqual(bare.health + 100, four.health);
            Assert.AreEqual(bare.leadership + 4, four.leadership);
        }

        [Test]
        public void SetsDoNotMix_AndAPieceWithoutASetCountsForNone()
        {
            HeroStats bare = Stats();
            Wear("p_weapon"); Wear("r_helmet"); Wear("loose_armor");
            HeroStats mixed = Stats();
            Assert.AreEqual(bare.attack + 30, mixed.attack, "one patrol, one recon and one loose piece: no step is reached");
            Assert.AreEqual(bare.defense, mixed.defense);
            Assert.AreEqual(bare.health, mixed.health);
        }

        [Test]
        public void TheEquipmentScreensPreview_EqualsTheRealResultAfterWearing()
        {
            Wear("p_weapon");
            EquipmentInstanceData helmet = equipment.Grant("p_helmet");
            equipment.Preview("marcus", EquipmentSlot.Helmet, helmet, out HeroStats previewStats, out long previewPower);

            Assert.AreEqual(EquipmentResult.Success, equipment.Equip("marcus", helmet.instanceId));
            HeroStats real = Stats();
            Assert.AreEqual(real.attack, previewStats.attack);
            Assert.AreEqual(real.defense, previewStats.defense);
            Assert.AreEqual(real.health, previewStats.health);
            Assert.AreEqual(heroes.GetPower("marcus"), previewPower, "the previewed hero power includes the set step");
        }

        [Test]
        public void Unequipping_OrSwappingToAPieceOutsideTheSet_TakesTheStepAway()
        {
            HeroStats bare = Stats();
            Wear("p_weapon");
            string helmet = Wear("p_helmet");
            Assert.AreEqual(bare.defense + 10, Stats().defense);

            Assert.AreEqual(EquipmentResult.Success, equipment.Unequip(helmet));
            Assert.AreEqual(bare.defense, Stats().defense, "one piece left: the step is gone");

            Wear("p_helmet");
            Assert.AreEqual(bare.defense + 10, Stats().defense);
            Wear("r_weapon");                                  // replaces the patrol weapon in the same slot
            Assert.AreEqual(bare.defense, Stats().defense, "the patrol pair is broken by the swap");
        }

        [Test]
        public void SetPieces_CountsWornPiecesOfOneHero_AndTheReplacementPreview()
        {
            Wear("p_weapon");
            Assert.AreEqual(1, equipment.SetPieces("marcus", "patrol"));
            Assert.AreEqual(0, equipment.SetPieces("marcus", "recon"));
            EquipmentInstanceData helmet = equipment.Grant("p_helmet");
            Assert.AreEqual(2, equipment.SetPieces("marcus", "patrol", EquipmentSlot.Helmet, helmet), "with the helmet it would be two");
            Assert.AreEqual(0, equipment.SetPieces("marcus", "patrol", EquipmentSlot.Weapon, null), "emptying the weapon slot leaves none");
            Assert.AreEqual(0, equipment.SetPieces("nobody", "patrol"));
            Assert.AreEqual(5, equipment.SetSize("patrol"));
            Assert.AreEqual(2, equipment.SetSize("recon"));
        }

        [Test]
        public void TheSetStep_CountsInTheHeroPower()
        {
            Wear("p_weapon");
            long onePiece = heroes.GetPower("marcus");
            HeroStats before = Stats();
            Wear("p_helmet");
            HeroStats after = Stats();
            long expectedGain = HeroRules.PowerOf(after) - HeroRules.PowerOf(before);
            Assert.AreEqual(onePiece + expectedGain, heroes.GetPower("marcus"), "power follows the stats, set step included");
        }

        // ---------------------------------------------------------------- data rules

        [Test]
        public void Validation_FlagsBrokenSets()
        {
            config.sets.Add(new EquipmentConfig.EquipmentSet { setId = "patrol", nameKey = "x", tiers = new List<EquipmentConfig.SetTier> { new EquipmentConfig.SetTier { pieces = 2, attack = 1 } } });
            Assert.IsTrue(config.Validate().Any(p => p.Contains("duplicate set id")));
            config.sets.RemoveAt(config.sets.Count - 1);

            config.sets[0].tiers[1].pieces = 2;                   // not rising
            Assert.IsTrue(config.Validate().Any(p => p.Contains("rising order")));
            config.sets[0].tiers[1].pieces = 4;
            config.sets[0].tiers[0].defense = -5;
            Assert.IsTrue(config.Validate().Any(p => p.Contains("negative bonus")));
            config.sets[0].tiers[0].defense = 10;
            Assert.AreEqual(0, config.Validate().Count);

            MakeDef("orphan", EquipmentSlot.Boots, "no_such_set");
            Assert.IsTrue(db.Validate().Any(p => p.Contains("unknown set")));
        }

        [Test]
        public void ASetNeedsEnoughSlots_ForItsTopStep()
        {
            // recon has pieces in 2 slots only but its top step wants 4: the database must say so.
            Assert.IsTrue(db.Validate().Any(p => p.Contains("recon") && p.Contains("top step")), string.Join("; ", db.Validate()));
        }

        [Test]
        public void TheShippedEquipment_IsConsistent_AndEverySetCanReachItsTopStep()
        {
            EquipmentDatabase shipped = EquipmentDatabase.Load();
            Assert.AreEqual(0, shipped.Validate().Count, string.Join("; ", shipped.Validate()));
            Assert.GreaterOrEqual(shipped.Config.sets.Count, 2, "the release has at least two sets");
            foreach (EquipmentConfig.EquipmentSet set in shipped.Config.sets)
            {
                int top = set.tiers.Max(t => t.pieces);
                int slots = shipped.definitions.Where(d => d.setId == set.setId).Select(d => d.slot).Distinct().Count();
                Assert.GreaterOrEqual(slots, top, set.setId);
                Assert.IsNotEmpty(Deadzone.Core.Loc.T(set.nameKey));
                Assert.AreNotEqual(set.nameKey, Deadzone.Core.Loc.T(set.nameKey), "the set name is translated: " + set.nameKey);
            }
        }
    }
}

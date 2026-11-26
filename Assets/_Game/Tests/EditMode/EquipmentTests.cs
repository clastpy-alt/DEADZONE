using System;
using System.Collections.Generic;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Equipment;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests.EditMode
{
    /// <summary>PHASE 03.3: equipment data, equip/unequip/swap, the paid upgrade, hero stats and power, save compatibility and duplication safety.</summary>
    public sealed class EquipmentTests
    {
        private TestWorld world;
        private HeroDatabase heroDb;
        private HeroManager heroes;
        private EquipmentDatabase db;
        private EquipmentConfig config;
        private EquipmentService equipment;
        private int changedCalls;
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();

        private EquipmentDefinition MakeDef(string id, EquipmentSlot slot, Rarity rarity, int atk, int def, int hp, int lead, int power = 0)
        {
            var piece = ScriptableObject.CreateInstance<EquipmentDefinition>();
            piece.equipmentId = id;
            piece.nameKey = "equip." + id;
            piece.slot = slot;
            piece.rarity = rarity;
            piece.attack = atk; piece.defense = def; piece.health = hp; piece.leadership = lead; piece.powerBonus = power;
            created.Add(piece);
            db.definitions.Add(piece);
            return piece;
        }

        private HeroDefinition MakeHero(string id)
        {
            var hero = ScriptableObject.CreateInstance<HeroDefinition>();
            hero.heroId = id;
            hero.nameKey = "hero." + id;
            hero.descKey = "hero." + id + ".desc";
            hero.rarity = Rarity.Rare;
            hero.baseAttack = 60; hero.baseDefense = 50; hero.baseHealth = 800; hero.baseLeadership = 40;
            hero.levelGrowth = 0.05f;
            created.Add(hero);
            return hero;
        }

        [SetUp]
        public void SetUp()
        {
            PlayerPower.ClearSources();
            world = TestWorld.Create();
            heroDb = ScriptableObject.CreateInstance<HeroDatabase>();
            created.Add(heroDb);
            heroDb.definitions.Add(MakeHero("marcus"));
            heroDb.definitions.Add(MakeHero("raven"));
            HeroManager.AddStartingHeroes(world.Data, heroDb);
            heroes = new HeroManager(world.Data, heroDb, world.Wallet, null);

            db = ScriptableObject.CreateInstance<EquipmentDatabase>();
            created.Add(db);
            config = ScriptableObject.CreateInstance<EquipmentConfig>();
            created.Add(config);
            db.config = config;
            MakeDef("rifle_a", EquipmentSlot.Weapon, Rarity.Rare, 30, 0, 0, 0);
            MakeDef("rifle_b", EquipmentSlot.Weapon, Rarity.Mythic, 100, 0, 0, 10, 120);
            MakeDef("helmet_a", EquipmentSlot.Helmet, Rarity.Epic, 0, 20, 200, 0, 20);

            Rebuild();
        }

        private void Rebuild()
        {
            changedCalls = 0;
            equipment = new EquipmentService(world.Data, db, heroes, world.Wallet, () => changedCalls++);
            heroes.Equipment = equipment;
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPower.ClearSources();
            world.Cleanup();
            foreach (UnityEngine.Object o in created) UnityEngine.Object.DestroyImmediate(o);
            created.Clear();
        }

        private string GrantPiece(string definitionId, int level = 1)
        {
            EquipmentInstanceData piece = equipment.Grant(definitionId);
            piece.level = level;
            return piece.instanceId;
        }

        // ---------------------------------------------------------------- data and central config

        [Test]
        public void Config_DefaultsAreValid_AndTheMaxLevelIs50()
        {
            Assert.AreEqual(0, config.Validate().Count);
            Assert.AreEqual(50, config.MaxLevel);
            Assert.AreEqual(50, EquipmentConfig.AbsoluteMaxLevel);
            Assert.AreEqual(0, db.Validate().Count);
        }

        [Test]
        public void UpgradeCost_GrowsWithLevelAndRarity_AndComesFromTheConfig()
        {
            long steelRare1 = config.UpgradeCost(Rarity.Rare, 1).Find(c => c.type == ResourceType.Steel).amount;
            long steelRare20 = config.UpgradeCost(Rarity.Rare, 20).Find(c => c.type == ResourceType.Steel).amount;
            long steelUr1 = config.UpgradeCost(Rarity.Mythic, 1).Find(c => c.type == ResourceType.Steel).amount;
            Assert.Greater(steelRare20, steelRare1);
            Assert.Greater(steelUr1, steelRare1);

            config.upgradeCost[0].baseAmount = 1000; // central config change is picked up without any code change
            Assert.Greater(config.UpgradeCost(Rarity.Rare, 1).Find(c => c.type == ResourceType.Steel).amount, steelRare1);
        }

        [Test]
        public void Database_Validation_FindsDuplicatesAndEmptyPieces()
        {
            MakeDef("rifle_a", EquipmentSlot.Weapon, Rarity.Rare, 1, 0, 0, 0);
            MakeDef("empty", EquipmentSlot.Boots, Rarity.Rare, 0, 0, 0, 0);
            MakeDef("common", EquipmentSlot.Boots, Rarity.Common, 5, 0, 0, 0);
            string all = string.Join(";", db.Validate());
            StringAssert.Contains("duplicate", all);
            StringAssert.Contains("no bonus", all);
            StringAssert.Contains("rarity", all);
        }

        [Test]
        public void Stats_GrowWithTheLevel()
        {
            string id = GrantPiece("rifle_a");
            EquipmentInstanceData piece = equipment.Get(id);
            int level1 = equipment.GetStats(piece).attack;
            piece.level = 50;
            Assert.AreEqual(30, level1);
            Assert.AreEqual((int)Math.Round(30 * (1 + 0.06 * 49)), equipment.GetStats(piece).attack);
        }

        // ---------------------------------------------------------------- starting pieces

        [Test]
        public void StarterEquipment_IsGivenExactlyOnce()
        {
            var data = new PlayerData();
            Assert.AreEqual(3, EquipmentService.AddStarterEquipment(data, db));
            Assert.AreEqual(0, EquipmentService.AddStarterEquipment(data, db));
            Assert.AreEqual(3, data.equipment.Count);
            Assert.IsTrue(data.starterEquipmentReceived);
            var ids = new HashSet<string>();
            foreach (EquipmentInstanceData piece in data.equipment) Assert.IsTrue(ids.Add(piece.instanceId), "instance ids are unique");
        }

        [Test]
        public void StarterEquipment_AreNotUsedUp_WhenTheDatabaseIsEmpty()
        {
            var data = new PlayerData();
            var empty = ScriptableObject.CreateInstance<EquipmentDatabase>();
            created.Add(empty);
            Assert.AreEqual(0, EquipmentService.AddStarterEquipment(data, empty));
            Assert.AreEqual(0, EquipmentService.AddStarterEquipment(data, null));
            Assert.IsFalse(data.starterEquipmentReceived);
            Assert.AreEqual(3, EquipmentService.AddStarterEquipment(data, db));
        }

        // ---------------------------------------------------------------- equip / unequip / swap

        [Test]
        public void Equip_AddsStatsAndPowerToTheHero_AndUnequipRemovesThem()
        {
            string id = GrantPiece("rifle_b");
            HeroStats before = heroes.GetStats("marcus");
            long powerBefore = heroes.GetPower("marcus");

            changedCalls = 0;
            Assert.AreEqual(EquipmentResult.Success, equipment.Equip("marcus", id));
            Assert.AreEqual(1, changedCalls);
            HeroStats after = heroes.GetStats("marcus");
            Assert.AreEqual(before.attack + 100, after.attack);
            Assert.AreEqual(before.leadership + 10, after.leadership);
            Assert.AreEqual(HeroRules.PowerOf(after) + 120, heroes.GetPower("marcus"), "stat power + flat power bonus");
            Assert.Greater(heroes.GetPower("marcus"), powerBefore);
            Assert.AreEqual(heroes.GetPower("marcus"), heroes.GetPower() - heroes.GetPower("raven"));

            Assert.AreEqual(EquipmentResult.Success, equipment.Unequip(id));
            Assert.AreEqual(powerBefore, heroes.GetPower("marcus"));
            Assert.AreEqual(before.attack, heroes.GetStats("marcus").attack);
            Assert.AreEqual(EquipmentResult.NotEquipped, equipment.Unequip(id), "second unequip does nothing");
        }

        [Test]
        public void Equip_ReplacesThePieceInTheSameSlot_AndTheOldOneGoesBackToTheBag()
        {
            string a = GrantPiece("rifle_a");
            string b = GrantPiece("rifle_b");
            equipment.Equip("marcus", a);
            Assert.AreEqual(EquipmentResult.Success, equipment.Equip("marcus", b));

            Assert.AreEqual(b, equipment.GetEquipped("marcus", EquipmentSlot.Weapon).instanceId);
            Assert.IsFalse(equipment.Get(a).IsEquipped, "the replaced piece is back in the bag");
            Assert.AreEqual(1, world.Data.equipment.FindAll(e => e.equippedHeroId == "marcus").Count);
            Assert.AreEqual(2, world.Data.equipment.Count, "nothing was lost or created");
            Assert.AreEqual(heroes.GetBaseStats("marcus").attack + 100, heroes.GetStats("marcus").attack, "only the new piece counts");
        }

        [Test]
        public void OnePiece_CannotBeWornByTwoHeroes()
        {
            string id = GrantPiece("rifle_a");
            Assert.AreEqual(EquipmentResult.Success, equipment.Equip("marcus", id));
            long ravenPower = heroes.GetPower("raven");

            changedCalls = 0;
            Assert.AreEqual(EquipmentResult.EquippedElsewhere, equipment.Equip("raven", id));
            Assert.AreEqual(0, changedCalls, "a refused action changes nothing");
            Assert.AreEqual("marcus", equipment.Get(id).equippedHeroId);
            Assert.IsNull(equipment.GetEquipped("raven", EquipmentSlot.Weapon));
            Assert.AreEqual(ravenPower, heroes.GetPower("raven"));
            Assert.AreEqual(EquipmentResult.AlreadyEquipped, equipment.Equip("marcus", id));

            Assert.AreEqual(EquipmentResult.Success, equipment.Unequip(id));
            Assert.AreEqual(EquipmentResult.Success, equipment.Equip("raven", id));
            Assert.AreEqual("raven", equipment.Get(id).equippedHeroId);
        }

        [Test]
        public void Equip_RejectsUnknownHeroesAndPieces_WithoutSideEffects()
        {
            string id = GrantPiece("rifle_a");
            changedCalls = 0;
            Assert.AreEqual(EquipmentResult.UnknownHero, equipment.Equip("nobody", id));
            Assert.AreEqual(EquipmentResult.UnknownHero, equipment.Equip(null, id));
            Assert.AreEqual(EquipmentResult.UnknownEquipment, equipment.Equip("marcus", "missing"));
            Assert.AreEqual(EquipmentResult.UnknownEquipment, equipment.Unequip("missing"));
            Assert.AreEqual(0, changedCalls);
            Assert.IsFalse(equipment.Get(id).IsEquipped);
            Assert.IsNull(equipment.Grant("not_a_piece"));
        }

        [Test]
        public void Preview_ShowsTheNewStats_WithoutChangingAnything()
        {
            string a = GrantPiece("rifle_a");
            string b = GrantPiece("rifle_b");
            equipment.Equip("marcus", a);
            changedCalls = 0;

            equipment.Preview("marcus", EquipmentSlot.Weapon, equipment.Get(b), out HeroStats stats, out long power);
            Assert.AreEqual(heroes.GetBaseStats("marcus").attack + 100, stats.attack);
            Assert.AreEqual(HeroRules.PowerOf(stats) + 120, power);
            equipment.Preview("marcus", EquipmentSlot.Weapon, null, out HeroStats empty, out _);
            Assert.AreEqual(heroes.GetBaseStats("marcus").attack, empty.attack);

            Assert.AreEqual(0, changedCalls);
            Assert.AreEqual("marcus", equipment.Get(a).equippedHeroId);
            Assert.IsFalse(equipment.Get(b).IsEquipped);
        }

        // ---------------------------------------------------------------- upgrade

        [Test]
        public void Upgrade_ChargesExactlyOnce_AndRaisesTheLevelByOne()
        {
            string id = GrantPiece("rifle_a");
            List<ResourceAmount> cost = equipment.UpgradeCost(equipment.Get(id));
            long steel = world.Get(ResourceType.Steel), gold = world.Get(ResourceType.Gold);

            changedCalls = 0;
            Assert.AreEqual(EquipmentResult.Success, equipment.TryUpgrade(id));
            Assert.AreEqual(1, changedCalls);
            Assert.AreEqual(2, equipment.Get(id).level);
            Assert.AreEqual(steel - cost.Find(c => c.type == ResourceType.Steel).amount, world.Get(ResourceType.Steel));
            Assert.AreEqual(gold - cost.Find(c => c.type == ResourceType.Gold).amount, world.Get(ResourceType.Gold));
        }

        [Test]
        public void Upgrade_WithoutResources_ChangesNothing()
        {
            string id = GrantPiece("rifle_a");
            world.Wallet.TrySpend(ResourceType.Steel, world.Get(ResourceType.Steel) - 5); // gold stays rich, steel is short
            long steel = world.Get(ResourceType.Steel), gold = world.Get(ResourceType.Gold);

            changedCalls = 0;
            Assert.AreEqual(EquipmentResult.NotEnoughResources, equipment.TryUpgrade(id));
            Assert.AreEqual(1, equipment.Get(id).level);
            Assert.AreEqual(steel, world.Get(ResourceType.Steel), "no partial charge");
            Assert.AreEqual(gold, world.Get(ResourceType.Gold), "no partial charge of the other resource");
            Assert.AreEqual(0, changedCalls);
        }

        [Test]
        public void Upgrade_WithResourcesForExactlyOne_CannotBeDoneTwice()
        {
            string id = GrantPiece("rifle_a");
            List<ResourceAmount> cost = equipment.UpgradeCost(equipment.Get(id));
            long steelCost = cost.Find(c => c.type == ResourceType.Steel).amount;
            world.Wallet.TrySpend(ResourceType.Steel, world.Get(ResourceType.Steel) - steelCost);

            Assert.AreEqual(EquipmentResult.Success, equipment.TryUpgrade(id));
            Assert.AreEqual(EquipmentResult.NotEnoughResources, equipment.TryUpgrade(id));
            Assert.AreEqual(2, equipment.Get(id).level, "exactly one level");
            Assert.AreEqual(0, world.Get(ResourceType.Steel));
        }

        [Test]
        public void Upgrade_StopsAtTheMaxLevel_WithoutCharging()
        {
            string id = GrantPiece("rifle_a", 50);
            long steel = world.Get(ResourceType.Steel);
            Assert.AreEqual(EquipmentResult.MaxLevel, equipment.TryUpgrade(id));
            Assert.AreEqual(50, equipment.Get(id).level);
            Assert.AreEqual(steel, world.Get(ResourceType.Steel));

            config.maxLevel = 5; // the max level is central data
            equipment.Get(id).level = 5;
            Assert.AreEqual(EquipmentResult.MaxLevel, equipment.CanUpgrade(id));
            Assert.AreEqual(EquipmentResult.UnknownEquipment, equipment.TryUpgrade("missing"));
        }

        [Test]
        public void Upgrade_OfAWornPiece_RaisesTheHeroStatsAndPower()
        {
            string id = GrantPiece("rifle_a");
            equipment.Equip("marcus", id);
            long power = heroes.GetPower("marcus");
            int attack = heroes.GetStats("marcus").attack;
            Assert.AreEqual(EquipmentResult.Success, equipment.TryUpgrade(id));
            Assert.Greater(heroes.GetStats("marcus").attack, attack);
            Assert.GreaterOrEqual(heroes.GetPower("marcus"), power);
        }

        // ---------------------------------------------------------------- save compatibility and repair

        [Test]
        public void OldSaveJson_WithoutEquipment_LoadsAndGetsTheStarterPiecesOnce()
        {
            var old = new PlayerData { playerId = "old", playerName = "Old" };
            string json = JsonUtility.ToJson(old);
            json = json.Replace(",\"equipment\":[]", string.Empty).Replace("\"starterEquipmentReceived\":false,", string.Empty).Replace(",\"starterEquipmentReceived\":false", string.Empty);
            Assert.IsFalse(json.Contains("equipment"), "test precondition: the old JSON has no equipment");

            PlayerData loaded = JsonUtility.FromJson<PlayerData>(json);
            SaveMigration.Migrate(loaded, 4, TestWorld.StartTime);
            Assert.IsNotNull(loaded.equipment);
            Assert.AreEqual(0, loaded.equipment.Count);
            Assert.IsFalse(loaded.starterEquipmentReceived);
            EquipmentService.AddStarterEquipment(loaded, db);
            EquipmentService.AddStarterEquipment(loaded, db);
            Assert.AreEqual(3, loaded.equipment.Count);
        }

        [Test]
        public void SaveService_RoundTripsEquipment()
        {
            string directory = Path.Combine(Path.GetTempPath(), "deadzone-equipment-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                string id = GrantPiece("rifle_b", 7);
                equipment.Equip("raven", id);
                world.Data.starterEquipmentReceived = true;
                var service = new SaveService(directory) { Clock = world.Clock };
                service.Save(world.Data);

                SaveService.LoadResult result = service.Load(world.Config);
                Assert.AreEqual(SaveService.LoadOutcome.Loaded, result.Outcome);
                EquipmentInstanceData piece = result.Data.equipment.Find(e => e.instanceId == id);
                Assert.IsNotNull(piece);
                Assert.AreEqual(7, piece.level);
                Assert.AreEqual("raven", piece.equippedHeroId);
                Assert.IsTrue(result.Data.starterEquipmentReceived);
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [Test]
        public void Sanitize_RepairsBrokenEquipment_AndNeverKeepsTheSameInstanceTwice()
        {
            world.Data.equipment = new List<EquipmentInstanceData>
            {
                null,
                new EquipmentInstanceData { instanceId = "", definitionId = "rifle_a" },
                new EquipmentInstanceData { instanceId = "x", definitionId = "" },
                new EquipmentInstanceData { instanceId = "a", definitionId = "rifle_a", level = -4 },
                new EquipmentInstanceData { instanceId = "a", definitionId = "rifle_b", level = 3, equippedHeroId = "raven" },
                new EquipmentInstanceData { instanceId = "b", definitionId = "future_piece", level = 9999, equippedHeroId = "" },
            };
            SaveMigration.Sanitize(world.Data, TestWorld.StartTime);

            Assert.AreEqual(2, world.Data.equipment.Count);
            EquipmentInstanceData a = world.Data.equipment.Find(e => e.instanceId == "a");
            Assert.AreEqual("rifle_a", a.definitionId, "the first piece with that id is kept");
            Assert.AreEqual(1, a.level);
            EquipmentInstanceData b = world.Data.equipment.Find(e => e.instanceId == "b");
            Assert.AreEqual(50, b.level);
            Assert.IsFalse(b.IsEquipped);
        }

        [Test]
        public void Service_Repairs_TwoPiecesInOneHeroSlot_AndPiecesOfUnknownHeroes()
        {
            world.Data.equipment = new List<EquipmentInstanceData>
            {
                new EquipmentInstanceData { instanceId = "p1", definitionId = "rifle_a", equippedHeroId = "marcus" },
                new EquipmentInstanceData { instanceId = "p2", definitionId = "rifle_b", equippedHeroId = "marcus" },
                new EquipmentInstanceData { instanceId = "p3", definitionId = "helmet_a", equippedHeroId = "ghost" },
                new EquipmentInstanceData { instanceId = "p4", definitionId = "helmet_a", equippedHeroId = "raven" },
            };
            Rebuild();

            Assert.AreEqual(1, world.Data.equipment.FindAll(e => e.equippedHeroId == "marcus").Count, "one piece per slot");
            Assert.AreEqual(4, world.Data.equipment.Count, "no piece is deleted by the repair");
            Assert.IsFalse(equipment.Get("p3").IsEquipped);
            Assert.AreEqual("raven", equipment.Get("p4").equippedHeroId);
        }

        // ---------------------------------------------------------------- texts

        [Test]
        public void EquipmentTexts_ExistInBothLanguages()
        {
            foreach (string key in new[] { "equip.slot.weapon", "equip.slot.helmet", "equip.slot.armor", "equip.slot.gloves", "equip.slot.boots", "equip.slot.accessory",
                "equip.rifle_m4", "equip.medal_valor", "equip.equip", "equip.unequip", "equip.upgrade", "equip.compare", "equip.reason.elsewhere", "equip.toast.upgraded" })
            {
                Assert.IsTrue(Loc.Has(key), key);
            }
            foreach (string key in Loc.FindIncompleteKeys()) Assert.Fail("incomplete translation: " + key);
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot))) Assert.IsTrue(Loc.Has(EquipmentDefinition.SlotKeyOf(slot)), slot.ToString());
        }
    }
}

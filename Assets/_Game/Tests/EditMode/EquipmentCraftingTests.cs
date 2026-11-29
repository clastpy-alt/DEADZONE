using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.Equipment;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using Deadzone.Tests;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests.EditMode
{
    /// <summary>03.3.2 equipment crafting: one example recipe, atomic payment, save round-trip.</summary>
    public sealed class EquipmentCraftingTests
    {
        private TestWorld world;
        private HeroDatabase heroDb;
        private HeroManager heroes;
        private EquipmentDatabase db;
        private EquipmentConfig config;
        private EquipmentService equipment;
        private readonly List<Object> created = new List<Object>();

        private const string RecipeId = "craft_gloves_field";
        private const string OutputId = "gloves_field";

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
            var gloves = ScriptableObject.CreateInstance<EquipmentDefinition>();
            gloves.equipmentId = OutputId;
            gloves.nameKey = "equip." + OutputId;
            gloves.slot = EquipmentSlot.Gloves;
            gloves.rarity = Rarity.Rare;
            gloves.attack = 8; gloves.defense = 8;
            created.Add(gloves);
            db.definitions.Add(gloves);

            equipment = new EquipmentService(world.Data, db, heroes, world.Wallet, null);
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

        private static long Steel(TestWorld w) => w.Get(ResourceType.Steel);
        private static long Gold(TestWorld w) => w.Get(ResourceType.Gold);

        [Test]
        public void Craft_PaysOnce_AndGrantsNewPiece()
        {
            int before = equipment.Owned.Count;
            long steelBefore = Steel(world);
            long goldBefore = Gold(world);

            EquipmentResult result = equipment.TryCraft(RecipeId, out EquipmentInstanceData crafted);

            Assert.AreEqual(EquipmentResult.Success, result);
            Assert.NotNull(crafted);
            Assert.AreEqual(OutputId, crafted.definitionId);
            Assert.AreEqual(1, crafted.level);
            Assert.AreEqual(before + 1, equipment.Owned.Count);
            Assert.AreEqual(steelBefore - 120, Steel(world));
            Assert.AreEqual(goldBefore - 20, Gold(world));
            Assert.IsFalse(string.IsNullOrEmpty(crafted.instanceId));
        }

        [Test]
        public void Craft_WhenPoor_LeavesWalletAndBagUntouched()
        {
            world.Set(ResourceType.Steel, 50);
            world.Set(ResourceType.Gold, 5);
            string balances = $"{Steel(world)},{Gold(world)}";
            int count = equipment.Owned.Count;

            EquipmentResult result = equipment.TryCraft(RecipeId, out EquipmentInstanceData crafted);

            Assert.AreEqual(EquipmentResult.NotEnoughResources, result);
            Assert.IsNull(crafted);
            Assert.AreEqual(count, equipment.Owned.Count);
            Assert.AreEqual(balances, $"{Steel(world)},{Gold(world)}");
        }

        [Test]
        public void Craft_UnknownRecipe_IsRejected()
        {
            Assert.AreEqual(EquipmentResult.UnknownRecipe, equipment.CanCraft("missing_recipe"));
            Assert.AreEqual(EquipmentResult.UnknownRecipe, equipment.TryCraft("missing_recipe", out _));
        }

        [Test]
        public void CraftedPiece_SurvivesSaveRoundTrip()
        {
            Assert.AreEqual(EquipmentResult.Success, equipment.TryCraft(RecipeId, out EquipmentInstanceData crafted));
            string instanceId = crafted.instanceId;

            TestWorld reloaded = world.Reload(0);
            var reDb = db;
            var reHeroes = new HeroManager(reloaded.Data, heroDb, reloaded.Wallet, null);
            var reEquipment = new EquipmentService(reloaded.Data, reDb, reHeroes, reloaded.Wallet, null);
            reHeroes.Equipment = reEquipment;

            EquipmentInstanceData loaded = reEquipment.Get(instanceId);
            Assert.NotNull(loaded);
            Assert.AreEqual(OutputId, loaded.definitionId);
            Assert.AreEqual(1, loaded.level);
        }

        [Test]
        public void Craft_SecondCallWithExactCost_FailsWithoutExtraSpend()
        {
            world.Set(ResourceType.Steel, 120);
            world.Set(ResourceType.Gold, 20);
            int countBefore = equipment.Owned.Count;

            Assert.AreEqual(EquipmentResult.Success, equipment.TryCraft(RecipeId, out EquipmentInstanceData crafted));
            Assert.NotNull(crafted);
            Assert.AreEqual(countBefore + 1, equipment.Owned.Count);
            Assert.AreEqual(0, Steel(world));
            Assert.AreEqual(0, Gold(world));

            Assert.AreEqual(EquipmentResult.NotEnoughResources, equipment.TryCraft(RecipeId, out EquipmentInstanceData again));
            Assert.IsNull(again);
            Assert.AreEqual(countBefore + 1, equipment.Owned.Count);
        }

        [Test]
        public void ConfigValidate_AcceptsExampleRecipe()
        {
            List<string> problems = config.Validate();
            Assert.IsFalse(problems.Any(p => p.Contains("craft")), string.Join("; ", problems));
        }
    }
}
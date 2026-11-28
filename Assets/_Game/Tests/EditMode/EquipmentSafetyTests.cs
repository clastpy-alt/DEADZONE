using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.Equipment;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests.EditMode
{
    /// <summary>
    /// 03.3.2 / 03.3.3 dismantling and the safety around it: the refund preview equals the payment, worn and locked pieces never go, a double tap
    /// pays once, a full storage keeps the piece, bulk actions protect what must be kept and the lock survives a save.
    /// </summary>
    public sealed class EquipmentSafetyTests
    {
        private TestWorld world;
        private HeroDatabase heroDb;
        private HeroManager heroes;
        private EquipmentDatabase db;
        private EquipmentConfig config;
        private EquipmentService equipment;
        private int changedCalls;
        private readonly List<Object> created = new List<Object>();

        private void MakeDef(string id, EquipmentSlot slot, Rarity rarity)
        {
            var piece = ScriptableObject.CreateInstance<EquipmentDefinition>();
            piece.equipmentId = id;
            piece.nameKey = "equip." + id;
            piece.slot = slot;
            piece.rarity = rarity;
            piece.attack = 30;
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
            MakeDef("rifle_r", EquipmentSlot.Weapon, Rarity.Rare);
            MakeDef("rifle_m", EquipmentSlot.Weapon, Rarity.Mythic);
            MakeDef("helmet_e", EquipmentSlot.Helmet, Rarity.Epic);

            changedCalls = 0;
            equipment = new EquipmentService(world.Data, db, heroes, world.Wallet, () => changedCalls++);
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

        private string Grant(string definitionId, int level = 1)
        {
            EquipmentInstanceData piece = equipment.Grant(definitionId);
            piece.level = level;
            changedCalls = 0;
            return piece.instanceId;
        }

        private static long Of(IEnumerable<ResourceAmount> lines, ResourceType type) => lines.Where(l => l.type == type).Sum(l => l.amount);

        private string Balances() => string.Join(",", System.Enum.GetValues(typeof(ResourceType)).Cast<ResourceType>().Select(t => world.Get(t)));

        // ---------------------------------------------------------------- refund rules

        [Test]
        public void RefundIsTheRaritySalvage_PlusHalfOfEveryUpgradeAlreadyPaid()
        {
            List<ResourceAmount> fresh = config.DismantleRefund(Rarity.Rare, 1);
            Assert.AreEqual(30, Of(fresh, ResourceType.Steel), "level 1 Rare: flat salvage only");
            Assert.AreEqual(5, Of(fresh, ResourceType.Gold));

            long paidSteel = config.UpgradeCost(Rarity.Rare, 1).Sum(c => c.type == ResourceType.Steel ? c.amount : 0)
                           + config.UpgradeCost(Rarity.Rare, 2).Sum(c => c.type == ResourceType.Steel ? c.amount : 0);
            List<ResourceAmount> level3 = config.DismantleRefund(Rarity.Rare, 3);
            Assert.AreEqual(30 + paidSteel / 2, Of(level3, ResourceType.Steel), "two upgrades were paid; half of them comes back");
        }

        [Test]
        public void RarePiecesReturnMore_AndNeverMoreThanWhatWasInvested()
        {
            long rare = Of(config.DismantleRefund(Rarity.Rare, 10), ResourceType.Steel);
            long mythic = Of(config.DismantleRefund(Rarity.Mythic, 10), ResourceType.Steel);
            Assert.Greater(mythic, rare);

            // The refund of a levelled piece stays below everything spent on it, so dismantling is never a way to make resources.
            for (int level = 2; level <= EquipmentConfig.AbsoluteMaxLevel; level++)
                foreach (ResourceType type in new[] { ResourceType.Steel, ResourceType.Gold })
                {
                    long spent = Enumerable.Range(1, level - 1).Sum(l => Of(config.UpgradeCost(Rarity.Mythic, l), type));
                    long salvage = Of(config.dismantleSalvage.Select(s => new ResourceAmount { type = s.resource, amount = (long)System.Math.Round(s.baseAmount * config.CostMultiplier(Rarity.Mythic)) }), type);
                    Assert.LessOrEqual(Of(config.DismantleRefund(Rarity.Mythic, level), type) - salvage, spent, $"level {level} {type}");
                }
        }

        [Test]
        public void ARefundPercentOutsideZeroToOneHundred_IsReportedAndClamped()
        {
            config.dismantleRefundPercent = 250;
            Assert.IsTrue(config.Validate().Any(p => p.Contains("dismantleRefundPercent")));
            long clamped = Of(config.DismantleRefund(Rarity.Rare, 10), ResourceType.Steel);
            config.dismantleRefundPercent = 100;
            Assert.AreEqual(Of(config.DismantleRefund(Rarity.Rare, 10), ResourceType.Steel), clamped, "250 behaves as 100");
            config.dismantleRefundPercent = 0;
            Assert.AreEqual(30, Of(config.DismantleRefund(Rarity.Rare, 10), ResourceType.Steel), "0% leaves only the salvage");
        }

        // ---------------------------------------------------------------- single dismantle

        [Test]
        public void TheRefundPreview_EqualsWhatTheWalletReceives_AndThePieceIsGone()
        {
            string id = Grant("rifle_r", 5);
            List<ResourceAmount> preview = equipment.DismantleRefund(equipment.Get(id));
            long steel = world.Get(ResourceType.Steel), gold = world.Get(ResourceType.Gold);

            Assert.AreEqual(EquipmentResult.Success, equipment.Dismantle(id));

            Assert.AreEqual(steel + Of(preview, ResourceType.Steel), world.Get(ResourceType.Steel));
            Assert.AreEqual(gold + Of(preview, ResourceType.Gold), world.Get(ResourceType.Gold));
            Assert.IsNull(equipment.Get(id));
            Assert.AreEqual(1, changedCalls, "one save request for one dismantle");
        }

        [Test]
        public void ADoubleTap_PaysOnce()
        {
            string id = Grant("rifle_r", 4);
            Assert.AreEqual(EquipmentResult.Success, equipment.Dismantle(id));
            string after = Balances();
            Assert.AreEqual(EquipmentResult.UnknownEquipment, equipment.Dismantle(id));
            Assert.AreEqual(after, Balances(), "the second call found nothing and paid nothing");
        }

        [Test]
        public void AWornPiece_IsNeverDismantled()
        {
            string id = Grant("rifle_r", 6);
            Assert.AreEqual(EquipmentResult.Success, equipment.Equip("marcus", id));
            changedCalls = 0;
            string before = Balances();

            Assert.AreEqual(EquipmentResult.InUse, equipment.CanDismantle(id));
            Assert.AreEqual(EquipmentResult.InUse, equipment.Dismantle(id));
            Assert.IsNotNull(equipment.Get(id));
            Assert.AreEqual(before, Balances());
            Assert.AreEqual(0, changedCalls, "a refusal changes and saves nothing");
        }

        [Test]
        public void ALockedPiece_IsNeverDismantled_UntilItIsUnlocked()
        {
            string id = Grant("rifle_m", 8);
            Assert.AreEqual(EquipmentResult.Success, equipment.SetLocked(id, true));
            Assert.AreEqual(EquipmentResult.Locked, equipment.Dismantle(id));
            Assert.IsNotNull(equipment.Get(id));

            Assert.AreEqual(EquipmentResult.Success, equipment.SetLocked(id, false));
            Assert.AreEqual(EquipmentResult.Success, equipment.Dismantle(id));
            Assert.IsNull(equipment.Get(id));
        }

        [Test]
        public void Locking_IsIdempotent_AndRefusesUnknownPieces()
        {
            string id = Grant("rifle_r");
            Assert.AreEqual(EquipmentResult.Success, equipment.SetLocked(id, true));
            changedCalls = 0;
            Assert.AreEqual(EquipmentResult.Success, equipment.SetLocked(id, true));
            Assert.AreEqual(0, changedCalls, "locking an already locked piece is not a change");
            Assert.AreEqual(EquipmentResult.UnknownEquipment, equipment.SetLocked("nope", true));
            Assert.AreEqual(EquipmentResult.UnknownEquipment, equipment.Dismantle("nope"));
            Assert.AreEqual(EquipmentResult.UnknownEquipment, equipment.Dismantle(null));
        }

        [Test]
        public void AFullStorage_KeepsThePiece_SoNothingIsLost()
        {
            string id = Grant("rifle_r", 10);
            world.Wallet.Add(ResourceType.Gold, long.MaxValue / 4);                    // fill gold to capacity
            Assert.AreEqual(0, world.Wallet.GetCapacity(ResourceType.Gold) - world.Get(ResourceType.Gold));
            string before = Balances();

            Assert.AreEqual(EquipmentResult.StorageFull, equipment.Dismantle(id));
            Assert.IsNotNull(equipment.Get(id), "the piece stays so the refund is not thrown away");
            Assert.AreEqual(before, Balances());
        }

        // ---------------------------------------------------------------- bulk

        [Test]
        public void BulkDismantle_KeepsWornAndLockedPieces_AndPaysExactlyThePreview()
        {
            string worn = Grant("rifle_m", 5);
            equipment.Equip("marcus", worn);
            string locked = Grant("rifle_m", 7);
            equipment.SetLocked(locked, true);
            string a = Grant("rifle_r", 3), b = Grant("helmet_e", 6), c = Grant("rifle_r", 1);
            changedCalls = 0;

            var ids = new List<string> { worn, locked, a, b, c, a, null, "ghost" };      // a repeated, null and unknown ids on purpose
            List<ResourceAmount> preview = equipment.DismantleRefund(ids);
            long steel = world.Get(ResourceType.Steel), gold = world.Get(ResourceType.Gold);

            EquipmentService.BulkDismantle result = equipment.DismantleMany(ids);

            Assert.AreEqual(3, result.dismantled);
            Assert.AreEqual(1, result.skippedInUse);
            Assert.AreEqual(1, result.skippedLocked);
            Assert.AreEqual(1, result.skippedUnknown, "'ghost' is unknown; null and the repeated id are ignored");
            Assert.AreEqual(steel + Of(preview, ResourceType.Steel), world.Get(ResourceType.Steel), "the bulk preview equals the payment");
            Assert.AreEqual(gold + Of(preview, ResourceType.Gold), world.Get(ResourceType.Gold));
            Assert.AreEqual(Of(preview, ResourceType.Steel), Of(result.refund, ResourceType.Steel));
            Assert.IsNotNull(equipment.Get(worn));
            Assert.IsNotNull(equipment.Get(locked));
            Assert.IsNull(equipment.Get(a)); Assert.IsNull(equipment.Get(b)); Assert.IsNull(equipment.Get(c));
            Assert.AreEqual(3, changedCalls, "one save request per dismantled piece");
        }

        [Test]
        public void BulkDismantle_WithAFullStorage_StopsPayingButKeepsEveryPiece()
        {
            string a = Grant("rifle_r", 2), b = Grant("rifle_r", 2);
            world.Wallet.Add(ResourceType.Gold, long.MaxValue / 4);
            EquipmentService.BulkDismantle result = equipment.DismantleMany(new[] { a, b });
            Assert.AreEqual(0, result.dismantled);
            Assert.AreEqual(2, result.skippedStorage);
            Assert.IsNotNull(equipment.Get(a));
            Assert.IsNotNull(equipment.Get(b));
        }

        [Test]
        public void SparePieces_ExcludeWornLockedAndHigherRarity()
        {
            string worn = Grant("rifle_r");
            equipment.Equip("marcus", worn);
            string locked = Grant("rifle_r");
            equipment.SetLocked(locked, true);
            string spareRare = Grant("rifle_r");
            string spareEpic = Grant("helmet_e");
            string mythic = Grant("rifle_m");

            List<string> spare = equipment.Spare(Rarity.Epic).Select(p => p.instanceId).ToList();
            CollectionAssert.AreEquivalent(new[] { spareRare, spareEpic }, spare);
            CollectionAssert.DoesNotContain(spare, worn);
            CollectionAssert.DoesNotContain(spare, locked);
            CollectionAssert.DoesNotContain(spare, mythic);
        }

        // ---------------------------------------------------------------- consistency

        [Test]
        public void Dismantling_ABagPiece_DoesNotChangeTheHeroStats()
        {
            string worn = Grant("rifle_r", 3);
            equipment.Equip("marcus", worn);
            HeroStats before = heroes.GetStats("marcus");
            long power = heroes.GetPower("marcus");

            Assert.AreEqual(EquipmentResult.Success, equipment.Dismantle(Grant("rifle_m", 9)));

            Assert.AreEqual(before.attack, heroes.GetStats("marcus").attack);
            Assert.AreEqual(power, heroes.GetPower("marcus"));
        }

        [Test]
        public void TheLock_SurvivesASave_AndOldSavesWithoutItLoadUnlocked()
        {
            string id = Grant("rifle_r", 2);
            equipment.SetLocked(id, true);
            PlayerData copy = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(world.Data));
            Assert.IsTrue(copy.equipment.Single(e => e.instanceId == id).locked);

            string legacy = JsonUtility.ToJson(new EquipmentInstanceData { instanceId = "x", definitionId = "rifle_r" }).Replace(",\"locked\":false", "");
            Assert.IsFalse(legacy.Contains("locked"));
            Assert.IsFalse(JsonUtility.FromJson<EquipmentInstanceData>(legacy).locked, "a save written before the lock existed means unlocked");
        }
    }
}

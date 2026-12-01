using System.Collections.Generic;
using System.Linq;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Inventory;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>
    /// 03.2.3 reward traceability on the shipped items: every item's known sources come from the systems that grant it, every source has text in both languages,
    /// and the items that only the starter gift can give are a recorded, shrinking list (a new source must remove the item from it).
    /// </summary>
    public sealed class ItemSourceTests
    {
        private ItemDatabase db;

        [SetUp]
        public void SetUp() => db = ItemDatabase.Load();

        private ItemDefinition Item(string id) => db.Get(id);

        [Test]
        public void PrintSources()
        {
            var sb = new System.Text.StringBuilder("ITEM SOURCES");
            sb.AppendLine();
            foreach (ItemDefinition item in db.definitions.OrderBy(i => i.itemId))
                sb.AppendLine($"{item.itemId,-26} starter {item.starterAmount,4}  -> " + (ItemSources.For(item).Count == 0 ? "(none)" : string.Join(", ", ItemSources.For(item))));
            TestContext.WriteLine(sb.ToString());
            Assert.Pass();
        }

        [Test]
        public void TheSourcesFollowTheSystemsThatGrantTheItem()
        {
            CollectionAssert.IsSupersetOf(ItemSources.For(Item("recruitment_ticket")), new[] { ItemSource.Shop, ItemSource.AllianceShop });
            foreach (ItemDefinition shard in db.definitions.Where(i => i.itemId.StartsWith("shard_")))
                CollectionAssert.Contains(ItemSources.For(shard), ItemSource.HeroDuplicate, shard.itemId);
            CollectionAssert.Contains(ItemSources.For(Item("scrap_metal")), ItemSource.FuelRun);
            CollectionAssert.Contains(ItemSources.For(Item("vehicle_part")), ItemSource.FuelRun);
            CollectionAssert.Contains(ItemSources.For(Item(Deadzone.Heroes.HeroProgressionService.AbilityBookId)), ItemSource.Quest);
            Assert.IsEmpty(ItemSources.For(null));
        }

        [Test]
        public void EveryShippedItem_CanBeObtained_ByAtLeastOneKnownSource()
        {
            var unobtainable = db.definitions.Where(i => ItemSources.For(i).Count == 0).Select(i => i.itemId).OrderBy(x => x).ToList();
            Assert.IsEmpty(unobtainable, "items nobody can get: " + string.Join(", ", unobtainable));
        }

        [Test]
        public void TheItemsOnlyTheStarterGiftGives_AreARecordedGap_NotAHiddenOne()
        {
            var starterOnly = db.definitions.Where(ItemSources.StarterOnly).Select(i => i.itemId).OrderBy(x => x).ToList();
            TestContext.WriteLine("starter-only items: " + string.Join(", ", starterOnly));
            // Known gap (03.2.3): resource packs, XP books and speed-ups have no regular source yet. When a source is added the item drops out of this list and the
            // list below must be updated, so the gap can only shrink on purpose.
            var recorded = new[]
            {
                "constr_speedup_15m", "constr_speedup_1h", "constr_speedup_1m", "constr_speedup_3h", "constr_speedup_5m", "constr_speedup_60m", "constr_speedup_8h",
                "general_speedup_15m", "general_speedup_1h", "general_speedup_1m", "general_speedup_3h", "general_speedup_5m", "general_speedup_8h",
                "research_speedup_15m", "research_speedup_1h", "research_speedup_1m", "research_speedup_3h", "research_speedup_5m", "research_speedup_8h",
                "training_speedup_15m", "training_speedup_1h", "training_speedup_1m", "training_speedup_3h", "training_speedup_5m", "training_speedup_8h",
                "res_food_1000", "res_food_5000", "res_fuel_1000", "res_fuel_5000", "res_gold_1000", "res_gold_5000",
                "res_steel_1000", "res_steel_5000", "res_wood_1000", "res_wood_5000",
                "xp_book_100", "xp_book_1000", "xp_book_500",
                // 2026-12-01 envanter spec: VIP puanları, rastgele kaynak/altın paketleri ve kilitli yer tutucular
                "vip_points_10", "vip_points_50", "vip_points_100", "vip_points_500", "vip_points_1000", "vip_points_2500",
                "respack_1k", "respack_10k", "respack_30k", "respack_50k", "respack_100k", "respack_1m",
                "gold_pack_10", "gold_pack_20", "gold_pack_50", "gold_pack_100",
                "officer_xp_100k", "officer_xp_1m",
                "token_elite", "token_epic", "token_legendary",
                "gather_wood_1h", "gather_wood_8h", "gather_wood_12h", "gather_wood_24h",
                "chest_shards_elite", "chest_shards_epic", "scrap",
                "energy_pack_500", "energy_pack_2500", "drone_chip", "tactical_transport",
                "barrier_8h", "barrier_12h", "barrier_24h", "territory_relocate", "dev_chest_small", "dev_chest_large"
            };
            CollectionAssert.IsSubsetOf(starterOnly, recorded.Concat(starterOnly.Where(i => !recorded.Contains(i) && Item(i).placeholder)).ToList(),
                "an item with only the starter gift is not on the recorded list: give it a source or record the gap");
            foreach (string id in recorded)
                if (Item(id) != null && !starterOnly.Contains(id))
                    Assert.Fail($"{id} now has another source: remove it from the recorded gap list");
        }

        [Test]
        public void EverySource_HasTextInBothLanguages()
        {
            Language previous = Loc.Current;
            try
            {
                foreach (Language language in new[] { Language.Turkish, Language.English })
                {
                    Loc.SetLanguage(language);
                    foreach (ItemSource source in System.Enum.GetValues(typeof(ItemSource)))
                    {
                        string key = ItemSources.KeyOf(source);
                        Assert.AreNotEqual(key, Loc.T(key), $"{key} in {language}");
                    }
                    Assert.AreNotEqual("inventory.sources", Loc.T("inventory.sources"));
                    Assert.AreNotEqual("inventory.sources.none", Loc.T("inventory.sources.none"));
                }
            }
            finally { Loc.SetLanguage(previous); }
        }
    }
}
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.Inventory;
using Deadzone.Heroes;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Creates the ItemDefinition assets and the ItemDatabase from a seed table (the only place item seeds live; at runtime everything
    /// is read from the assets). Re-running never overwrites existing assets, so hand edits survive; missing items are added.
    /// Items whose system does not exist yet are placeholders (asset name ends with _PH, effect None = cannot be used).
    /// </summary>
    internal static class ItemDataGenerator
    {
        public const string ItemFolder = EditorPaths.Root + "/ScriptableObjects/Items";
        public const string DatabaseAsset = EditorPaths.Resources + "/ItemDatabase.asset";

        private sealed class Seed
        {
            public string Id, NameKey;
            public ItemCategory Category;
            public Rarity Rarity;
            public ItemEffect Effect;
            public ResourceType Resource;
            public long Value;
            public int Starter;
            public bool Placeholder;
        }

        private static List<Seed> BuildSeeds()
        {
            var seeds = new List<Seed>();

            // Resource packs: 1.000 and 5.000 of every basic resource.
            foreach (ResourceType type in new[] { ResourceType.Food, ResourceType.Wood, ResourceType.Steel, ResourceType.Fuel, ResourceType.Gold })
            {
                string name = type.ToString().ToLowerInvariant();
                seeds.Add(new Seed { Id = $"res_{name}_1000", NameKey = "item.name.pack", Category = ItemCategory.ResourcePack, Rarity = Rarity.Common, Effect = ItemEffect.GrantResource, Resource = type, Value = 1000, Starter = 2 });
                seeds.Add(new Seed { Id = $"res_{name}_5000", NameKey = "item.name.pack", Category = ItemCategory.ResourcePack, Rarity = Rarity.Uncommon, Effect = ItemEffect.GrantResource, Resource = type, Value = 5000, Starter = 1 });
            }

            // Hero XP books.
            seeds.Add(new Seed { Id = "xp_book_100", NameKey = "item.name.xpbook", Category = ItemCategory.HeroXpBook, Rarity = Rarity.Common, Effect = ItemEffect.HeroExperience, Value = 100, Starter = 10 });
            seeds.Add(new Seed { Id = "xp_book_500", NameKey = "item.name.xpbook", Category = ItemCategory.HeroXpBook, Rarity = Rarity.Uncommon, Effect = ItemEffect.HeroExperience, Value = 500, Starter = 5 });
            seeds.Add(new Seed { Id = "xp_book_1000", NameKey = "item.name.xpbook", Category = ItemCategory.HeroXpBook, Rarity = Rarity.Rare, Effect = ItemEffect.HeroExperience, Value = 1000, Starter = 3 });

            // ---- Genel Hızlandırıcı: her kuyruğa uygulanır — 1dk / 5dk / 15dk / 1s / 3s / 8s
            foreach (var size in new[] { ("1m", 60L, Rarity.Common, 5), ("5m", 300L, Rarity.Uncommon, 3),
                                         ("15m", 900L, Rarity.Rare, 2), ("1h", 3600L, Rarity.Epic, 1),
                                         ("3h", 10800L, Rarity.Legendary, 0), ("8h", 28800L, Rarity.Legendary, 0) })
                seeds.Add(new Seed { Id = $"general_speedup_{size.Item1}", NameKey = "item.name.general",
                    Category = ItemCategory.GeneralSpeedup, Rarity = size.Item3,
                    Effect = ItemEffect.GeneralSpeedup, Value = size.Item2, Starter = size.Item4 });

            // ---- İnşaat / Araştırma / Eğitim hızlandırıcıları — 1dk / 5dk / 15dk / 1s / 3s / 8s
            foreach (var cat in new[] {
                (Category: ItemCategory.ConstructionSpeedup, Eff: ItemEffect.ConstructionSpeedup, Pfx: "constr",   Key: "item.name.construction"),
                (Category: ItemCategory.ResearchSpeedup,     Eff: ItemEffect.ResearchSpeedup,     Pfx: "research", Key: "item.name.research"),
                (Category: ItemCategory.TrainingSpeedup,     Eff: ItemEffect.TrainingSpeedup,     Pfx: "training", Key: "item.name.training"),
            })
            {
                foreach (var size in new[] { ("1m", 60L, Rarity.Common, 10), ("5m", 300L, Rarity.Uncommon, 5),
                                             ("15m", 900L, Rarity.Rare, 3), ("1h", 3600L, Rarity.Epic, 1),
                                             ("3h", 10800L, Rarity.Legendary, 0), ("8h", 28800L, Rarity.Legendary, 0) })
                    seeds.Add(new Seed { Id = $"{cat.Pfx}_speedup_{size.Item1}", NameKey = cat.Key, Category = cat.Category, Rarity = size.Item3,
                        Effect = cat.Eff, Value = size.Item2, Starter = size.Item4 });
            }
            // Legacy IDs (older save data) — same content, different names; kept so existing saves don't break
            seeds.Add(new Seed { Id = "constr_speedup_60m", NameKey = "item.name.construction", Category = ItemCategory.ConstructionSpeedup, Rarity = Rarity.Epic, Effect = ItemEffect.ConstructionSpeedup, Value = 3600, Starter = 0 });
            seeds.Add(new Seed { Id = "equip_rifle", NameKey = "item.name.equip_rifle", Category = ItemCategory.Equipment, Rarity = Rarity.Rare, Starter = 1, Placeholder = true });
            seeds.Add(new Seed { Id = "special_crate", NameKey = "item.name.special_crate", Category = ItemCategory.Special, Rarity = Rarity.Legendary, Starter = 1, Placeholder = true });
            seeds.Add(new Seed { Id = "scrap_metal", NameKey = "item.name.scrap_metal", Category = ItemCategory.Special, Rarity = Rarity.Common });
            seeds.Add(new Seed { Id = "vehicle_part", NameKey = "item.name.vehicle_part", Category = ItemCategory.Special, Rarity = Rarity.Uncommon });
            seeds.Add(new Seed { Id = HeroProgressionService.TicketId, NameKey = "recruit.ticket", Category = ItemCategory.RecruitmentTicket, Rarity = Rarity.Rare });
            seeds.Add(new Seed { Id = HeroProgressionService.AbilityBookId, NameKey = "item.name.ability_book", Category = ItemCategory.AbilityBook, Rarity = Rarity.Rare, Starter = 5 });
            var heroes = AssetDatabase.LoadAssetAtPath<HeroDatabase>(HeroDataGenerator.DatabaseAsset);
            if (heroes != null)
            {
                foreach (HeroDefinition hero in heroes.definitions)
                {
                    if (hero == null) continue;
                    seeds.Add(new Seed { Id = HeroProgressionService.ShardId(hero.heroId), NameKey = "recruit.shard." + hero.heroId,
                        Category = ItemCategory.HeroShard, Rarity = hero.rarity, Starter = hero.heroId == "marcus" ? 5 : 0 });
                }
            }
            return seeds;
        }

        public static string Generate()
        {
            EditorPaths.EnsureFolder(ItemFolder);
            EditorPaths.EnsureFolder(EditorPaths.Resources);

            var database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabaseAsset);
            bool newDatabase = database == null;
            if (newDatabase)
            {
                database = ScriptableObject.CreateInstance<ItemDatabase>();
                AssetDatabase.CreateAsset(database, DatabaseAsset);
            }

            int created = 0;
            int added = 0;
            foreach (Seed seed in BuildSeeds())
            {
                string path = $"{ItemFolder}/Item_{seed.Id}{(seed.Placeholder ? "_PH" : string.Empty)}.asset";
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (item == null)
                {
                    // Older saves may still point at a _PH asset that already uses the final itemId
                    // (e.g. research_speedup_5m_PH). Move and upgrade it instead of creating a duplicate id.
                    string oldPath = $"{ItemFolder}/Item_{seed.Id}_PH.asset";
                    var legacy = oldPath == path ? null : AssetDatabase.LoadAssetAtPath<ItemDefinition>(oldPath);
                    if (legacy != null)
                    {
                        string moveError = AssetDatabase.MoveAsset(oldPath, path);
                        if (!string.IsNullOrEmpty(moveError)) throw new System.InvalidOperationException(moveError);
                        item = legacy;
                        item.nameKey = seed.NameKey;
                        item.category = seed.Category;
                        item.rarity = seed.Rarity;
                        item.effect = seed.Effect;
                        item.effectResource = seed.Resource;
                        item.effectValue = seed.Value;
                        item.starterAmount = seed.Starter;
                        item.placeholder = seed.Placeholder;
                        EditorUtility.SetDirty(item);
                    }
                }
                if (item == null)
                {
                    item = ScriptableObject.CreateInstance<ItemDefinition>();
                    item.itemId = seed.Id;
                    item.nameKey = seed.NameKey;
                    item.category = seed.Category;
                    item.rarity = seed.Rarity;
                    item.maxStack = ItemDefinition.DefaultMaxStack;
                    item.effect = seed.Effect;
                    item.effectResource = seed.Resource;
                    item.effectValue = seed.Value;
                    item.starterAmount = seed.Starter;
                    item.placeholder = seed.Placeholder;
                    AssetDatabase.CreateAsset(item, path);
                    created++;
                }
                if (!database.definitions.Contains(item))
                {
                    database.definitions.Add(item);
                    added++;
                }
            }

            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            return $"Item data: {created} new item asset(s), {added} added to the database ({database.definitions.Count} total){(newDatabase ? ", database created" : string.Empty)}.";
        }

        public static string Validate(out bool ok)
        {
            var database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabaseAsset);
            if (database == null)
            {
                ok = false;
                return "ItemDatabase.asset missing (Tools > DEADZONE > Generate Item Data).";
            }
            List<string> problems = database.Validate();
            ok = problems.Count == 0;
            return ok ? $"Items OK ({database.definitions.Count} items)." : "Items: " + string.Join("; ", problems);
        }
    }
}

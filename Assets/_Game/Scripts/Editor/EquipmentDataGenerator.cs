using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.Equipment;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Creates the EquipmentConfig, the 12 EquipmentDefinition assets and the EquipmentDatabase from a seed table (the only place the
    /// seeds live; at runtime everything is read from the assets). Re-running never overwrites existing assets, so hand edits survive;
    /// missing pieces are added to the database.
    /// </summary>
    internal static class EquipmentDataGenerator
    {
        public const string Folder = EditorPaths.Root + "/ScriptableObjects/Equipment";
        public const string DatabaseAsset = EditorPaths.Resources + "/EquipmentDatabase.asset";
        public const string ConfigAsset = EditorPaths.Resources + "/EquipmentConfig.asset";

        private sealed class Seed
        {
            public string Id;
            public string SetId;
            public EquipmentSlot Slot;
            public Rarity Rarity;
            public int Attack, Defense, Health, Leadership, Power;
        }

        // Level 1 values (design seeds). Rarity R/SR/SSR/UR = Rare/Epic/Legendary/Mythic.
        private static readonly Seed[] Seeds =
        {
            new Seed { Id = "rifle_m4", SetId = "patrol", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Rare, Attack = 30 },
            new Seed { Id = "sniper_x9", SetId = "recon", Slot = EquipmentSlot.Weapon, Rarity = Rarity.Epic, Attack = 58, Leadership = 4, Power = 20 },
            new Seed { Id = "helmet_combat", SetId = "patrol", Slot = EquipmentSlot.Helmet, Rarity = Rarity.Rare, Defense = 12, Health = 120 },
            new Seed { Id = "helmet_tactical", SetId = "recon", Slot = EquipmentSlot.Helmet, Rarity = Rarity.Legendary, Defense = 28, Health = 260, Leadership = 8, Power = 50 },
            new Seed { Id = "vest_kevlar", SetId = "patrol", Slot = EquipmentSlot.Armor, Rarity = Rarity.Rare, Defense = 25, Health = 300 },
            new Seed { Id = "armor_titan", Slot = EquipmentSlot.Armor, Rarity = Rarity.Mythic, Defense = 70, Health = 800, Attack = 10, Power = 120 },
            new Seed { Id = "gloves_field", SetId = "patrol", Slot = EquipmentSlot.Gloves, Rarity = Rarity.Rare, Attack = 8, Defense = 8 },
            new Seed { Id = "gloves_assault", SetId = "recon", Slot = EquipmentSlot.Gloves, Rarity = Rarity.Epic, Attack = 20, Defense = 14, Power = 20 },
            new Seed { Id = "boots_patrol", SetId = "patrol", Slot = EquipmentSlot.Boots, Rarity = Rarity.Rare, Defense = 5, Health = 150, Leadership = 3 },
            new Seed { Id = "boots_recon", SetId = "recon", Slot = EquipmentSlot.Boots, Rarity = Rarity.Legendary, Attack = 10, Health = 300, Leadership = 8, Power = 50 },
            new Seed { Id = "radio_field", SetId = "recon", Slot = EquipmentSlot.Accessory, Rarity = Rarity.Epic, Leadership = 18, Power = 20 },
            new Seed { Id = "medal_valor", Slot = EquipmentSlot.Accessory, Rarity = Rarity.Mythic, Leadership = 40, Attack = 20, Health = 200, Power = 120 },
        };

        public static string Generate()
        {
            EditorPaths.EnsureFolder(Folder);
            EditorPaths.EnsureFolder(EditorPaths.Resources);

            var config = AssetDatabase.LoadAssetAtPath<EquipmentConfig>(ConfigAsset);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<EquipmentConfig>();
                AssetDatabase.CreateAsset(config, ConfigAsset);
            }

            var database = AssetDatabase.LoadAssetAtPath<EquipmentDatabase>(DatabaseAsset);
            bool newDatabase = database == null;
            if (newDatabase)
            {
                database = ScriptableObject.CreateInstance<EquipmentDatabase>();
                AssetDatabase.CreateAsset(database, DatabaseAsset);
            }
            if (database.config == null) database.config = config;

            int created = 0;
            int added = 0;
            foreach (Seed seed in Seeds)
            {
                string path = $"{Folder}/Equip_{seed.Id}_PH.asset";
                var piece = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(path);
                if (piece == null)
                {
                    piece = ScriptableObject.CreateInstance<EquipmentDefinition>();
                    piece.equipmentId = seed.Id;
                    piece.nameKey = "equip." + seed.Id;
                    piece.setId = seed.SetId;
                    piece.slot = seed.Slot;
                    piece.rarity = seed.Rarity;
                    piece.attack = seed.Attack;
                    piece.defense = seed.Defense;
                    piece.health = seed.Health;
                    piece.leadership = seed.Leadership;
                    piece.powerBonus = seed.Power;
                    piece.placeholder = true;
                    AssetDatabase.CreateAsset(piece, path);
                    created++;
                }
                if (!database.definitions.Contains(piece))
                {
                    database.definitions.Add(piece);
                    added++;
                }
            }

            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            return $"Equipment data: {created} new asset(s), {added} added to the database ({database.definitions.Count} total){(newDatabase ? ", database created" : string.Empty)}.";
        }

        public static string Validate(out bool ok)
        {
            var database = AssetDatabase.LoadAssetAtPath<EquipmentDatabase>(DatabaseAsset);
            if (database == null)
            {
                ok = false;
                return "EquipmentDatabase.asset missing (Tools > DEADZONE > Generate Equipment Data).";
            }
            List<string> problems = database.Validate();
            ok = problems.Count == 0;
            return ok ? $"Equipment OK ({database.definitions.Count} pieces)." : "Equipment: " + string.Join("; ", problems);
        }
    }
}

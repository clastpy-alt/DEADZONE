using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.Heroes;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Creates the HeroDefinition assets and the HeroDatabase from a seed table (the only place hero seeds live; at runtime
    /// everything is read from the assets). Re-running never overwrites existing assets, so hand edits survive; missing heroes
    /// are added to the database.
    /// </summary>
    internal static class HeroDataGenerator
    {
        public const string HeroFolder = EditorPaths.Root + "/ScriptableObjects/Heroes";
        public const string DatabaseAsset = EditorPaths.Resources + "/HeroDatabase.asset";
        private const string PortraitFolder = EditorPaths.Root + "/Art/Commanders/Portraits";

        private sealed class Seed
        {
            public string Id, Color;
            public HeroClass HeroClass;
            public Rarity Rarity;
            public int Attack, Defense, Health, Leadership;
            public float Growth;
            public bool StartsOwned = true;
            public HeroAbility[] Abilities = System.Array.Empty<HeroAbility>();
        }

        private static HeroAbility Active(string id, HeroAbilityEffect effect, float value, float duration, float cooldown, int stars = 1) =>
            new HeroAbility { abilityId = id, nameKey = "ability." + id, descKey = "ability." + id + ".desc", kind = HeroAbilityKind.Active, effect = effect, value = value, durationSeconds = duration, cooldownSeconds = cooldown, requiredStars = stars };

        private static HeroAbility Passive(string id, HeroAbilityEffect effect, float value, int stars = 1) =>
            new HeroAbility { abilityId = id, nameKey = "ability." + id, descKey = "ability." + id + ".desc", kind = HeroAbilityKind.Passive, effect = effect, value = value, requiredStars = stars };

        private static readonly Seed[] Seeds =
        {
            new Seed { Id = "marcus", HeroClass = HeroClass.InfantryCommander, Rarity = Rarity.Rare, Color = "#46604A",
                Attack = 62, Defense = 55, Health = 900, Leadership = 45, Growth = 0.05f,
                Abilities = new[] { Active("rally_cry", HeroAbilityEffect.AttackBoost, 15f, 30f, 90f), Passive("veteran", HeroAbilityEffect.LeadershipBoost, 10f, 2) } },
            new Seed { Id = "raven", HeroClass = HeroClass.Sniper, Rarity = Rarity.Epic, Color = "#4A5A7A",
                Attack = 95, Defense = 32, Health = 620, Leadership = 30, Growth = 0.055f,
                Abilities = new[] { Active("headshot", HeroAbilityEffect.DirectDamage, 250f, 0f, 60f), Passive("eagle_eye", HeroAbilityEffect.CriticalChance, 12f, 2) } },
            new Seed { Id = "viktor", HeroClass = HeroClass.HeavyWeapons, Rarity = Rarity.Legendary, Color = "#7A5A3A",
                Attack = 85, Defense = 70, Health = 1100, Leadership = 38, Growth = 0.06f,
                Abilities = new[] { Active("barrage", HeroAbilityEffect.AreaDamage, 180f, 0f, 75f), Passive("armor_plating", HeroAbilityEffect.DefenseBoost, 12f, 2) } },
            new Seed { Id = "nyx", HeroClass = HeroClass.Medic, Rarity = Rarity.Epic, Color = "#526650",
                Attack = 66, Defense = 84, Health = 1300, Leadership = 40, Growth = 0.055f, StartsOwned = false,
                Abilities = new[] { Active("nyx_triage", HeroAbilityEffect.HealthBoost, 15f, 20f, 70f), Passive("nyx_resolve", HeroAbilityEffect.DefenseBoost, 8f, 2) } },
            new Seed { Id = "engineer", HeroClass = HeroClass.Engineer, Rarity = Rarity.Legendary, Color = "#6F5D3F",
                Attack = 80, Defense = 95, Health = 1500, Leadership = 44, Growth = 0.06f, StartsOwned = false,
                Abilities = new[] { Active("engineer_reinforce", HeroAbilityEffect.DefenseBoost, 18f, 25f, 75f), Passive("engineer_support", HeroAbilityEffect.LeadershipBoost, 10f, 2) } },
            new Seed { Id = "mira", HeroClass = HeroClass.DroneOperator, Rarity = Rarity.Mythic, Color = "#4D6373",
                Attack = 160, Defense = 70, Health = 1050, Leadership = 44, Growth = 0.066f, StartsOwned = false,
                Abilities = new[] { Active("mira_scan", HeroAbilityEffect.AttackBoost, 20f, 25f, 75f), Passive("mira_watch", HeroAbilityEffect.CriticalChance, 12f, 2) } },
        };

        public static string Generate()
        {
            EditorPaths.EnsureFolder(HeroFolder);
            EditorPaths.EnsureFolder(EditorPaths.Resources);

            var database = AssetDatabase.LoadAssetAtPath<HeroDatabase>(DatabaseAsset);
            bool newDatabase = database == null;
            if (newDatabase)
            {
                database = ScriptableObject.CreateInstance<HeroDatabase>();
                AssetDatabase.CreateAsset(database, DatabaseAsset);
            }

            int created = 0;
            int added = 0;
            foreach (Seed seed in Seeds)
            {
                string path = $"{HeroFolder}/Hero_{seed.Id}.asset";
                var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(path);
                if (hero == null)
                {
                    hero = ScriptableObject.CreateInstance<HeroDefinition>();
                    hero.heroId = seed.Id;
                    hero.nameKey = "hero." + seed.Id;
                    hero.descKey = "hero." + seed.Id + ".desc";
                    hero.heroClass = seed.HeroClass;
                    hero.rarity = seed.Rarity;
                    hero.baseAttack = seed.Attack;
                    hero.baseDefense = seed.Defense;
                    hero.baseHealth = seed.Health;
                    hero.baseLeadership = seed.Leadership;
                    hero.levelGrowth = seed.Growth;
                    hero.starBonus = 0.2f;
                    hero.startsOwned = seed.StartsOwned;
                    ColorUtility.TryParseHtmlString(seed.Color, out Color color);
                    hero.portraitColor = color;
                    hero.abilities = new List<HeroAbility>(seed.Abilities);
                    AssetDatabase.CreateAsset(hero, path);
                    created++;
                }
                if (hero.portrait == null)
                {
                    hero.portrait = AssetDatabase.LoadAssetAtPath<Sprite>($"{PortraitFolder}/{seed.Id}_portrait.png");
                    if (hero.portrait != null) EditorUtility.SetDirty(hero);
                }
                if (hero.avatar == null)
                {
                    hero.avatar = AssetDatabase.LoadAssetAtPath<Sprite>($"{PortraitFolder}/{seed.Id}_avatar.png");
                    if (hero.avatar != null) EditorUtility.SetDirty(hero);
                }
                if (hero.modelPrefab == null)
                {
                    hero.modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EditorPaths.Root}/Prefabs/Commanders/{seed.Id}.prefab");
                    if (hero.modelPrefab != null) EditorUtility.SetDirty(hero);
                }
                if (!seed.StartsOwned && hero.abilities.Count == 0)
                {
                    hero.abilities.AddRange(seed.Abilities);
                    EditorUtility.SetDirty(hero);
                }
                if (!database.definitions.Contains(hero))
                {
                    database.definitions.Add(hero);
                    added++;
                }
            }

            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            return $"Hero data: {created} new hero asset(s), {added} added to the database ({database.definitions.Count} total){(newDatabase ? ", database created" : string.Empty)}.";
        }

        public static string Validate(out bool ok)
        {
            var database = AssetDatabase.LoadAssetAtPath<HeroDatabase>(DatabaseAsset);
            if (database == null)
            {
                ok = false;
                return "HeroDatabase.asset missing (Tools > DEADZONE > Generate Hero Data).";
            }
            List<string> problems = database.Validate();
            ok = problems.Count == 0;
            return ok ? $"Heroes OK ({database.definitions.Count} heroes)." : "Heroes: " + string.Join("; ", problems);
        }
    }
}

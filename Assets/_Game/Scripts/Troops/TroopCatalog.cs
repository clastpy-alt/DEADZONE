using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.SaveSystem;

namespace Deadzone.Troops
{
    /// <summary>
    /// Fixed troop data: 16 unit types x tiers 1-10, generated from a small base table so balance lives in one place.
    /// Only T1-T3 are active in the first release. Ids look like "recruit_t1".
    /// </summary>
    public static class TroopCatalog
    {
        public const int ActiveTiers = TroopDefinition.MaxTier;
        public const string EliteResearchId = "elite_doctrine";
        public const int EliteResearchLevel = 3;

        // PHASE 05.5: unlock table per tier (index = tier - 1). T10 needs Headquarters 30+, a level 34 training building and the Elite Doctrine research.
        private static readonly int[] BuildingLevels = { 1, 5, 10, 13, 16, 20, 24, 28, 31, 34 };
        private static readonly int[] HeadquartersLevels = { 1, 3, 8, 12, 16, 20, 24, 27, 29, 30 };

        private struct Seed
        {
            public string Id; public TroopBranch Branch;
            public int Attack, Defense, Health, Carry; public float Speed; public int TrainSeconds; public int Food, Steel, Fuel;
        }

        private static readonly Seed[] Seeds =
        {
            new Seed { Id = "recruit", Branch = TroopBranch.Infantry, Attack = 10, Defense = 8, Health = 100, Carry = 20, Speed = 3.0f, TrainSeconds = 10, Food = 40, Steel = 10 },
            new Seed { Id = "assault_infantry", Branch = TroopBranch.Infantry, Attack = 16, Defense = 9, Health = 110, Carry = 18, Speed = 3.2f, TrainSeconds = 14, Food = 50, Steel = 20 },
            new Seed { Id = "heavy_infantry", Branch = TroopBranch.Infantry, Attack = 12, Defense = 18, Health = 160, Carry = 14, Speed = 2.6f, TrainSeconds = 18, Food = 60, Steel = 35 },
            new Seed { Id = "elite_infantry", Branch = TroopBranch.Infantry, Attack = 22, Defense = 14, Health = 140, Carry = 16, Speed = 3.3f, TrainSeconds = 24, Food = 80, Steel = 50 },
            new Seed { Id = "light_tank", Branch = TroopBranch.Tank, Attack = 30, Defense = 24, Health = 320, Carry = 40, Speed = 4.0f, TrainSeconds = 40, Steel = 90, Fuel = 30 },
            new Seed { Id = "medium_tank", Branch = TroopBranch.Tank, Attack = 40, Defense = 34, Health = 440, Carry = 45, Speed = 3.6f, TrainSeconds = 55, Steel = 130, Fuel = 45 },
            new Seed { Id = "heavy_tank", Branch = TroopBranch.Tank, Attack = 52, Defense = 52, Health = 640, Carry = 50, Speed = 3.0f, TrainSeconds = 75, Steel = 190, Fuel = 65 },
            new Seed { Id = "advanced_tank", Branch = TroopBranch.Tank, Attack = 70, Defense = 60, Health = 760, Carry = 55, Speed = 3.4f, TrainSeconds = 100, Steel = 260, Fuel = 90 },
            new Seed { Id = "scout_helicopter", Branch = TroopBranch.Aircraft, Attack = 18, Defense = 10, Health = 180, Carry = 30, Speed = 8.0f, TrainSeconds = 45, Steel = 100, Fuel = 60 },
            new Seed { Id = "attack_helicopter", Branch = TroopBranch.Aircraft, Attack = 48, Defense = 20, Health = 300, Carry = 35, Speed = 7.0f, TrainSeconds = 70, Steel = 160, Fuel = 90 },
            new Seed { Id = "fighter_aircraft", Branch = TroopBranch.Aircraft, Attack = 62, Defense = 24, Health = 340, Carry = 25, Speed = 10.0f, TrainSeconds = 90, Steel = 210, Fuel = 120 },
            new Seed { Id = "combat_drone", Branch = TroopBranch.Aircraft, Attack = 34, Defense = 12, Health = 160, Carry = 10, Speed = 9.0f, TrainSeconds = 50, Steel = 120, Fuel = 70 },
            new Seed { Id = "artillery", Branch = TroopBranch.Support, Attack = 60, Defense = 8, Health = 150, Carry = 10, Speed = 2.0f, TrainSeconds = 60, Steel = 140, Fuel = 40 },
            new Seed { Id = "medical_unit", Branch = TroopBranch.Support, Attack = 4, Defense = 14, Health = 220, Carry = 20, Speed = 3.0f, TrainSeconds = 30, Food = 70, Steel = 40 },
            new Seed { Id = "engineering_unit", Branch = TroopBranch.Support, Attack = 8, Defense = 16, Health = 200, Carry = 40, Speed = 2.8f, TrainSeconds = 35, Food = 50, Steel = 70 },
            new Seed { Id = "logistics_unit", Branch = TroopBranch.Support, Attack = 3, Defense = 12, Health = 190, Carry = 120, Speed = 3.4f, TrainSeconds = 30, Food = 60, Steel = 50, Fuel = 20 }
        };

        private static List<TroopDefinition> all;
        private static Dictionary<string, TroopDefinition> index;

        public static IReadOnlyList<TroopDefinition> All { get { Ensure(); return all; } }

        public static TroopDefinition Get(string troopId)
        {
            Ensure();
            if (string.IsNullOrEmpty(troopId)) return null;
            index.TryGetValue(troopId, out TroopDefinition definition);
            return definition;
        }

        public static string IdFor(string unitId, int tier) => unitId + "_t" + tier;

        public static TroopDefinition Next(TroopDefinition definition) =>
            definition == null || definition.tier >= TroopDefinition.MaxTier ? null : Get(IdFor(definition.unitId, definition.tier + 1));

        public static BuildingType BuildingFor(TroopBranch branch)
        {
            switch (branch)
            {
                case TroopBranch.Tank: return BuildingType.TankFactory;
                case TroopBranch.Aircraft: return BuildingType.AirBase;
                default: return BuildingType.Barracks;
            }
        }

        /// <summary>Stat multiplier per tier: x1.8 per step (T1 = 1.0).</summary>
        public static float TierMultiplier(int tier) => (float)Math.Pow(1.8, tier - 1);

        /// <summary>Building level needed per tier (T1 1, T2 5, T3 10, then +5).</summary>
        public static int RequiredBuildingLevel(int tier) => BuildingLevels[Math.Max(1, Math.Min(TroopDefinition.MaxTier, tier)) - 1];

        public static int RequiredHeadquarters(int tier) => HeadquartersLevels[Math.Max(1, Math.Min(TroopDefinition.MaxTier, tier)) - 1];

        /// <summary>Power per unit: attack*2 + defense + health/10.</summary>
        public static long PowerOf(long attack, long defense, long health) => attack * 2 + defense + health / 10;

        private static void Ensure()
        {
            if (all != null) return;
            all = new List<TroopDefinition>();
            index = new Dictionary<string, TroopDefinition>();
            foreach (Seed seed in Seeds)
            {
                for (int tier = 1; tier <= TroopDefinition.MaxTier; tier++)
                {
                    float m = TierMultiplier(tier);
                    long attack = (long)Math.Round(seed.Attack * m);
                    long defense = (long)Math.Round(seed.Defense * m);
                    long health = (long)Math.Round(seed.Health * m);
                    var definition = new TroopDefinition
                    {
                        troopId = IdFor(seed.Id, tier),
                        unitId = seed.Id,
                        branch = seed.Branch,
                        tier = tier,
                        nameKey = "troop." + seed.Id,
                        attack = attack,
                        defense = defense,
                        health = health,
                        trainSeconds = (long)Math.Round(seed.TrainSeconds * Math.Pow(1.6, tier - 1)),
                        carryCapacity = (int)Math.Round(seed.Carry * (1 + 0.25 * (tier - 1))),
                        moveSpeed = seed.Speed,
                        combatPower = PowerOf(attack, defense, health),
                        requiredBuildingLevel = RequiredBuildingLevel(tier),
                        requiredHeadquarters = RequiredHeadquarters(tier),
                        requiredResearchId = tier == TroopDefinition.MaxTier ? EliteResearchId : null,
                        requiredResearchLevel = tier == TroopDefinition.MaxTier ? EliteResearchLevel : 0,
                        active = true
                    };
                    AddCost(definition, ResourceType.Food, seed.Food, m);
                    AddCost(definition, ResourceType.Steel, seed.Steel, m);
                    AddCost(definition, ResourceType.Fuel, seed.Fuel, m);
                    all.Add(definition);
                    index[definition.troopId] = definition;
                }
            }
        }

        private static void AddCost(TroopDefinition definition, ResourceType type, int baseAmount, float multiplier)
        {
            if (baseAmount > 0) definition.cost.Add(new ResourceAmount { type = type, amount = (long)Math.Round(baseAmount * multiplier) });
        }
    }
}

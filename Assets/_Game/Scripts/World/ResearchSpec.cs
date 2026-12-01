using System.Collections.Generic;

namespace Deadzone.World
{
    /// <summary>
    /// Research catalog from the 2026-12-01 spec: five branches (Economy 15, Military 20, Construction 12,
    /// Defense 15, Seasonal 10). Every entry uses an effect the game already applies, so no bonus is cosmetic.
    /// </summary>
    public static class ResearchSpec
    {
        private static ResearchDefinition T(string id, ResearchCategory category, ResearchEffect effect, float percent,
            int tier, int maxLevel, string prereq = null, int prereqLevel = 0, string second = null, int secondLevel = 0)
        {
            var definition = new ResearchDefinition
            {
                techId = id,
                category = category,
                effect = effect,
                percentPerLevel = percent,
                tier = tier,
                maxLevel = maxLevel,
                prerequisiteId = prereq,
                prerequisiteLevel = prereqLevel
            };
            if (!string.IsNullOrEmpty(second))
                definition.requirements = new List<ResearchRequirement> { new ResearchRequirement { techId = second, level = secondLevel } };
            return definition;
        }

        public static List<ResearchDefinition> Build()
        {
            var list = new List<ResearchDefinition>();

            // ---------------------------------------------------------------- Ekonomi (15)
            list.Add(T("eco_food_prod", ResearchCategory.Economy, ResearchEffect.ProductionSpeed, 2f, 1, 15));
            list.Add(T("eco_steel_prod", ResearchCategory.Economy, ResearchEffect.ProductionSpeed, 2f, 1, 15, "eco_food_prod", 2));
            list.Add(T("eco_fuel_prod", ResearchCategory.Economy, ResearchEffect.ProductionSpeed, 2f, 2, 15, "eco_steel_prod", 2));
            list.Add(T("eco_gold_prod", ResearchCategory.Economy, ResearchEffect.ProductionSpeed, 2f, 2, 15, "eco_fuel_prod", 2));
            list.Add(T("eco_gather", ResearchCategory.Economy, ResearchEffect.GatherSpeed, 1.5f, 1, 20));
            list.Add(T("eco_gather_food", ResearchCategory.Economy, ResearchEffect.GatherSpeed, 1.5f, 1, 15, "eco_gather", 2));
            list.Add(T("eco_gather_steel", ResearchCategory.Economy, ResearchEffect.GatherSpeed, 1.5f, 1, 15, "eco_gather", 2));
            list.Add(T("eco_gather_fuel", ResearchCategory.Economy, ResearchEffect.GatherSpeed, 1.5f, 2, 15, "eco_gather", 3));
            list.Add(T("eco_gather_gold", ResearchCategory.Economy, ResearchEffect.GatherSpeed, 1.5f, 2, 15, "eco_gather", 3));
            list.Add(T("eco_storage", ResearchCategory.Economy, ResearchEffect.StorageCapacity, 3f, 2, 15, "eco_food_prod", 2));
            list.Add(T("eco_protection", ResearchCategory.Economy, ResearchEffect.RewardBonus, 2f, 3, 10, "eco_storage", 3));
            list.Add(T("eco_carry", ResearchCategory.Economy, ResearchEffect.CarryCapacity, 2f, 2, 15, "eco_storage", 2));
            list.Add(T("eco_efficiency", ResearchCategory.Economy, ResearchEffect.ProductionSpeed, 1.5f, 3, 15, "eco_gold_prod", 2, "eco_carry", 2));
            list.Add(T("eco_research_value", ResearchCategory.Economy, ResearchEffect.ResearchSpeed, 2f, 2, 10, "eco_storage", 2));
            list.Add(T("eco_industry", ResearchCategory.Economy, ResearchEffect.ProductionSpeed, 2f, 3, 15, "eco_efficiency", 3));

            // ---------------------------------------------------------------- Askerî (20)
            list.Add(T("mil_inf_attack", ResearchCategory.Infantry, ResearchEffect.InfantryAttack, 1f, 1, 20));
            list.Add(T("mil_inf_defense", ResearchCategory.Infantry, ResearchEffect.TroopDefense, 1f, 1, 20, "mil_inf_attack", 2));
            list.Add(T("mil_inf_health", ResearchCategory.Infantry, ResearchEffect.TroopHealth, 1f, 1, 20, "mil_inf_defense", 2));
            list.Add(T("mil_sniper_attack", ResearchCategory.Infantry, ResearchEffect.CriticalChance, 1f, 2, 15, "mil_inf_attack", 3));
            list.Add(T("mil_sniper_defense", ResearchCategory.Infantry, ResearchEffect.TroopDefense, 1f, 2, 15, "mil_sniper_attack", 2));
            list.Add(T("mil_sniper_health", ResearchCategory.Infantry, ResearchEffect.TroopHealth, 1f, 2, 15, "mil_sniper_defense", 2));
            list.Add(T("mil_armor_attack", ResearchCategory.ArmoredForces, ResearchEffect.ArmorAttack, 1f, 2, 20, "mil_inf_defense", 2));
            list.Add(T("mil_armor_defense", ResearchCategory.ArmoredForces, ResearchEffect.TroopDefense, 1f, 2, 20, "mil_armor_attack", 2));
            list.Add(T("mil_armor_health", ResearchCategory.ArmoredForces, ResearchEffect.TroopHealth, 1f, 2, 20, "mil_armor_defense", 2));
            list.Add(T("mil_army_attack", ResearchCategory.MilitaryTech, ResearchEffect.TroopAttack, 1f, 1, 20));
            list.Add(T("mil_army_defense", ResearchCategory.MilitaryTech, ResearchEffect.TroopDefense, 1f, 1, 20, "mil_army_attack", 2));
            list.Add(T("mil_army_health", ResearchCategory.MilitaryTech, ResearchEffect.TroopHealth, 1f, 1, 20, "mil_army_defense", 2));
            list.Add(T("mil_training_speed", ResearchCategory.MilitaryTech, ResearchEffect.TrainingSpeed, 2f, 1, 15));
            list.Add(T("mil_training_capacity", ResearchCategory.MilitaryTech, ResearchEffect.CarryCapacity, 1f, 2, 15, "mil_training_speed", 2));
            list.Add(T("mil_training_cost", ResearchCategory.MilitaryTech, ResearchEffect.TrainingSpeed, 1.5f, 2, 15, "mil_training_capacity", 2));
            list.Add(T("mil_march_speed", ResearchCategory.SpecialOperations, ResearchEffect.MarchSpeed, 1f, 2, 20));
            list.Add(T("mil_unit_capacity", ResearchCategory.SpecialOperations, ResearchEffect.CarryCapacity, 1f, 2, 15, "mil_march_speed", 2));
            list.Add(T("mil_tactics", ResearchCategory.TacticalSuperiority, ResearchEffect.CriticalChance, 1f, 3, 15, "mil_army_health", 3));
            list.Add(T("mil_zombie_expert", ResearchCategory.MilitaryTech, ResearchEffect.TroopAttack, 1.5f, 3, 15, "mil_tactics", 2));
            list.Add(T("mil_elite_doctrine", ResearchCategory.MilitaryTech, ResearchEffect.TroopAttack, 1f, 3, 15, "mil_zombie_expert", 3, "mil_tactics", 3));

            // ---------------------------------------------------------------- İnşaat (12)
            list.Add(T("con_basic_engineering", ResearchCategory.Foundations, ResearchEffect.ConstructionSpeed, 2f, 1, 15));
            list.Add(T("con_advanced_engineering", ResearchCategory.Foundations, ResearchEffect.ConstructionSpeed, 2f, 2, 15, "con_basic_engineering", 3));
            list.Add(T("con_speed_1", ResearchCategory.Foundations, ResearchEffect.ConstructionSpeed, 3f, 1, 10));
            list.Add(T("con_speed_2", ResearchCategory.Foundations, ResearchEffect.ConstructionSpeed, 3f, 2, 10, "con_speed_1", 3));
            list.Add(T("con_speed_3", ResearchCategory.Foundations, ResearchEffect.ConstructionSpeed, 3f, 3, 10, "con_speed_2", 3));
            list.Add(T("con_resource_efficiency", ResearchCategory.Foundations, ResearchEffect.StorageCapacity, 2f, 2, 10, "con_basic_engineering", 2));
            list.Add(T("con_materials", ResearchCategory.Foundations, ResearchEffect.ConstructionSpeed, 2f, 2, 15, "con_basic_engineering", 2));
            list.Add(T("con_automation", ResearchCategory.Foundations, ResearchEffect.ConstructionSpeed, 2f, 3, 15, "con_materials", 3));
            list.Add(T("con_durability", ResearchCategory.Foundations, ResearchEffect.TroopDefense, 1f, 2, 15, "con_materials", 2));
            list.Add(T("con_base_expertise", ResearchCategory.Foundations, ResearchEffect.ConstructionSpeed, 2f, 3, 15, "con_advanced_engineering", 2));
            list.Add(T("con_rebuild", ResearchCategory.Foundations, ResearchEffect.ConstructionSpeed, 3f, 3, 10, "con_automation", 2));
            list.Add(T("con_master_engineering", ResearchCategory.Foundations, ResearchEffect.ConstructionSpeed, 2f, 3, 15, "con_base_expertise", 3, "con_rebuild", 2));

            // ---------------------------------------------------------------- Savunma (15)
            list.Add(T("def_wall", ResearchCategory.BiologicalDefense, ResearchEffect.TroopDefense, 1f, 1, 15));
            list.Add(T("def_concrete", ResearchCategory.BiologicalDefense, ResearchEffect.TroopDefense, 1f, 2, 15, "def_wall", 3));
            list.Add(T("def_steel", ResearchCategory.BiologicalDefense, ResearchEffect.TroopDefense, 1f, 2, 15, "def_concrete", 2));
            list.Add(T("def_surveillance", ResearchCategory.BiologicalDefense, ResearchEffect.CriticalChance, 1f, 2, 10, "def_wall", 2));
            list.Add(T("def_early_warning", ResearchCategory.BiologicalDefense, ResearchEffect.RewardBonus, 1f, 2, 10, "def_surveillance", 2));
            list.Add(T("def_tower_attack", ResearchCategory.BiologicalDefense, ResearchEffect.TroopAttack, 1f, 2, 15, "def_surveillance", 2));
            list.Add(T("def_tower_health", ResearchCategory.BiologicalDefense, ResearchEffect.TroopHealth, 1f, 3, 15, "def_tower_attack", 2));
            list.Add(T("def_garrison_attack", ResearchCategory.BiologicalDefense, ResearchEffect.TroopAttack, 1f, 2, 15, "def_concrete", 2));
            list.Add(T("def_garrison_defense", ResearchCategory.BiologicalDefense, ResearchEffect.TroopDefense, 1f, 3, 15, "def_garrison_attack", 2));
            list.Add(T("def_garrison_health", ResearchCategory.BiologicalDefense, ResearchEffect.TroopHealth, 1f, 3, 15, "def_garrison_defense", 2));
            list.Add(T("def_hospital_capacity", ResearchCategory.BiologicalDefense, ResearchEffect.HealingSpeed, 2f, 2, 15));
            list.Add(T("def_healing_speed", ResearchCategory.BiologicalDefense, ResearchEffect.HealingSpeed, 2f, 3, 15, "def_hospital_capacity", 2));
            list.Add(T("def_healing_cost", ResearchCategory.BiologicalDefense, ResearchEffect.HealingSpeed, 1.5f, 3, 15, "def_healing_speed", 2));
            list.Add(T("def_horde_defense", ResearchCategory.BiologicalDefense, ResearchEffect.BioDefense, 2f, 3, 15, "def_garrison_health", 2));
            list.Add(T("def_fortress_doctrine", ResearchCategory.BiologicalDefense, ResearchEffect.BioDefense, 1.5f, 3, 15, "def_horde_defense", 2, "def_tower_health", 2));

            // ---------------------------------------------------------------- Sezon 1 (10)
            list.Add(T("season_virus_resistance", ResearchCategory.Seasonal, ResearchEffect.BioDefense, 2f, 1, 10));
            list.Add(T("season_infected_expert", ResearchCategory.Seasonal, ResearchEffect.TroopAttack, 1f, 1, 10, "season_virus_resistance", 2));
            list.Add(T("season_mutant_hunter", ResearchCategory.Seasonal, ResearchEffect.CriticalChance, 1f, 2, 10, "season_infected_expert", 2));
            list.Add(T("season_bio_protection", ResearchCategory.Seasonal, ResearchEffect.BioDefense, 1.5f, 2, 10, "season_virus_resistance", 3));
            list.Add(T("season_outbreak", ResearchCategory.Seasonal, ResearchEffect.ResearchSpeed, 2f, 2, 10, "season_bio_protection", 2));
            list.Add(T("season_resource", ResearchCategory.Seasonal, ResearchEffect.ProductionSpeed, 2f, 2, 10, "season_outbreak", 2));
            list.Add(T("season_army_power", ResearchCategory.Seasonal, ResearchEffect.TroopAttack, 1f, 2, 10, "season_mutant_hunter", 2));
            list.Add(T("season_quarantine", ResearchCategory.Seasonal, ResearchEffect.TroopDefense, 1f, 3, 10, "season_bio_protection", 3));
            list.Add(T("season_antiviral", ResearchCategory.Seasonal, ResearchEffect.BioDefense, 2f, 3, 10, "season_quarantine", 2));
            list.Add(T("season_war_doctrine", ResearchCategory.Seasonal, ResearchEffect.TroopDefense, 1f, 3, 10, "season_army_power", 2, "season_antiviral", 2));

            return list;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.Equipment
{
    /// <summary>All equipment definitions plus the central config. Loaded from Resources/EquipmentDatabase.</summary>
    [CreateAssetMenu(menuName = "DEADZONE/Equipment Database", fileName = "EquipmentDatabase")]
    public sealed class EquipmentDatabase : ScriptableObject
    {
        public const string ResourcesName = "EquipmentDatabase";

        public EquipmentConfig config;
        public List<EquipmentDefinition> definitions = new List<EquipmentDefinition>();

        private Dictionary<string, EquipmentDefinition> index;
        private EquipmentConfig fallbackConfig;

        /// <summary>The configured balance data (defaults when none is assigned).</summary>
        public EquipmentConfig Config
        {
            get
            {
                if (config != null) return config;
                if (fallbackConfig == null) fallbackConfig = CreateInstance<EquipmentConfig>();
                return fallbackConfig;
            }
        }

        public EquipmentDefinition Get(string equipmentId)
        {
            if (string.IsNullOrEmpty(equipmentId)) return null;
            if (index == null || index.Count != definitions.Count) Rebuild();
            index.TryGetValue(equipmentId, out EquipmentDefinition definition);
            return definition;
        }

        public void Rebuild()
        {
            index = new Dictionary<string, EquipmentDefinition>();
            foreach (EquipmentDefinition definition in definitions)
            {
                if (definition != null && !string.IsNullOrEmpty(definition.equipmentId)) index[definition.equipmentId] = definition;
            }
        }

        public static EquipmentDatabase Load()
        {
            EquipmentDatabase database = Resources.Load<EquipmentDatabase>(ResourcesName);
            if (database == null)
            {
                Debug.LogWarning("[EquipmentDatabase] Resources/EquipmentDatabase not found. Run Tools > DEADZONE > Generate Equipment Data.");
                database = CreateInstance<EquipmentDatabase>();
            }
            return database;
        }

        /// <summary>One message per data problem; empty means valid.</summary>
        public List<string> Validate()
        {
            var problems = new List<string>(Config.Validate());
            var ids = new HashSet<string>();
            foreach (EquipmentDefinition item in definitions)
            {
                if (item == null) { problems.Add("null equipment entry"); continue; }
                if (string.IsNullOrEmpty(item.equipmentId)) { problems.Add($"{item.name}: empty equipmentId"); continue; }
                if (!ids.Add(item.equipmentId)) problems.Add($"{item.equipmentId}: duplicate equipmentId");
                if (string.IsNullOrEmpty(item.nameKey)) problems.Add($"{item.equipmentId}: no nameKey");
                if (item.rarity < Deadzone.Data.Rarity.Rare) problems.Add($"{item.equipmentId}: rarity must be R, SR, SSR or UR");
                if (item.attack < 0 || item.defense < 0 || item.health < 0 || item.leadership < 0 || item.powerBonus < 0) problems.Add($"{item.equipmentId}: negative bonus");
                if (item.attack + item.defense + item.health + item.leadership + item.powerBonus <= 0) problems.Add($"{item.equipmentId}: no bonus at all");
                if (!string.IsNullOrEmpty(item.setId) && Config.GetSet(item.setId) == null) problems.Add($"{item.equipmentId}: unknown set '{item.setId}'");
            }

            // A set can only reach a step if enough pieces of different slots exist for it (a hero wears one piece per slot).
            if (Config.sets != null)
                foreach (EquipmentConfig.EquipmentSet set in Config.sets)
                {
                    if (set == null || set.tiers == null || set.tiers.Count == 0) continue;
                    var slots = new HashSet<EquipmentSlot>();
                    foreach (EquipmentDefinition item in definitions) if (item != null && item.setId == set.setId) slots.Add(item.slot);
                    int top = 0;
                    foreach (EquipmentConfig.SetTier tier in set.tiers) if (tier != null) top = System.Math.Max(top, tier.pieces);
                    if (slots.Count > 0 && slots.Count < top) problems.Add($"set {set.setId}: its top step needs {top} pieces but only {slots.Count} slots have one");
                }
            return problems;
        }
    }
}

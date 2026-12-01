using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.Inventory
{
    /// <summary>All item definitions. Loaded from Resources/ItemDatabase.</summary>
    [CreateAssetMenu(menuName = "DEADZONE/Item Database", fileName = "ItemDatabase")]
    public sealed class ItemDatabase : ScriptableObject
    {
        public const string ResourcesName = "ItemDatabase";

        public List<ItemDefinition> definitions = new List<ItemDefinition>();

        private Dictionary<string, ItemDefinition> index;

        public ItemDefinition Get(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            if (index == null || index.Count != definitions.Count) Rebuild();
            index.TryGetValue(itemId, out ItemDefinition definition);
            return definition;
        }

        public void Rebuild()
        {
            index = new Dictionary<string, ItemDefinition>();
            foreach (ItemDefinition definition in definitions)
            {
                if (definition != null && !string.IsNullOrEmpty(definition.itemId)) index[definition.itemId] = definition;
            }
        }

        public static ItemDatabase Load()
        {
            ItemDatabase database = Resources.Load<ItemDatabase>(ResourcesName);
            if (database == null)
            {
                Debug.LogWarning("[ItemDatabase] Resources/ItemDatabase not found. Run Tools > DEADZONE > Generate Item Data.");
                database = CreateInstance<ItemDatabase>();
            }
            return database;
        }

        /// <summary>One message per data problem; empty means valid. Used by tests and Tools > DEADZONE > Validate Items.</summary>
        public List<string> Validate()
        {
            var problems = new List<string>();
            var ids = new HashSet<string>();
            foreach (ItemDefinition item in definitions)
            {
                if (item == null) { problems.Add("null item entry"); continue; }
                if (string.IsNullOrEmpty(item.itemId)) { problems.Add($"{item.name}: empty itemId"); continue; }
                if (!ids.Add(item.itemId)) problems.Add($"{item.itemId}: duplicate itemId");
                if (string.IsNullOrEmpty(item.nameKey)) problems.Add($"{item.itemId}: no nameKey");
                if (item.maxStack < 1) problems.Add($"{item.itemId}: maxStack must be at least 1");
                if (item.starterAmount < 0 || item.starterAmount > item.maxStack) problems.Add($"{item.itemId}: starterAmount out of range");
                if (item.IsUsable && item.effectValue <= 0) problems.Add($"{item.itemId}: a usable item needs a positive effectValue");
                if (item.effect == ItemEffect.GrantResource && item.category != ItemCategory.ResourcePack) problems.Add($"{item.itemId}: resource effect outside ResourcePack");
                if (item.effect == ItemEffect.HeroExperience && item.category != ItemCategory.HeroXpBook) problems.Add($"{item.itemId}: XP effect outside HeroXpBook");
                if (item.effect == ItemEffect.ConstructionSpeedup && item.category != ItemCategory.ConstructionSpeedup) problems.Add($"{item.itemId}: speedup effect outside ConstructionSpeedup");
                if (item.effect == ItemEffect.ResearchSpeedup && item.category != ItemCategory.ResearchSpeedup) problems.Add($"{item.itemId}: research speedup effect outside ResearchSpeedup");
                if (item.effect == ItemEffect.TrainingSpeedup && item.category != ItemCategory.TrainingSpeedup) problems.Add($"{item.itemId}: training speedup effect outside TrainingSpeedup");
                if (item.effect == ItemEffect.GeneralSpeedup && item.category != ItemCategory.GeneralSpeedup) problems.Add($"{item.itemId}: general speedup effect outside GeneralSpeedup");
            }
            return problems;
        }
    }
}

using System.Collections.Generic;

namespace Deadzone.Inventory
{
    /// <summary>
    /// Inventory page grouping from the 2026-12-01 spec: the filter chips show pages, not raw categories.
    /// Order matters: it is the order the player sees.
    /// </summary>
    public static class InventoryPages
    {
        public const int Resource = 0;
        public const int Vip = 1;
        public const int Officer = 2;
        public const int Speedup = 3;
        public const int Boost = 4;
        public const int Shard = 5;
        public const int Special = 6;
        public const int Count = 7;

        public static string KeyOf(int page) => page switch
        {
            Resource => "inventory.page.resource",
            Vip => "inventory.page.vip",
            Officer => "inventory.page.officer",
            Speedup => "inventory.page.speedup",
            Boost => "inventory.page.boost",
            Shard => "inventory.page.shard",
            _ => "inventory.page.special"
        };

        public static int PageOf(ItemCategory category) => category switch
        {
            ItemCategory.ResourcePack => Resource,
            ItemCategory.VipPoints => Vip,
            ItemCategory.HeroXpBook => Officer,
            ItemCategory.OfficerXp => Officer,
            ItemCategory.CommanderToken => Officer,
            ItemCategory.ConstructionSpeedup => Speedup,
            ItemCategory.ResearchSpeedup => Speedup,
            ItemCategory.TrainingSpeedup => Speedup,
            ItemCategory.GeneralSpeedup => Speedup,
            ItemCategory.GatherBoost => Boost,
            ItemCategory.HeroShard => Shard,
            ItemCategory.ShardChest => Shard,
            ItemCategory.Scrap => Shard,
            ItemCategory.Equipment => Shard,
            _ => Special
        };

        public static bool Contains(int page, ItemCategory category) => PageOf(category) == page;

        public static IEnumerable<int> All()
        {
            for (int page = 0; page < Count; page++) yield return page;
        }
    }
}

using System.Collections.Generic;
using Deadzone.Alliance;
using Deadzone.Shop;
using Deadzone.World;

namespace Deadzone.Inventory
{
    /// <summary>Where an item can come from in the game as it ships. Explicit values; the text key is "item.source.&lt;name&gt;".</summary>
    public enum ItemSource
    {
        Starter = 0,
        Shop = 1,
        AllianceShop = 2,
        HeroDuplicate = 3,
        FuelRun = 4,
        Quest = 5
    }

    /// <summary>
    /// 03.2.3 reward traceability: the known sources of an item, read from the systems that actually grant it (the starter amount in the item data, shop products,
    /// the alliance shop, duplicate hero pulls, fuel runs) so the list cannot drift from the code. An item with only the starter gift has no way to get more yet,
    /// and the inventory says so instead of hiding it.
    /// </summary>
    public static class ItemSources
    {
        private const string ShardPrefix = "shard_";

        public static List<ItemSource> For(ItemDefinition item)
        {
            var sources = new List<ItemSource>();
            if (item == null || string.IsNullOrEmpty(item.itemId)) return sources;

            if (item.starterAmount > 0) sources.Add(ItemSource.Starter);

            foreach (ProductDefinition product in ShopCatalog.All)
                if (product.items != null && product.items.Exists(grant => grant.itemId == item.itemId)) { sources.Add(ItemSource.Shop); break; }

            foreach (AllianceShopItem entry in AllianceService.ShopItems)
                if (entry.itemId == item.itemId) { sources.Add(ItemSource.AllianceShop); break; }

            if (item.itemId == Deadzone.Heroes.HeroProgressionService.AbilityBookId) sources.Add(ItemSource.Quest);
            if (item.itemId.StartsWith(ShardPrefix)) sources.Add(ItemSource.HeroDuplicate);
            if (item.itemId == FuelRunCatalog.ScrapItem || item.itemId == FuelRunCatalog.PartItem) sources.Add(ItemSource.FuelRun);
            return sources;
        }

        /// <summary>True when the starter gift is the only way to get the item.</summary>
        public static bool StarterOnly(ItemDefinition item)
        {
            List<ItemSource> sources = For(item);
            return sources.Count == 1 && sources[0] == ItemSource.Starter;
        }

        public static string KeyOf(ItemSource source) => "item.source." + source.ToString().ToLowerInvariant();
    }
}

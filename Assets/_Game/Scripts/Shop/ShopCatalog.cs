using System;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.SaveSystem;

namespace Deadzone.Shop
{
    /// <summary>Explicit values: never renumber.</summary>
    public enum ProductCategory
    {
        DiamondPacks = 0, StarterPacks = 1, DevelopmentPacks = 2, ResourcePacks = 3, HeroPacks = 4, Membership = 5,
        CosmeticPacks = 6, SpecialOffers = 7, FreeRewards = 8, VipShop = 9, BattlePass = 10
    }

    public enum ResetSchedule { None = 0, Daily = 1, Weekly = 2, Monthly = 3 }

    public sealed class ItemGrant
    {
        public string itemId;
        public int amount;
    }

    /// <summary>
    /// One shop product. Test prices are development placeholders only; real prices must come from the platform store.
    /// A product is paid either with real money (priceUsdCents > 0, through the purchase provider) or with a game currency
    /// (costType/costAmount) or is free.
    /// </summary>
    public sealed class ProductDefinition
    {
        public string id;
        public ProductCategory category;
        public int priceUsdCents;
        public ResourceType costType = ResourceType.Diamonds;
        public long costAmount;
        public List<ResourceAmount> resources = new List<ResourceAmount>();
        public List<ItemGrant> items = new List<ItemGrant>();
        public List<string> cosmetics = new List<string>();
        public long vipExperience;
        public int requiredVip;
        /// <summary>0 = unlimited.</summary>
        public int purchaseLimit;
        public ResetSchedule reset;
        public int membershipDays;
        public bool unlocksBattlePass;
        public string nameKey => "product." + id;
        public bool IsRealMoney => priceUsdCents > 0;
        public bool IsFree => priceUsdCents <= 0 && costAmount <= 0;
    }

    public static class ShopCatalog
    {
        private static List<ProductDefinition> all;

        public static IReadOnlyList<ProductDefinition> All { get { Ensure(); return all; } }

        public static ProductDefinition Get(string id)
        {
            Ensure();
            return all.Find(p => p.id == id);
        }

        private static ProductDefinition Money(string id, ProductCategory category, int cents, long diamonds, params (ResourceType, long)[] extra)
        {
            var p = new ProductDefinition { id = id, category = category, priceUsdCents = cents, vipExperience = cents };
            if (diamonds > 0) p.resources.Add(new ResourceAmount { type = ResourceType.Diamonds, amount = diamonds });
            foreach ((ResourceType type, long amount) in extra) p.resources.Add(new ResourceAmount { type = type, amount = amount });
            return p;
        }

        private static ProductDefinition Gems(string id, ProductCategory category, long cost, params (ResourceType, long)[] rewards)
        {
            var p = new ProductDefinition { id = id, category = category, costType = ResourceType.Diamonds, costAmount = cost };
            foreach ((ResourceType type, long amount) in rewards) p.resources.Add(new ResourceAmount { type = type, amount = amount });
            return p;
        }

        private static void Ensure()
        {
            if (all != null) return;
            all = new List<ProductDefinition>();

            // Diamond packs (development test prices).
            all.Add(Money("diamonds_80", ProductCategory.DiamondPacks, 99, 80));
            all.Add(Money("diamonds_400", ProductCategory.DiamondPacks, 499, 400));
            all.Add(Money("diamonds_800", ProductCategory.DiamondPacks, 999, 800));
            all.Add(Money("diamonds_1600", ProductCategory.DiamondPacks, 1999, 1600));
            all.Add(Money("diamonds_4000", ProductCategory.DiamondPacks, 4999, 4000));
            all.Add(Money("diamonds_8000", ProductCategory.DiamondPacks, 9999, 8000));

            ProductDefinition starter = Money("starter_pack", ProductCategory.StarterPacks, 499, 100, (ResourceType.Gold, 5000), (ResourceType.Steel, 3000));
            starter.items.Add(new ItemGrant { itemId = "recruitment_ticket", amount = 5 });
            starter.purchaseLimit = 1;
            all.Add(starter);

            all.Add(Money("development_pack", ProductCategory.DevelopmentPacks, 999, 200, (ResourceType.Steel, 10000), (ResourceType.Wood, 10000), (ResourceType.Gold, 8000)));
            all[all.Count - 1].purchaseLimit = 3;
            all[all.Count - 1].reset = ResetSchedule.Monthly;

            // Resource packs are bought with diamonds.
            all.Add(Gems("resources_food", ProductCategory.ResourcePacks, 50, (ResourceType.Food, 5000)));
            all.Add(Gems("resources_steel", ProductCategory.ResourcePacks, 50, (ResourceType.Steel, 5000)));
            all.Add(Gems("resources_fuel", ProductCategory.ResourcePacks, 50, (ResourceType.Fuel, 3000)));
            all.Add(Gems("resources_gold", ProductCategory.ResourcePacks, 80, (ResourceType.Gold, 5000)));

            ProductDefinition books = Gems("ability_books", ProductCategory.HeroPacks, 30);
            books.items.Add(new ItemGrant { itemId = "ability_book", amount = 5 });
            all.Add(books);

            ProductDefinition ticket1 = Gems("hero_ticket_1", ProductCategory.HeroPacks, 150);
            ticket1.items.Add(new ItemGrant { itemId = "recruitment_ticket", amount = 1 });
            all.Add(ticket1);
            ProductDefinition ticket10 = Gems("hero_ticket_10", ProductCategory.HeroPacks, 1400);
            ticket10.items.Add(new ItemGrant { itemId = "recruitment_ticket", amount = 10 });
            ticket10.purchaseLimit = 2;
            ticket10.reset = ResetSchedule.Weekly;
            all.Add(ticket10);

            ProductDefinition membership = Money("monthly_membership", ProductCategory.Membership, 499, 0);
            membership.membershipDays = 30;
            all.Add(membership);

            ProductDefinition frames = Money("cosmetic_frames", ProductCategory.CosmeticPacks, 199, 0);
            frames.cosmetics.Add("crimson");
            frames.cosmetics.Add("azure");
            frames.purchaseLimit = 1;
            all.Add(frames);

            ProductDefinition daily = new ProductDefinition { id = "offer_daily_fuel", category = ProductCategory.SpecialOffers, costType = ResourceType.Gold, costAmount = 500, purchaseLimit = 1, reset = ResetSchedule.Daily };
            daily.resources.Add(new ResourceAmount { type = ResourceType.Fuel, amount = 1500 });
            all.Add(daily);
            ProductDefinition weekly = Gems("offer_weekly_steel", ProductCategory.SpecialOffers, 120, (ResourceType.Steel, 12000));
            weekly.purchaseLimit = 1;
            weekly.reset = ResetSchedule.Weekly;
            all.Add(weekly);

            ProductDefinition vipShop = Gems("vip_shop_tickets", ProductCategory.VipShop, 600);
            vipShop.items.Add(new ItemGrant { itemId = "recruitment_ticket", amount = 5 });
            vipShop.requiredVip = 3;
            vipShop.purchaseLimit = 1;
            vipShop.reset = ResetSchedule.Weekly;
            all.Add(vipShop);
            ProductDefinition vipGold = new ProductDefinition { id = "vip_shop_gold", category = ProductCategory.VipShop, costType = ResourceType.Diamonds, costAmount = 100, requiredVip = 5, purchaseLimit = 1, reset = ResetSchedule.Daily };
            vipGold.resources.Add(new ResourceAmount { type = ResourceType.Gold, amount = 12000 });
            all.Add(vipGold);

            ProductDefinition free = new ProductDefinition { id = "free_gift", category = ProductCategory.FreeRewards, purchaseLimit = 1, reset = ResetSchedule.Daily };
            free.resources.Add(new ResourceAmount { type = ResourceType.Food, amount = 500 });
            free.resources.Add(new ResourceAmount { type = ResourceType.Gold, amount = 500 });
            all.Add(free);

            ProductDefinition pass = Money("battle_pass_premium", ProductCategory.BattlePass, 999, 0);
            pass.unlocksBattlePass = true;
            all.Add(pass);
        }
    }
}

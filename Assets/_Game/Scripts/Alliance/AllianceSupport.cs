using System;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using Deadzone.World;

namespace Deadzone.Alliance
{
    public sealed class AllianceTechDef
    {
        public string id;
        public ResearchEffect? effect;
        public float percentPerLevel;
    }

    public sealed class AllianceShopItem
    {
        public string id;
        public long creditCost;
        public int dailyLimit;
        public ResourceType? resource;
        public long amount;
        public string itemId;
    }

    public sealed partial class AllianceService
    {
        public const int MaxTechLevel = 10;
        public const int DailyDonations = 20;
        public const int DailyHelps = 10;
        public const long AidIntervalSeconds = 30;

        public static readonly AllianceTechDef[] Techs =
        {
            new AllianceTechDef { id = "gather", effect = ResearchEffect.GatherSpeed, percentPerLevel = 2f },
            new AllianceTechDef { id = "attack", effect = ResearchEffect.TroopAttack, percentPerLevel = 1.5f },
            new AllianceTechDef { id = "defense", effect = ResearchEffect.TroopDefense, percentPerLevel = 1.5f },
            new AllianceTechDef { id = "construction", effect = ResearchEffect.ConstructionSpeed, percentPerLevel = 1f },
            new AllianceTechDef { id = "aid", effect = null, percentPerLevel = 0f }
        };

        public static readonly AllianceShopItem[] ShopItems =
        {
            new AllianceShopItem { id = "food", creditCost = 50, dailyLimit = 5, resource = ResourceType.Food, amount = 5000 },
            new AllianceShopItem { id = "steel", creditCost = 50, dailyLimit = 5, resource = ResourceType.Steel, amount = 5000 },
            new AllianceShopItem { id = "gold", creditCost = 80, dailyLimit = 3, resource = ResourceType.Gold, amount = 6000 },
            new AllianceShopItem { id = "ticket", creditCost = 200, dailyLimit = 2, itemId = "recruitment_ticket", amount = 1 },
            new AllianceShopItem { id = "diamonds", creditCost = 300, dailyLimit = 1, resource = ResourceType.Gold, amount = 30 },
            new AllianceShopItem { id = "battlechip", creditCost = 120, dailyLimit = 5, resource = ResourceType.BattleChip, amount = 10 }
        };

        public static readonly ResourceType[] DonationResources = { ResourceType.Food, ResourceType.Wood, ResourceType.Steel, ResourceType.Fuel, ResourceType.Gold };

        // ------------------------------------------------------------------ technology and donations

        public int TechLevel(string techId) => State.techs.Find(t => t.techId == techId)?.level ?? 0;
        public static long ExpForNext(int level) => 1000L * (level + 1);

        /// <summary>Alliance technology bonus (1 = none, or when not in an alliance).</summary>
        public double Multiplier(ResearchEffect effect)
        {
            if (!Joined) return 1.0;
            double percent = 0;
            foreach (AllianceTechDef def in Techs)
                if (def.effect == effect) percent += def.percentPerLevel * TechLevel(def.id);
            return 1.0 + percent / 100.0;
        }

        public int AidHelpSlots => 5 + TechLevel("aid") / 2;

        public AllianceResult SetRecommendedTech(string techId)
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (!PlayerCan(AllianceAction.SetRecommendedTech)) return AllianceResult.NoPermission;
            if (Array.Find(Techs, t => t.id == techId) == null) return AllianceResult.UnknownTech;
            State.recommendedTech = techId;
            Changed();
            return AllianceResult.Success;
        }

        public int DonationsLeft => State.donationDay == Today ? Math.Max(0, DailyDonations - State.donationsToday) : DailyDonations;

        public AllianceResult Donate(string techId, ResourceType resource, long amount)
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            AllianceTechDef tech = Array.Find(Techs, t => t.id == techId);
            if (tech == null) return AllianceResult.UnknownTech;
            if (Array.IndexOf(DonationResources, resource) < 0 || amount < 100 || amount > 100000) return AllianceResult.InvalidAmount;
            if (TechLevel(techId) >= MaxTechLevel) return AllianceResult.NotAvailable;
            if (State.donationDay != Today) { State.donationDay = Today; State.donationsToday = 0; }
            if (State.donationsToday >= DailyDonations) return AllianceResult.DailyLimit;
            long credits = Math.Max(1, amount / 100);
            if (c.wallet.GetCapacity(ResourceType.AllianceCredits) - c.wallet.Get(ResourceType.AllianceCredits) < credits) return AllianceResult.NoRoom;
            if (!c.wallet.TrySpend(resource, amount)) return AllianceResult.CannotAfford;

            State.donationsToday++;
            c.wallet.Add(ResourceType.AllianceCredits, credits);
            AddContribution(credits);

            AllianceTechData data = State.techs.Find(t => t.techId == techId);
            if (data == null) { data = new AllianceTechData { techId = techId }; State.techs.Add(data); }
            data.exp += amount / 10;
            while (data.level < MaxTechLevel && data.exp >= ExpForNext(data.level))
            {
                data.exp -= ExpForNext(data.level);
                data.level++;
                AddReport("tech", "alliance.report.techlevel", true, data.level);
            }
            if (data.level >= MaxTechLevel) data.exp = 0;
            Changed();
            return AllianceResult.Success;
        }

        // ------------------------------------------------------------------ aid

        public AllianceResult RequestAid(int kind, string targetId)
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (c.hasJob == null || !c.hasJob(kind, targetId)) return AllianceResult.NothingToDo;
            if (State.aidRequests.Exists(r => r.kind == kind && r.targetId == targetId)) return AllianceResult.AlreadyRunning;
            State.aidRequests.Add(new AidRequestData
            {
                requestId = Guid.NewGuid().ToString("N"), kind = kind, targetId = targetId, startUtc = Now, maxHelps = AidHelpSlots,
                secondsPerHelp = 60 + 6L * TechLevel("aid")
            });
            Changed();
            return AllianceResult.Success;
        }

        /// <summary>Simulated members help one by one: one help every 30 seconds until the request is full. Safe to call after an offline break.</summary>
        public int ProcessAid()
        {
            if (!Joined) return 0;
            int applied = 0;
            for (int i = State.aidRequests.Count - 1; i >= 0; i--)
            {
                AidRequestData r = State.aidRequests[i];
                int due = (int)Math.Min(r.maxHelps, Math.Max(0, (Now - r.startUtc) / AidIntervalSeconds));
                if (due > r.helps)
                {
                    long seconds = (due - r.helps) * r.secondsPerHelp;
                    bool stillThere = c.applyAid != null && c.applyAid(r.kind, r.targetId, seconds);
                    r.helps = due;
                    applied++;
                    if (!stillThere) { State.aidRequests.RemoveAt(i); continue; }
                }
                if (r.helps >= r.maxHelps) State.aidRequests.RemoveAt(i);
            }
            if (applied > 0) Changed();
            return applied;
        }

        public int HelpsLeft => State.helpDay == Today ? Math.Max(0, DailyHelps - State.helpsToday) : DailyHelps;

        /// <summary>Simulated requests of other members for this hour (three of them); the ones the player already helped are left out.</summary>
        public List<string> OtherRequests()
        {
            var list = new List<string>();
            if (!Joined) return list;
            long hour = Now / 3600;
            for (int i = 0; i < 3; i++)
            {
                string id = "o" + hour + "-" + i;
                if (!State.helpedOthers.Contains(id)) list.Add(id);
            }
            return list;
        }

        public AllianceResult HelpOther(string requestId)
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (!OtherRequests().Contains(requestId)) return AllianceResult.NothingToDo;
            if (State.helpDay != Today) { State.helpDay = Today; State.helpsToday = 0; }
            if (State.helpsToday >= DailyHelps) return AllianceResult.DailyLimit;
            if (c.wallet.GetCapacity(ResourceType.AllianceCredits) - c.wallet.Get(ResourceType.AllianceCredits) < 5) return AllianceResult.NoRoom;

            State.helpsToday++;
            State.helpedOthers.Add(requestId);
            if (State.helpedOthers.Count > 60) State.helpedOthers.RemoveRange(0, State.helpedOthers.Count - 60);
            c.wallet.Add(ResourceType.AllianceCredits, 5);
            AddContribution(10);
            Changed();
            return AllianceResult.Success;
        }

        // ------------------------------------------------------------------ shop

        private int ShopCount(string itemId) => State.shop.Find(s => s.itemId == itemId && s.dayIndex == Today)?.count ?? 0;

        public int ShopLeft(AllianceShopItem item) => Math.Max(0, item.dailyLimit + (State.restockDay == Today ? 1 : 0) - ShopCount(item.id));

        public AllianceResult Restock()
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (!PlayerCan(AllianceAction.Restock)) return AllianceResult.NoPermission;
            if (State.restockDay == Today) return AllianceResult.AlreadyRunning;
            State.restockDay = Today;
            Changed();
            return AllianceResult.Success;
        }

        public AllianceResult Buy(string itemId)
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            AllianceShopItem item = Array.Find(ShopItems, s => s.id == itemId);
            if (item == null) return AllianceResult.UnknownItem;
            if (ShopLeft(item) <= 0) return AllianceResult.DailyLimit;
            if (item.resource.HasValue && c.wallet.GetCapacity(item.resource.Value) - c.wallet.Get(item.resource.Value) < item.amount) return AllianceResult.NoRoom;
            if (!c.wallet.TrySpend(ResourceType.AllianceCredits, item.creditCost)) return AllianceResult.CannotAfford;

            AllianceShopPurchaseData p = State.shop.Find(s => s.itemId == itemId);
            if (p == null) { p = new AllianceShopPurchaseData { itemId = itemId }; State.shop.Add(p); }
            if (p.dayIndex != Today) { p.dayIndex = Today; p.count = 0; }
            p.count++;
            if (item.resource.HasValue) c.wallet.Add(item.resource.Value, item.amount);
            else c.addItem?.Invoke(item.itemId, (int)item.amount);
            Changed();
            return AllianceResult.Success;
        }
    }
}

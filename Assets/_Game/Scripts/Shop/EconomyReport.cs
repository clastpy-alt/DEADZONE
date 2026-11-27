using System;
using System.Collections.Generic;
using System.Text;
using Deadzone.Data;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using Deadzone.World;

namespace Deadzone.Shop
{
    /// <summary>
    /// Central economy view: average daily income of a free and of a paying player, computed from the real catalogs (login, quests, events, Arms Race,
    /// VIP chest, membership, battle pass), plus the tables for ECONOMY_TABLES.md. Used by the economy tests so a balance change that makes spending
    /// necessary to keep up is caught immediately.
    /// </summary>
    public static class EconomyReport
    {
        /// <summary>Gold-equivalent value of one unit (design weights).</summary>
        public static double Weight(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Diamonds: return 100;
                case ResourceType.Steel:
                case ResourceType.Fuel: return 1.2;
                case ResourceType.AllianceCredits: return 10;
                default: return 1;
            }
        }

        public static double Value(IEnumerable<ResourceAmount> rewards)
        {
            double total = 0;
            foreach (ResourceAmount r in rewards) total += r.amount * Weight(r.type);
            return total;
        }

        /// <summary>Average value of a reward list that is earned with the given probability.</summary>
        private static double Expected(IEnumerable<ResourceAmount> rewards, double chance) => Value(rewards) * chance;

        public sealed class Income
        {
            public double login, chest, dailyQuests, weeklyQuests, events, armsRace, vipChest, membership, battlePass;
            public double Total => login + chest + dailyQuests + weeklyQuests + events + armsRace + vipChest + membership + battlePass;
        }

        /// <param name="completion">How much of the daily/weekly/event content an average active player finishes (0..1).</param>
        /// <param name="vipLevel">VIP level of the player (free players reach low levels slowly, payers faster).</param>
        public static Income DailyIncome(bool paying, int vipLevel, double completion, IEnumerable<EventDefinition> events)
        {
            var income = new Income();

            double loginCycle = 0;
            for (int day = 1; day <= DailyRewardService.CycleDays; day++) loginCycle += Value(DailyRewardService.LoginRewards(day));
            income.login = loginCycle / DailyRewardService.CycleDays;
            income.chest = Value(DailyRewardService.ChestRewards());
            income.weeklyQuests += Value(DailyRewardService.WeeklyRewards()) / 7.0;

            foreach (QuestDefinition q in QuestCatalog.All)
            {
                if (q.category == QuestCategory.Daily) income.dailyQuests += Value(q.rewards) * completion;
                else if (q.category == QuestCategory.Weekly) income.weeklyQuests += Value(q.rewards) * completion / 7.0;
            }

            foreach (EventDefinition e in events)
            {
                double perRun = 0;
                foreach (EventMilestoneDef m in e.milestones) perRun += Value(EventService.RewardsOf(m));
                double periodDays = e.repeatDays > 0 ? e.repeatDays : 28;
                income.events += perRun * completion / periodDays;
            }

            ArmsRaceDef arms = ArmsRaceDef.Load();
            foreach (EventMilestoneDef m in arms.milestones) income.armsRace += Value(EventService.RewardsOf(m)) * completion * 0.5;

            if (vipLevel >= 1)
            {
                income.vipChest = Value(new List<ResourceAmount>
                {
                    new ResourceAmount { type = ResourceType.Gold, amount = 200L * vipLevel },
                    new ResourceAmount { type = ResourceType.Steel, amount = 100L * vipLevel },
                    new ResourceAmount { type = ResourceType.Diamonds, amount = 2 + vipLevel / 4 }
                });
            }

            if (paying)
            {
                income.membership = PurchaseService.MembershipDailyDiamonds * Weight(ResourceType.Diamonds);
                double pass = 0;
                for (int level = 1; level <= 40; level++) pass += Value(BattlePassService.PremiumRewards(level));
                income.battlePass = pass / BattlePassService.SeasonDays;
            }
            return income;
        }

        /// <summary>How many days of login-only play a free player needs to reach a VIP level (login +10 and a few quests per day).</summary>
        public static int FreeDaysToVip(int level, int experiencePerDay = 40) =>
            (int)Math.Ceiling(VipService.ExperienceFor(level) / (double)experiencePerDay);

        public static string Markdown(IEnumerable<EventDefinition> events)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# ECONOMY_TABLES — merkezi ekonomi tabloları (otomatik üretilir)");
            sb.AppendLine();
            sb.AppendLine("Kaynak: oyun kataloglarından hesaplanır (`Tools > DEADZONE > Generate Economy Tables`). Değerler altın eşdeğeridir (Elmas = 100, Çelik/Yakıt = 1,2, İttifak Kredisi = 10).");
            sb.AppendLine();
            sb.AppendLine("## Günlük ortalama gelir (altın eşdeğeri)");
            sb.AppendLine("| Oyuncu | VIP | Giriş | Sandık | Günlük görev | Haftalık | Etkinlik | Arms Race | VIP sandığı | Üyelik | Savaş Bileti | **Toplam** |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach ((string name, bool paying, int vip) in new[] { ("Ücretsiz", false, 3), ("Ücretsiz (VIP 8)", false, 8), ("Ödeyen (aylık üyelik + bilet)", true, 8) })
            {
                Income i = DailyIncome(paying, vip, 0.6, events);
                sb.AppendLine($"| {name} | {vip} | {i.login:0} | {i.chest:0} | {i.dailyQuests:0} | {i.weeklyQuests:0} | {i.events:0} | {i.armsRace:0} | {i.vipChest:0} | {i.membership:0} | {i.battlePass:0} | **{i.Total:0}** |");
            }
            Income free = DailyIncome(false, 3, 0.6, events);
            Income paid = DailyIncome(true, 8, 0.6, events);
            sb.AppendLine();
            sb.AppendLine($"Ücretsiz / ödeyen gelir oranı: **%{free.Total / paid.Total * 100:0}** (hedef: ücretsiz oyuncu ödeyenin en az %35'ini kazanmalı).");
            sb.AppendLine();
            sb.AppendLine("## VIP");
            sb.AppendLine("| Seviye | Toplam puan | Ücretsiz oyuncu için gün (günde 40 puan) |");
            sb.AppendLine("|---|---|---|");
            foreach (int level in new[] { 1, 3, 5, 8, 10, 15, 20 }) sb.AppendLine($"| {level} | {VipService.ExperienceFor(level)} | {FreeDaysToVip(level)} |");
            sb.AppendLine();
            sb.AppendLine("## Mağaza fiyatları (geliştirme test fiyatları, gerçek fiyatlar mağazadan gelir)");
            sb.AppendLine("| Ürün | Kategori | Fiyat | Sınır |");
            sb.AppendLine("|---|---|---|---|");
            foreach (ProductDefinition p in ShopCatalog.All)
            {
                string price = p.IsRealMoney ? "$" + (p.priceUsdCents / 100m).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : p.costAmount > 0 ? p.costAmount + " " + p.costType : "Ücretsiz";
                string limit = p.purchaseLimit > 0 ? p.purchaseLimit + " / " + p.reset : "-";
                sb.AppendLine($"| {p.id} | {p.category} | {price} | {limit} |");
            }
            sb.AppendLine();
            sb.AppendLine("## Araştırma maliyeti (seviye 1–5, tier 1)");
            sb.AppendLine("| Seviye | Altın | Çelik | Süre (sn) |");
            sb.AppendLine("|---|---|---|---|");
            for (int level = 1; level <= 5; level++)
            {
                List<ResourceAmount> cost = ResearchCatalog.Cost(level);
                sb.AppendLine($"| {level} | {cost[0].amount} | {cost[1].amount} | {ResearchCatalog.Seconds(level)} |");
            }
            sb.AppendLine();
            sb.AppendLine("## Birlik eğitimi (T1, T5, T10 — ilk birim)");
            sb.AppendLine("| Birim | Kademe | Maliyet | Süre (sn) | Güç |");
            sb.AppendLine("|---|---|---|---|---|");
            foreach (int tier in new[] { 1, 5, 10 })
            {
                Troops.TroopDefinition t = Troops.TroopCatalog.Get(Troops.TroopCatalog.IdFor("recruit", tier));
                var cost = new StringBuilder();
                foreach (ResourceAmount c in t.cost) cost.Append(c.amount).Append(' ').Append(c.type).Append(' ');
                sb.AppendLine($"| {t.unitId} | T{tier} | {cost.ToString().Trim()} | {t.trainSeconds} | {t.combatPower} |");
            }
            sb.AppendLine();
            sb.AppendLine("## Etkinlik ödülleri (çalıştırma başına, tüm kilometre taşları)");
            sb.AppendLine("| Etkinlik | Tekrar (gün) | Toplam değer |");
            sb.AppendLine("|---|---|---|");
            foreach (EventDefinition e in events)
            {
                double perRun = 0;
                foreach (EventMilestoneDef m in e.milestones) perRun += Value(EventService.RewardsOf(m));
                sb.AppendLine($"| {e.id} | {(e.repeatDays > 0 ? e.repeatDays.ToString() : "tek")} | {perRun:0} |");
            }
            return sb.ToString();
        }
    }
}

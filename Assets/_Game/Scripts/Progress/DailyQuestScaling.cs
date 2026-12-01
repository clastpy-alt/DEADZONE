using System.Collections.Generic;
using Deadzone.SaveSystem;
using ResourceType = Deadzone.Data.ResourceType;

namespace Deadzone.Progress
{
    /// <summary>
    /// DZ-013 / günlük görev ölçekleme: HQ seviyesine göre günlük görevlerin hedef ve ödüllerini
    /// ayarlar. Aynı ID, düşük seviyede yeni oyuncuya kolay, yüksek seviyede rekabetçi gelir.
    /// Kurallar salt-okunur ve test edilebilir. Hiçbir kayıt verisi değiştirilmez.
    /// </summary>
    public static class DailyQuestScaling
    {
        // Tier sınırları (HQ seviyesi eşikleri)
        public const int TierLow    = 5;   // HQ 1–5   : yeni oyuncu
        public const int TierMid    = 15;  // HQ 6–15  : orta
        public const int TierHigh   = 25;  // HQ 16–25 : ileri
        // HQ 26+ : uzman

        /// <summary>HQ seviyesine göre 1–4 arası tier (1=yeni oyuncu).</summary>
        public static int TierForHq(int hqLevel)
        {
            if (hqLevel <= TierLow)  return 1;
            if (hqLevel <= TierMid)  return 2;
            if (hqLevel <= TierHigh) return 3;
            return 4;
        }

        /// <summary>
        /// Verilen quest tanımını HQ seviyesine göre ölçeklemiş bir <see cref="ScaledQuest"/> olarak döner.
        /// Orijinal tanım değişmez; döndürülen struct'ta ölçeklenmiş hedef ve ödüller vardır.
        /// </summary>
        public static ScaledQuest Scale(QuestDefinition def, int hqLevel)
        {
            int tier = TierForHq(hqLevel);
            long target  = TargetFor(def.id, tier);
            long reward  = RewardFor(def.id, tier);
            return new ScaledQuest(def, target > 0 ? target : def.target, reward > 0 ? reward : BaseReward(def), tier);
        }

        // ------------------------------------------------------------------ per-quest tables
        // Tier 1 / 2 / 3 / 4

        private static long TargetFor(string id, int tier)
        {
            switch (id)
            {
                case "daily_battles":  return new long[] { 2, 3,  5,  8  }[tier - 1];
                case "daily_kill":     return new long[] { 10, 25, 50, 100}[tier - 1];
                case "daily_train":    return new long[] { 10, 25, 50, 100}[tier - 1];
                case "daily_upgrade":  return new long[] { 1,  1,  2,  3  }[tier - 1];
                case "daily_gather":   return new long[] { 500, 2000, 5000, 15000 }[tier - 1];
                case "daily_convoy":   return new long[] { 1,  1,  2,  3  }[tier - 1];
                case "daily_research": return new long[] { 1,  1,  2,  3  }[tier - 1];
                case "daily_march":    return new long[] { 1,  2,  3,  5  }[tier - 1];
                case "daily_hero":     return new long[] { 1,  2,  3,  5  }[tier - 1];
                case "daily_radar":    return new long[] { 1,  1,  2,  3  }[tier - 1];
                default: return 0; // base definition'ı kullan
            }
        }

        private static long RewardFor(string id, int tier)
        {
            // Ana ödül (Gold/Steel/Food/Fuel) + BattleChips her görevde eklenir (QuestCatalog.DailyBattleChips)
            switch (id)
            {
                case "daily_battles":  return new long[] { 200, 350,  600,  1000 }[tier - 1];
                case "daily_kill":     return new long[] { 200, 400,  700,  1200 }[tier - 1];
                case "daily_train":    return new long[] { 200, 350,  600,  1000 }[tier - 1];
                case "daily_upgrade":  return new long[] { 250, 400,  700,  1100 }[tier - 1];
                case "daily_gather":   return new long[] { 150, 300,  500,   800 }[tier - 1];
                case "daily_convoy":   return new long[] { 350, 500,  800,  1300 }[tier - 1];
                case "daily_research": return new long[] { 400, 600, 1000,  1600 }[tier - 1];
                case "daily_march":    return new long[] { 200, 350,  600,  1000 }[tier - 1];
                case "daily_hero":     return new long[] { 300, 500,  800,  1300 }[tier - 1];
                case "daily_radar":    return new long[] { 450, 700, 1100,  1800 }[tier - 1];
                default: return 0;
            }
        }

        private static long BaseReward(QuestDefinition def)
        {
            long sum = 0;
            foreach (ResourceAmount r in def.rewards) if (r.type != ResourceType.BattleChip) sum += r.amount;
            return sum;
        }
    }

    /// <summary>Ölçeklenmiş bir günlük görevin anlık görüntüsü (kayıt verisi değil).</summary>
    public readonly struct ScaledQuest
    {
        public readonly QuestDefinition Definition;
        public readonly long ScaledTarget;
        public readonly long ScaledMainReward;
        public readonly int Tier;

        public ScaledQuest(QuestDefinition def, long target, long reward, int tier)
        {
            Definition  = def;
            ScaledTarget = target;
            ScaledMainReward = reward;
            Tier = tier;
        }

        /// <summary>Ödül listesini ölçeklenmiş değerle döner (sadece birincil kaynak ödülü ölçeklenir).</summary>
        public List<ResourceAmount> BuildRewards()
        {
            var list = new List<ResourceAmount>();
            foreach (ResourceAmount r in Definition.rewards)
            {
                if (r.type == ResourceType.BattleChip) { list.Add(r); continue; }
                list.Add(new ResourceAmount { type = r.type, amount = ScaledMainReward });
            }
            return list;
        }
    }
}

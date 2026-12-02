using System.Collections.Generic;
using Deadzone.Data;

namespace Deadzone.Core
{
    /// <summary>
    /// Localization foundation (TR / EN). Each entry is { turkish, english }.
    /// Adding a language = add an enum value and a column; FindIncompleteKeys() reports gaps.
    /// </summary>
    public static partial class Loc
    {
        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            { "app.title", new[] { "DEADZONE: SON İMPARATORLUK", "DEADZONE: LAST EMPIRE" } },
            { "menu.play", new[] { "Oyna", "Play" } },
            { "menu.newgame", new[] { "Yeni Oyun", "New Game" } },
            { "menu.newgame.confirm", new[] { "Emin misin? Tekrar dokun", "Are you sure? Tap again" } },
            { "menu.language", new[] { "Dil: Türkçe", "Language: English" } },

            { "hud.level", new[] { "Seviye", "Level" } },
            { "hud.power", new[] { "Güç", "Power" } },
            { "hud.save", new[] { "Kaydet", "Save" } },
            { "hud.saved", new[] { "Oyun kaydedildi", "Game saved" } },
            { "bi.speedup", new[] { "Hızlandır", "Speed Up" } },
            { "bi.speedup.detail", new[] { "Kalan süre: {0}\nAnında bitirme: {1} elmas\nBakiyen: {2} elmas", "Time left: {0}\nFinish now: {1} diamonds\nYour balance: {2} diamonds" } },
            { "hud.settings", new[] { "Ayarlar", "Settings" } },
            { "settings.title", new[] { "Ayarlar", "Settings" } },
            { "settings.save", new[] { "Şimdi Kaydet", "Save Now" } },
            { "settings.autosave", new[] { "Oyun otomatik kaydedilir.", "The game saves automatically." } },
            { "gfx.title", new[] { "Grafik Kalitesi", "Graphics Quality" } },
            { "gfx.low", new[] { "DÜŞÜK", "LOW" } },
            { "gfx.medium", new[] { "ORTA", "MEDIUM" } },
            { "gfx.high", new[] { "YÜKSEK", "HIGH" } },
            { "gfx.low.desc", new[] { "En hafif ayarlar: düşük RAM'li cihazlar ve uzun pil ömrü için.", "Lightest settings: for low-RAM devices and longer battery life." } },
            { "gfx.medium.desc", new[] { "Dengeli: gölge ve efektler orta düzeyde.", "Balanced: medium shadows and effects." } },
            { "gfx.high.desc", new[] { "En iyi görüntü: yumuşak gölgeler, ışıma ve ortam kararması.", "Best visuals: soft shadows, bloom and ambient occlusion." } },
            { "gfx.target", new[] { "Hedef: {0} FPS (cihazda henüz ölçülmedi)", "Target: {0} FPS (not yet measured on a device)" } },

            { "common.locked", new[] { "Kilitli", "Locked" } },
            { "feature.locked", new[] { "Sonraki aşamada açılacak", "Unlocks in a later phase" } },

            { "nav.base", new[] { "Üs", "Base" } },
            { "nav.heroes", new[] { "Kahramanlar", "Heroes" } },
            { "nav.troops", new[] { "Birlikler", "Troops" } },
            { "nav.inventory", new[] { "Envanter", "Inventory" } },
            { "nav.world", new[] { "Dünya", "World" } },
            { "nav.alliance", new[] { "İttifak", "Alliance" } },
            { "nav.shop", new[] { "Mağaza", "Shop" } },

            { "side.construction", new[] { "İnşaat", "Construction" } },
            { "side.research", new[] { "Araştırma", "Research" } },
            { "side.training", new[] { "Eğitim", "Training" } },
            { "side.missions", new[] { "Görevler", "Missions" } },
            { "side.vip", new[] { "VIP", "VIP" } },
            { "side.events", new[] { "Etkinlik", "Events" } },
            { "side.calendar", new[] { "Takvim", "Calendar" } },
            { "side.daily", new[] { "Günlük", "Daily" } },
            { "side.offers", new[] { "Teklifler", "Offers" } },

            { "building.hq", new[] { "Karargâh", "Headquarters" } },
            { "building.barracks", new[] { "Kışla", "Barracks" } },
            { "building.hospital", new[] { "Hastane", "Hospital" } },
            { "building.lab", new[] { "Araştırma Lab.", "Research Lab" } },
            { "building.farm", new[] { "Gıda Çiftliği", "Food Farm" } },
            { "building.steel", new[] { "Çelik Fabrikası", "Steel Factory" } },
            { "side.battlepass", new[] { "Savaş Bileti", "Battle Pass" } },

            { "popup.close", new[] { "Kapat", "Close" } },
            { "confirm.yes", new[] { "Evet", "Yes" } },
            { "confirm.no", new[] { "Hayır", "No" } },
            { "reward.claim", new[] { "Al", "Claim" } },
            { "loading.text", new[] { "Yükleniyor...", "Loading..." } },
            { "shop.buy", new[] { "Satın Al", "Buy" } },
            { "profile.title", new[] { "Komutan Profili", "Commander Profile" } },
            { "profile.id", new[] { "Oyuncu No", "Player ID" } },
            { "newgame.confirm.message", new[] { "Mevcut kayıt silinecek ve yeni oyun başlayacak.", "Your current save will be deleted and a new game will start." } },

            { "event.status.upcoming", new[] { "Yakında", "Upcoming" } },
            { "event.status.active", new[] { "Aktif", "Active" } },
            { "event.status.completed", new[] { "Tamamlandı", "Completed" } },
            { "event.status.rewardavailable", new[] { "Ödül Hazır", "Reward Available" } },
            { "event.status.expired", new[] { "Sona Erdi", "Expired" } },

            { "res.food", new[] { "Gıda", "Food" } },
            { "res.wood", new[] { "Odun", "Wood" } },
            { "res.steel", new[] { "Çelik", "Steel" } },
            { "res.fuel", new[] { "Yakıt", "Fuel" } },
            { "res.gold", new[] { "Altın", "Gold" } },
            { "res.diamonds", new[] { "Elmas", "Diamonds" } },
            { "res.energy", new[] { "Enerji", "Energy" } },
            { "res.alliancecredits", new[] { "İttifak Kredisi", "Alliance Credits" } },
            { "res.vippoints", new[] { "VIP Puanı", "VIP Points" } },
            { "res.trainingdata", new[] { "Eğitim Verisi", "Training Data" } },
            { "res.battlechip", new[] { "Savaş Çipi", "Battle Chip" } },

            { "building.level", new[] { "Seviye", "Level" } },
            { "building.upgrade", new[] { "Geliştir", "Upgrade" } },

            // ---- Loading screen (09.17) ----
            { "loading.subtitle",  new[] { "SON İMPARATORLUK", "LAST EMPIRE" } },
            { "loading.status.save",  new[] { "Kaydediliyor...", "Saving..." } },
            { "loading.status.scene", new[] { "Harita yükleniyor...", "Loading map..." } },
            { "loading.failed",    new[] { "Yükleme başarısız. Tekrar dene.", "Load failed. Please retry." } },
            { "loading.failed.save", new[] { "Kayıt başarısız. Tekrar dene.", "Save failed. Please retry." } },
            { "loading.retry",     new[] { "Tekrar Dene", "Retry" } },
            { "loading.tip.1",     new[] { "Karargâhını geliştirerek daha fazla kaderine hükmet.", "Upgrade your HQ to unlock more of your destiny." } },
            { "loading.tip.2",     new[] { "Birliklerini tedavi etmeyi unutma — her asker önemlidir.", "Don't forget to heal your troops — every soldier matters." } },
            { "loading.tip.3",     new[] { "Radar, düşman hareketlerini saatler öncesinden sezebilir.", "The radar can detect enemy movements hours in advance." } },
            { "loading.tip.4",     new[] { "İttifak teknolojileri tüm üyeler için güç çarpar.", "Alliance tech multiplies power for every member." } },
            { "loading.step.map",      new[] { "Harita oluşturuluyor...", "Building the map..." } },
            { "loading.step.resources",new[] { "Kaynaklar yerleştiriliyor...", "Placing resources..." } },
            { "loading.step.threats",  new[] { "Zombi tehdidi simüle ediliyor...", "Simulating zombie threats..." } },
            { "loading.step.base",     new[] { "Üs sistemleri başlatılıyor...", "Starting base systems..." } },
            { "loading.btn.support",   new[] { "Destek", "Support" } },
            { "loading.btn.network",   new[] { "Ağ Tanılama", "Network Diagnostics" } },
            { "loading.btn.repair",    new[] { "Onar", "Repair" } },
            { "loading.network.pinging", new[] { "Ping ölçülüyor...", "Measuring ping..." } },
            { "loading.network.ok",    new[] { "Bağlantı iyi · {0} ms", "Connection good · {0} ms" } },
            { "loading.repair.start",  new[] { "Dosyalar doğrulanıyor...", "Verifying files..." } },
            { "loading.repair.done",   new[] { "Onarım tamamlandı.", "Repair complete." } }
        };

        public static Language Current { get; private set; } = Language.Turkish;

        public static void SetLanguage(Language language)
        {
            if (Current == language) return;
            Current = language;
            GameEvents.RaiseLanguageChanged();
        }

        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (TryPack(key, out string packText)) return packText;

            if (TryGetValues(key, out string[] values))
            {
                int index = (int)Current;
                if (index < values.Length && !string.IsNullOrEmpty(values[index])) return values[index];
                if (values.Length > 0 && !string.IsNullOrEmpty(values[0])) return values[0];
            }
            return key;
        }

        private static bool TryGetValues(string key, out string[] values)
        {
            return Table.TryGetValue(key, out values) || BuildingTable.TryGetValue(key, out values) || HeroTable.TryGetValue(key, out values) || InventoryTable.TryGetValue(key, out values) || EquipmentTable.TryGetValue(key, out values) || RecruitmentTable.TryGetValue(key, out values) || TroopTable.TryGetValue(key, out values) || CombatTable.TryGetValue(key, out values) || WorldTable.TryGetValue(key, out values) || ProgressTable.TryGetValue(key, out values) || ShopTable.TryGetValue(key, out values) || LiveOpsTable.TryGetValue(key, out values) || DroneTable.TryGetValue(key, out values) || ResearchSpecTable.TryGetValue(key, out values) || WorldRegionTable.TryGetValue(key, out values) || LoginTable.TryGetValue(key, out values) || IntroTable.TryGetValue(key, out values);
        }

        public static bool Has(string key) => !string.IsNullOrEmpty(key) && TryGetValues(key, out _);

        public static IEnumerable<string> FindIncompleteKeys()
        {
            int languageCount = System.Enum.GetValues(typeof(Language)).Length;
            foreach (KeyValuePair<string, string[]> pair in AllEntries())
            {
                bool incomplete = pair.Value.Length < languageCount;
                for (int i = 0; !incomplete && i < languageCount; i++)
                {
                    incomplete = string.IsNullOrWhiteSpace(pair.Value[i]);
                }
                if (incomplete) yield return pair.Key;
            }
        }

        /// <summary>Keys whose languages use different format placeholders ({0}, {1}...): a translation that drops or invents one would crash string.Format or show wrong numbers.</summary>
        public static IEnumerable<string> FindPlaceholderMismatches()
        {
            foreach (KeyValuePair<string, string[]> pair in AllEntries())
            {
                var reference = Placeholders(pair.Value[0]);
                for (int i = 1; i < pair.Value.Length; i++)
                {
                    if (!reference.SetEquals(Placeholders(pair.Value[i]))) { yield return pair.Key; break; }
                }
            }
        }

        private static HashSet<string> Placeholders(string text)
        {
            var found = new HashSet<string>();
            if (string.IsNullOrEmpty(text)) return found;
            int i = 0;
            while ((i = text.IndexOf('{', i)) >= 0)
            {
                int end = text.IndexOf('}', i);
                if (end < 0) break;
                found.Add(text.Substring(i, end - i + 1));
                i = end + 1;
            }
            return found;
        }

        private static IEnumerable<KeyValuePair<string, string[]>> AllEntries()
        {
            foreach (KeyValuePair<string, string[]> pair in Table) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in BuildingTable) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in HeroTable) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in InventoryTable) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in EquipmentTable) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in RecruitmentTable) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in TroopTable) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in CombatTable) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in WorldTable) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in ProgressTable) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in ShopTable) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in LiveOpsTable) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in DroneTable) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in ResearchSpecTable) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in WorldRegionTable) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in LoginTable) yield return pair;
            foreach (KeyValuePair<string, string[]> pair in IntroTable) yield return pair;
        }
    }
}

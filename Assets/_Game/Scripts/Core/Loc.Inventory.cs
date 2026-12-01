using System.Collections.Generic;

namespace Deadzone.Core
{
    /// <summary>PHASE 03.2 strings: items and the inventory screen. Each entry is { turkish, english }.</summary>
    public static partial class Loc
    {
        private static readonly Dictionary<string, string[]> InventoryTable = new Dictionary<string, string[]>
        {
            // ---- categories
            { "item.cat.resource", new[] { "Kaynak Paketleri", "Resource Packs" } },
            { "item.cat.xp", new[] { "XP Kitapları", "XP Books" } },
            { "item.cat.construction", new[] { "İnşaat Hızlandırma", "Construction Speedups" } },
            { "item.cat.research", new[] { "Araştırma Hızlandırma", "Research Speedups" } },
            { "item.cat.training", new[] { "Eğitim Hızlandırma", "Training Speedups" } },
            { "item.cat.general",  new[] { "Genel Hızlandırıcı", "General Speedups" } },
            { "item.cat.equipment", new[] { "Ekipman", "Equipment" } },
            { "item.cat.shard", new[] { "Kahraman Parçaları", "Hero Shards" } },
            { "item.cat.special", new[] { "Özel Eşyalar", "Special Items" } },

            // ---- rarity
            { "item.rarity.common", new[] { "Sıradan", "Common" } },
            { "item.rarity.uncommon", new[] { "Yaygın Olmayan", "Uncommon" } },
            { "item.rarity.rare", new[] { "Nadir", "Rare" } },
            { "item.rarity.epic", new[] { "Epik", "Epic" } },
            { "item.rarity.legendary", new[] { "Efsanevi", "Legendary" } },
            { "item.rarity.mythic", new[] { "Mitik", "Mythic" } },

            // ---- names (templates: {0}/{1} come from the item's numbers)
            { "item.name.pack", new[] { "{0} Paketi ({1})", "{0} Pack ({1})" } },
            { "item.name.xpbook", new[] { "{0} XP Kitabı", "{0} XP Book" } },
            { "item.name.general", new[] { "Genel Hızlandırıcı ({0})", "General Speedup ({0})" } },
            { "item.name.construction", new[] { "İnşaat Hızlandırma ({0})", "Construction Speedup ({0})" } },
            { "item.name.research",     new[] { "Araştırma Hızlandırma ({0})", "Research Speedup ({0})" } },
            { "item.name.training",     new[] { "Eğitim Hızlandırma ({0})", "Training Speedup ({0})" } },
            { "item.name.equip_rifle", new[] { "Av Tüfeği [PLACEHOLDER]", "Hunting Rifle [PLACEHOLDER]" } },
            { "item.name.shard_marcus", new[] { "Marcus Parçası [PLACEHOLDER]", "Marcus Shard [PLACEHOLDER]" } },
            { "item.name.special_crate", new[] { "Gizemli Sandık [PLACEHOLDER]", "Mystery Crate [PLACEHOLDER]" } },

            // ---- descriptions
            { "item.desc.grant", new[] { "{0} {1} ekler. Depo kapasitesini aşamaz.", "Adds {0} {1}. Cannot exceed storage capacity." } },
            { "item.desc.xp", new[] { "Seçili kahramana {0} deneyim verir. Deneyim çubuğunu aşan kısım boşa gider.", "Gives the chosen hero {0} experience. Anything above the full bar is wasted." } },
            { "item.desc.construction", new[] { "Çalışan bir inşaatı {0} kısaltır.", "Shortens a running construction by {0}." } },
            { "item.desc.research",     new[] { "Çalışan bir araştırmayı {0} kısaltır.", "Shortens a running research by {0}." } },
            { "item.desc.training",     new[] { "Çalışan bir birlik eğitimini {0} kısaltır.", "Shortens a running troop training by {0}." } },
            { "item.desc.general",      new[] { "Herhangi bir çalışan kuyruğu {0} kısaltır.", "Shortens any running queue by {0}." } },
            { "item.desc.locked", new[] { "Bu eşyanın kullanılacağı sistem henüz geliştirilmedi.", "The system that uses this item is not available yet." } },
            { "inventory.reason.noresearch", new[] { "Hızlandırılacak araştırma yok", "No running research to speed up" } },
            { "inventory.reason.notraining", new[] { "Hızlandırılacak eğitim yok", "No running training to speed up" } },
            { "inventory.reason.noqueue",    new[] { "Hızlandırılacak çalışan kuyruk yok", "No running queue to speed up" } },
            { "inventory.toast.research_speedup", new[] { "Araştırma {0} kısaldı", "Research shortened by {0}" } },
            { "inventory.toast.training_speedup", new[] { "Eğitim {0} kısaldı", "Training shortened by {0}" } },
            { "inventory.summary", new[] { "HIZLANDIRMA", "SPEED-UPS" } },

            // ---- inventory screen
            { "inventory.title", new[] { "Envanter", "Inventory" } },
            { "inventory.card.pack", new[] { "{0} Paketi", "{0} Pack" } },
            { "inventory.all", new[] { "Tümü", "All" } },
            { "inventory.empty", new[] { "Bu kategoride eşya yok.", "No items in this category." } },
            { "inventory.back", new[] { "Geri", "Back" } },
            { "inventory.owned", new[] { "Sahip olunan: {0}", "Owned: {0}" } },
            { "inventory.sources", new[] { "Kaynak: {0}", "Source: {0}" } },
            { "inventory.sources.none", new[] { "Şimdilik yalnız başlangıç hediyesi; başka kaynağı yok.", "For now only the starter gift; there is no other source yet." } },
            { "item.source.quest", new[] { "görev ödülleri", "quest rewards" } },
            { "item.cat.ability", new[] { "Yetenek Kitapları", "Ability Books" } },
            { "item.source.starter", new[] { "başlangıç hediyesi", "starter gift" } },
            { "item.source.shop", new[] { "mağaza", "shop" } },
            { "item.source.allianceshop", new[] { "ittifak mağazası", "alliance shop" } },
            { "item.source.heroduplicate", new[] { "tekrar eden kahraman çekilişi", "duplicate hero pulls" } },
            { "item.source.fuelrun", new[] { "yakıt seferi", "fuel runs" } },
            { "inventory.target", new[] { "Hedef seç:", "Choose a target:" } },
            { "inventory.use", new[] { "Kullan", "Use" } },
            { "inventory.use.multi", new[] { "Kullan ×{0}", "Use ×{0}" } },
            { "inventory.max", new[] { "MAKS", "MAX" } },
            { "inventory.locked", new[] { "Kilitli", "Locked" } },
            { "inventory.hero.target", new[] { "{0}  (Sv.{1}, {2}/{3} XP)", "{0}  (Lv.{1}, {2}/{3} XP)" } },
            { "inventory.job.target", new[] { "{0}  ({1})", "{0}  ({1})" } },

            // ---- reasons and toasts
            { "inventory.reason.notusable", new[] { "Bu eşya henüz kullanılamaz", "This item cannot be used yet" } },
            { "inventory.reason.notarget", new[] { "Önce bir hedef seç", "Choose a target first" } },
            { "inventory.reason.nojob", new[] { "Hızlandırılacak çalışan inşaat yok", "No running construction to speed up" } },
            { "inventory.reason.nohero", new[] { "Deneyim alabilecek kahraman yok", "No hero can take experience" } },
            { "inventory.reason.herofull", new[] { "Deneyim çubuğu dolu", "Experience bar is full" } },
            { "inventory.reason.storage", new[] { "Depoda yer yok", "Not enough storage room" } },
            { "inventory.reason.notenough", new[] { "Yeterli eşya yok", "Not enough items" } },
            { "inventory.reason.quantity", new[] { "Bu hedef için miktar çok yüksek", "Quantity is too high for this target" } },
            { "inventory.reason.ready", new[] { "Kullanıma hazır", "Ready to use" } },
            { "inventory.toast.pack", new[] { "+{0} {1}", "+{0} {1}" } },
            { "inventory.toast.xp", new[] { "{0}: +{1} deneyim", "{0}: +{1} experience" } },
            { "inventory.toast.speedup", new[] { "İnşaat {0} kısaldı", "Construction shortened by {0}" } },
            { "inventory.toast.failed", new[] { "Eşya kullanılamadı", "Item could not be used" } },
            { "item.name.ability_book", new[] { "Yetenek Kitabı", "Ability Book" } },
            { "item.desc.ability_book", new[] { "Kahraman yeteneklerini geliştirmek için kullanılır.", "Used to upgrade hero skills." } },

            // ---- hero screen additions (XP books replace the temporary training)
            { "heroes.xpbook", new[] { "XP Kitabı", "XP Book" } },
            { "heroes.cost.books", new[] { "XP kitapları: {0} XP", "XP books: {0} XP" } },
            { "heroes.reason.nobook", new[] { "XP kitabın yok. Envanter'deki kitaplar buradan kullanılır.", "You have no XP books. Books from the inventory are used here." } },

            // ---- hızlandırma özeti (envanter sağ alt "Hızlandırma" paneli)
            { "speedup.cat.general",      new[] { "Genel Hızlandırıcı",   "General Speedups" } },
            { "speedup.cat.construction", new[] { "İnşaat Hızlandırma",   "Construction Speedups" } },
            { "speedup.cat.research",     new[] { "Araştırma Hızlandırma", "Research Speedups" } },
            { "speedup.cat.training",     new[] { "Eğitim Hızlandırma",   "Training Speedups" } },

            // ---- hızlandırıcı seçici (UI-007)
            { "speedup.picker.title", new[] { "Hızlandırıcı Seç", "Choose a Speed-up" } },
            { "speedup.picker.empty", new[] { "Bu kuyruk için hızlandırıcın yok. Envanterden hızlandırıcı kazanabilirsin.", "You have no speed-up for this queue. Speed-ups come from your inventory." } },
            { "speedup.picker.used", new[] { "{0} kullanıldı", "{0} used" } },

            // ---- HUD çipleri ve görev izleyici (UI-005 / UI-006)
            { "progress.more", new[] { "+{0} daha", "+{0} more" } },
            { "tracker.title", new[] { "Görevler", "Quests" } },
            { "tracker.claim", new[] { "Ödülü al!", "Claim reward!" } },
            { "tracker.progress", new[] { "{0}/{1} tamamlandı", "{0}/{1} complete" } },
        };
    }
}

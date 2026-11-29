using System.Collections.Generic;

namespace Deadzone.Core
{
    /// <summary>PHASE 03.3 strings: hero equipment and its screen. Each entry is { turkish, english }.</summary>
    public static partial class Loc
    {
        private static readonly Dictionary<string, string[]> EquipmentTable = new Dictionary<string, string[]>
        {
            // ---- slots
            { "equip.slot.weapon", new[] { "Silah", "Weapon" } },
            { "equip.slot.helmet", new[] { "Kask", "Helmet" } },
            { "equip.slot.armor", new[] { "Zırh", "Armor" } },
            { "equip.slot.gloves", new[] { "Eldiven", "Gloves" } },
            { "equip.slot.boots", new[] { "Bot", "Boots" } },
            { "equip.slot.accessory", new[] { "Aksesuar", "Accessory" } },

            // ---- the 12 starting pieces
            { "equip.rifle_m4", new[] { "M4 Piyade Tüfeği", "M4 Infantry Rifle" } },
            { "equip.sniper_x9", new[] { "X9 Keskin Nişancı Tüfeği", "X9 Sniper Rifle" } },
            { "equip.helmet_combat", new[] { "Muharebe Kaskı", "Combat Helmet" } },
            { "equip.helmet_tactical", new[] { "Taktik Kask", "Tactical Helmet" } },
            { "equip.vest_kevlar", new[] { "Kevlar Yelek", "Kevlar Vest" } },
            { "equip.armor_titan", new[] { "Titan Plaka Zırh", "Titan Plate Armor" } },
            { "equip.gloves_field", new[] { "Saha Eldivenleri", "Field Gloves" } },
            { "equip.gloves_assault", new[] { "Hücum Eldivenleri", "Assault Gloves" } },
            { "equip.boots_patrol", new[] { "Devriye Botları", "Patrol Boots" } },
            { "equip.boots_recon", new[] { "Keşif Botları", "Recon Boots" } },
            { "equip.radio_field", new[] { "Saha Telsizi", "Field Radio" } },
            { "equip.medal_valor", new[] { "Yiğitlik Madalyası", "Medal of Valor" } },

            // ---- screen
            { "equip.title", new[] { "Ekipman", "Equipment" } },
            { "equip.header", new[] { "EKİPMAN", "EQUIPMENT" } },
            { "equip.empty", new[] { "Boş", "Empty" } },
            { "equip.back", new[] { "Geri", "Back" } },
            { "equip.equip", new[] { "Tak", "Equip" } },
            { "equip.unequip", new[] { "Çıkar", "Unequip" } },
            { "equip.upgrade", new[] { "Geliştir", "Upgrade" } },
            { "equip.craft", new[] { "Üret", "Craft" } },
            { "equip.craft.cost", new[] { "Üretim: {0}", "Craft: {0}" } },
            { "equip.level", new[] { "Sv. {0}/{1}", "Lv. {0}/{1}" } },
            { "equip.worn_by", new[] { "{0} üzerinde", "on {0}" } },
            { "equip.none", new[] { "Bu yuva için ekipman yok.", "No equipment for this slot." } },
            { "equip.pick", new[] { "Karşılaştırmak için bir ekipman seç.", "Select a piece to compare." } },
            { "equip.compare", new[] { "Kahraman gücü: {0} → {1}", "Hero power: {0} → {1}" } },
            { "equip.cost", new[] { "Geliştirme: {0}", "Upgrade: {0}" } },
            { "equip.maxlevel", new[] { "Azami seviyeye ulaşıldı.", "Maximum level reached." } },
            { "equip.bonus", new[] { "Bonus", "Bonus" } },

            // ---- reasons and toasts
            { "equip.reason.elsewhere", new[] { "Başka bir kahramanda takılı; önce oradan çıkar.", "Worn by another hero; unequip it there first." } },
            { "equip.reason.worn", new[] { "Bu kahramanda zaten takılı.", "Already worn by this hero." } },
            { "equip.reason.resources", new[] { "Geliştirme için yeterli kaynak yok.", "Not enough resources to upgrade." } },
            { "equip.reason.craft.resources", new[] { "Üretim için yeterli kaynak yok.", "Not enough resources to craft." } },
            { "equip.reason.max", new[] { "Bu ekipman azami seviyede.", "This piece is at its maximum level." } },
            { "equip.reason.failed", new[] { "İşlem yapılamadı.", "The action could not be done." } },
            { "equip.toast.equipped", new[] { "{0} takıldı.", "{0} equipped." } },
            { "equip.toast.unequipped", new[] { "{0} çıkarıldı.", "{0} unequipped." } },
            { "equip.toast.upgraded", new[] { "{0} geliştirildi: Sv. {1}", "{0} upgraded: Lv. {1}" } },
            { "equip.toast.crafted", new[] { "{0} üretildi.", "{0} crafted." } },
            // ---- 3D hero preview
            { "heropreview.hint", new[] { "Döndürmek için sürükle · yakınlaştırmak için kıstır", "Drag to turn · pinch to zoom" } },
            { "heropreview.equipment", new[] { "Ekipman", "Equipment" } },
            { "heropreview.empty", new[] { "boş", "empty" } },
            { "heropreview.power", new[] { "Güç {0}", "Power {0}" } },
            { "heropreview.tag", new[] { "3D", "3D" } },
            // ---- sets (03.3.2)
            { "equip.set.patrol", new[] { "Devriye Takımı", "Patrol Set" } },
            { "equip.set.recon", new[] { "Keşif Takımı", "Recon Set" } },
            { "equip.set.line", new[] { "{0} ({1}/{2})", "{0} ({1}/{2})" } },
            { "equip.set.tier", new[] { "{0} parça: {1}", "{0} pieces: {1}" } },
            // ---- lock and dismantle (03.3.3)
            { "equip.lock", new[] { "Kilitle", "Lock" } },
            { "equip.unlock", new[] { "Kilidi Aç", "Unlock" } },
            { "equip.dismantle", new[] { "Sök", "Dismantle" } },
            { "equip.dismantle.confirm", new[] { "Onayla: Sök", "Confirm Dismantle" } },
            { "equip.dismantle.preview", new[] { "Sökülürse iade: {0}. Onaylamak için tekrar dokun.", "Refund if dismantled: {0}. Tap again to confirm." } },
            { "equip.locked.tag", new[] { "Kilitli", "Locked" } },
            { "equip.reason.locked", new[] { "Kilitli parça sökülemez; önce kilidi aç.", "A locked piece cannot be dismantled; unlock it first." } },
            { "equip.reason.inuse", new[] { "Takılı parça sökülemez; önce çıkar.", "A worn piece cannot be dismantled; unequip it first." } },
            { "equip.reason.storagefull", new[] { "Depo dolu: iade sığmıyor.", "Storage is full: the refund would not fit." } },
            { "equip.bulk", new[] { "Boştakileri Sök", "Dismantle Spare" } },
            { "equip.bulk.confirm", new[] { "Onayla: {0} Parça", "Confirm: {0} pieces" } },
            { "equip.bulk.preview", new[] { "{0} boşta parça ({2} ve altı) sökülecek; takılı ve kilitli olanlar korunur. İade: {1}. Onaylamak için tekrar dokun.", "{0} spare pieces ({2} and below) will go; worn and locked ones are kept. Refund: {1}. Tap again to confirm." } },
            { "equip.bulk.none", new[] { "Sökülecek boşta parça yok.", "No spare pieces to dismantle." } },
            { "equip.toast.bulk", new[] { "{0} parça söküldü. İade: {1}", "{0} pieces dismantled. Refund: {1}" } },
            { "equip.toast.dismantled", new[] { "{0} söküldü. İade: {1}", "{0} dismantled. Refund: {1}" } },
            { "equip.toast.locked", new[] { "{0} kilitlendi.", "{0} locked." } },
            { "equip.toast.unlocked", new[] { "{0} kilidi açıldı.", "{0} unlocked." } },
        };
    }
}
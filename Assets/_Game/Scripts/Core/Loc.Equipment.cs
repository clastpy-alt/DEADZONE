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
            { "equip.reason.max", new[] { "Bu ekipman azami seviyede.", "This piece is at its maximum level." } },
            { "equip.reason.failed", new[] { "İşlem yapılamadı.", "The action could not be done." } },
            { "equip.toast.equipped", new[] { "{0} takıldı.", "{0} equipped." } },
            { "equip.toast.unequipped", new[] { "{0} çıkarıldı.", "{0} unequipped." } },
            { "equip.toast.upgraded", new[] { "{0} geliştirildi: Sv. {1}", "{0} upgraded: Lv. {1}" } },
        };
    }
}

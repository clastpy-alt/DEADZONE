using System.Collections.Generic;

namespace Deadzone.Core
{
    /// <summary>PHASE 03.1 strings: heroes and the hero screen. Each entry is { turkish, english }.</summary>
    public static partial class Loc
    {
        private static readonly Dictionary<string, string[]> HeroTable = new Dictionary<string, string[]>
        {
            // ---- heroes
            { "hero.marcus", new[] { "Marcus", "Marcus" } },
            { "hero.marcus.desc", new[] { "Cephede önde savaşan, birliklerini cesaretle yöneten piyade komutanı.", "An infantry commander who leads from the front and keeps his troops together." } },
            { "hero.raven", new[] { "Raven", "Raven" } },
            { "hero.raven.desc", new[] { "Uzak mesafeden tek atışla hedefi etkisiz hale getiren keskin nişancı.", "A sharpshooter who removes a target with a single shot from far away." } },
            { "hero.viktor", new[] { "Viktor", "Viktor" } },
            { "hero.viktor.desc", new[] { "Ağır silahlar ve top atışlarında uzmanlaşmış, zırhlı bir asker.", "An armoured soldier specialised in heavy weapons and barrages." } },
            { "hero.class.infantry", new[] { "Piyade Komutanı", "Infantry Commander" } },
            { "hero.class.sniper", new[] { "Keskin Nişancı", "Sniper" } },
            { "hero.class.heavy", new[] { "Ağır Silah Uzmanı", "Heavy Weapons Expert" } },

            // ---- abilities ({0} = percentage)
            { "ability.rally_cry", new[] { "Savaş Narası", "Rally Cry" } },
            { "ability.rally_cry.desc", new[] { "Birliklerin saldırısını %{0} artırır.", "Raises troop attack by {0}%." } },
            { "ability.veteran", new[] { "Savaş Tecrübesi", "Veteran Leadership" } },
            { "ability.veteran.desc", new[] { "Liderliği %{0} artırır.", "Raises leadership by {0}%." } },
            { "ability.headshot", new[] { "İsabetli Atış", "Headshot" } },
            { "ability.headshot.desc", new[] { "Hedefe %{0} hasar verir.", "Deals {0}% damage to a target." } },
            { "ability.eagle_eye", new[] { "Kartal Gözü", "Eagle Eye" } },
            { "ability.eagle_eye.desc", new[] { "Kritik vuruş şansını %{0} artırır.", "Raises critical hit chance by {0}%." } },
            { "ability.barrage", new[] { "Top Ateşi", "Barrage" } },
            { "ability.barrage.desc", new[] { "Bölgeye %{0} hasar verir.", "Deals {0}% damage in an area." } },
            { "ability.armor_plating", new[] { "Zırh Plakası", "Armor Plating" } },
            { "ability.armor_plating.desc", new[] { "Savunmayı %{0} artırır.", "Raises defense by {0}%." } },

            // ---- hero screen
            { "heroes.title", new[] { "Kahramanlar", "Heroes" } },
            { "heroes.back", new[] { "Geri", "Back" } },
            { "heroes.level", new[] { "Seviye {0}/{1}", "Level {0}/{1}" } },
            { "heroes.power", new[] { "Güç: {0}", "Power: {0}" } },
            { "heroes.stat.attack", new[] { "Saldırı", "Attack" } },
            { "heroes.stat.defense", new[] { "Savunma", "Defense" } },
            { "heroes.stat.health", new[] { "Sağlık", "Health" } },
            { "heroes.stat.leadership", new[] { "Liderlik", "Leadership" } },
            { "heroes.abilities", new[] { "Yetenekler", "Abilities" } },
            { "heroes.ability.active", new[] { "Aktif", "Active" } },
            { "heroes.ability.passive", new[] { "Pasif", "Passive" } },
            { "heroes.ability.cooldown", new[] { "{0} sn bekleme", "{0}s cooldown" } },
            { "heroes.ability.locked", new[] { "{0}. yıldızda açılır", "Unlocks at star {0}" } },
            { "heroes.train", new[] { "Eğit", "Train" } },
            { "heroes.levelup", new[] { "Seviye Yükselt", "Level Up" } },
            { "heroes.maxlevel", new[] { "Azami seviye", "Max level" } },
            { "heroes.cost.levelup", new[] { "Seviye yükseltme: {0}", "Level-up cost: {0}" } },
            { "heroes.cost.train", new[] { "Eğitim (+{0} XP): {1}", "Training (+{0} XP): {1}" } },
            { "heroes.reason.xp", new[] { "Deneyim çubuğu dolmalı", "Experience bar must be full" } },
            { "heroes.reason.xpfull", new[] { "Deneyim dolu: seviye yükselt", "Experience full: level up" } },
            { "heroes.reason.resources", new[] { "Yetersiz kaynak", "Not enough resources" } },
            { "heroes.reason.max", new[] { "Bu kahraman azami seviyede", "This hero is at max level" } },
            { "heroes.toast.levelup", new[] { "{0} seviye {1} oldu!", "{0} reached level {1}!" } },
            { "heroes.toast.trained", new[] { "{0}: +{1} deneyim", "{0}: +{1} experience" } },
            { "heroes.empty", new[] { "Henüz kahramanın yok.", "You have no heroes yet." } },
        };
    }
}

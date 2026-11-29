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
            { "hero.nyx", new[] { "Nyx", "Nyx" } },
            { "hero.nyx.desc", new[] { "Cephede birliklere tıbbi destek sağlayan saha sıhhiyecisi.", "A field medic who provides medical support on the front line." } },
            { "hero.engineer", new[] { "Engineer", "Engineer" } },
            { "hero.engineer.desc", new[] { "Birlik ekipmanlarının bakım ve onarımından sorumlu saha mühendisi.", "A field engineer responsible for maintaining and repairing squad equipment." } },
            { "hero.mira", new[] { "Mira", "Mira" } },
            { "hero.mira.desc", new[] { "Havadan keşif yapan ve birliğe bilgi aktaran dron operatörü.", "A drone operator who scouts from the air and relays information to the squad." } },
            { "hero.class.infantry", new[] { "Piyade Komutanı", "Infantry Commander" } },
            { "hero.class.sniper", new[] { "Keskin Nişancı", "Sniper" } },
            { "hero.class.heavy", new[] { "Ağır Silah Uzmanı", "Heavy Weapons Expert" } },
            { "hero.class.medic", new[] { "Savaş Doktoru", "Combat Medic" } },
            { "hero.class.engineer", new[] { "Askerî Mühendis", "Military Engineer" } },
            { "hero.class.drone", new[] { "Drone Uzmanı", "Drone Specialist" } },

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
            { "heroes.levelup", new[] { "Seviye Yükselt", "Level Up" } },
            { "heroes.maxlevel", new[] { "Azami seviye", "Max level" } },
            { "heroes.cost.levelup", new[] { "Seviye yükseltme: {0}", "Level-up cost: {0}" } },
            { "heroes.reason.xp", new[] { "Deneyim çubuğu dolmalı", "Experience bar must be full" } },
            { "heroes.reason.xpfull", new[] { "Deneyim dolu: seviye yükselt", "Experience full: level up" } },
            { "heroes.reason.resources", new[] { "Yetersiz kaynak", "Not enough resources" } },
            { "heroes.reason.hq", new[] { "Karargâh seviyesi yetersiz: karargâhı yükselt", "Headquarters level too low: upgrade it" } },
            { "heroes.reason.max", new[] { "Bu kahraman azami seviyede", "This hero is at max level" } },
            { "heroes.toast.levelup", new[] { "{0} seviye {1} oldu!", "{0} reached level {1}!" } },
            { "heroes.toast.trained", new[] { "{0}: +{1} deneyim", "{0}: +{1} experience" } },
            { "heroes.empty", new[] { "Henüz kahramanın yok.", "You have no heroes yet." } },

            // ---- hero card grid
            { "heroes.grid.all", new[] { "Tümü", "All" } },
            { "heroes.grid.cls.0", new[] { "Piyade", "Infantry" } },
            { "heroes.grid.cls.1", new[] { "Nişancı", "Sniper" } },
            { "heroes.grid.cls.2", new[] { "Ağır", "Heavy" } },
            { "heroes.grid.cls.3", new[] { "Doktor", "Medic" } },
            { "heroes.grid.cls.4", new[] { "Mühendis", "Engineer" } },
            { "heroes.grid.cls.5", new[] { "Drone", "Drone" } },
            { "heroes.grid.sort.quality", new[] { "Kalite", "Quality" } },
            { "heroes.grid.sort.level", new[] { "Seviye", "Level" } },
            { "heroes.grid.sort.power", new[] { "Güç", "Power" } },
            { "heroes.grid.count", new[] { "Kahraman: {0}/{1}", "Heroes: {0}/{1}" } },
            { "heroes.grid.empty", new[] { "Bu türde kahraman yok.", "No heroes of this class." } },
            { "heroes.grid.cardlevel", new[] { "Sv. {0}", "Lv. {0}" } },
            { "herodetail.tab.stats", new[] { "İstatistikler", "Statistics" } },
            { "herodetail.tab.abilities", new[] { "Yetenekler", "Abilities" } },
            { "herodetail.tab.parts", new[] { "Parçalar", "Parts" } },
            { "herodetail.level", new[] { "{0}. sv", "Lv. {0}" } },
            { "herodetail.levelcap", new[] { "Sınır: {0}", "Cap: {0}" } },
            { "herodetail.stat.force", new[] { "Kuvvet Büyüklüğü", "Force Size" } },
            { "herodetail.requires", new[] { "Gerektirir", "Requires" } },
            { "herodetail.require.hq", new[] { "Karargâh seviye {0}", "Headquarters level {0}" } },
            { "herodetail.go", new[] { "Git", "Go" } },
            { "herodetail.go.hint", new[] { "Karargâha dokun ve yükselt.", "Tap the Headquarters and upgrade it." } },
            { "herodetail.skill.raised", new[] { "Yetenek yükseltildi!", "Ability upgraded!" } },
            { "heroes.grid.squad", new[] { "Kadro", "Squad" } },
        };
    }
}

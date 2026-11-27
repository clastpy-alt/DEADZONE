using System.Collections.Generic;

namespace Deadzone.Core
{
    public static partial class Loc
    {
        private static readonly Dictionary<string, string[]> CombatTable = new Dictionary<string, string[]>
        {
            { "zombie.walker", new[] { "Yürüyen", "Walker" } },
            { "zombie.runner", new[] { "Koşucu", "Runner" } },
            { "zombie.armoredinfected", new[] { "Zırhlı Enfekte", "Armored Infected" } },
            { "zombie.toxicinfected", new[] { "Zehirli Enfekte", "Toxic Infected" } },
            { "zombie.stalker", new[] { "Takipçi", "Stalker" } },
            { "zombie.screamer", new[] { "Çığlıkçı", "Screamer" } },
            { "zombie.mutantbrute", new[] { "Mutant Cani", "Mutant Brute" } },
            { "zombie.alphamutant", new[] { "Alfa Mutant", "Alpha Mutant" } },
            { "zombie.titanboss", new[] { "Titan Patron", "Titan Boss" } },
            { "mil.cancel", new[] { "İptal", "Cancel" } },
            { "mil.none", new[] { "Yok", "None" } },
            { "mil.hero.add", new[] { "Takıma Ekle", "Add to Squad" } },
            { "mil.hero.remove", new[] { "Takımdan Çıkar", "Remove" } },
            { "combat.title", new[] { "Savaş", "Battle" } },
            { "combat.squad", new[] { "Takım", "Squad" } },
            { "combat.capacity", new[] { "Kapasite: {0} / {1}", "Capacity: {0} / {1}" } },
            { "combat.front", new[] { "Ön Hat", "Frontline" } },
            { "combat.back", new[] { "Arka Hat", "Backline" } },
            { "combat.preset.balanced", new[] { "Dengeli", "Balanced" } },
            { "combat.preset.assault", new[] { "Saldırı", "Assault" } },
            { "combat.preset.fortress", new[] { "Kale", "Fortress" } },
            { "combat.synergy", new[] { "Sinerji: +%{0}", "Synergy: +{0}%" } },
            { "combat.stage", new[] { "Bölüm {0}", "Stage {0}" } },
            { "combat.fight", new[] { "Savaş", "Fight" } },
            { "combat.energy", new[] { "Enerji: {0}", "Energy: {0}" } },
            { "combat.victory", new[] { "ZAFER", "VICTORY" } },
            { "combat.defeat", new[] { "YENİLGİ", "DEFEAT" } },
            { "combat.rounds", new[] { "Tur: {0}", "Rounds: {0}" } },
            { "combat.casualties", new[] { "Kayıplar", "Casualties" } },
            { "combat.injured", new[] { "Yaralılar", "Injured" } },
            { "combat.rewards", new[] { "Ödüller", "Rewards" } },
            { "combat.reports", new[] { "Savaş Raporları", "Battle Reports" } },
            { "combat.tower", new[] { "Savunma Kulesi", "Defense Tower" } },
            { "combat.wall", new[] { "Savunma Duvarı", "Defense Wall" } },
            { "combat.wave", new[] { "Dalga {0}", "Wave {0}" } },
            { "combat.defend", new[] { "Üssü Savun", "Defend Base" } },
            { "combat.basehealth", new[] { "Üs Sağlığı: {0} / {1}", "Base Health: {0} / {1}" } },
            { "combat.repair", new[] { "Onar", "Repair" } },
            { "combat.hospital", new[] { "Hastane", "Hospital" } },
            { "combat.heal", new[] { "Tedavi Et", "Heal" } },
            { "combat.block.StageLocked", new[] { "Önce önceki bölümü bitir.", "Clear the previous stage first." } },
            { "combat.block.EmptySquad", new[] { "Takım boş.", "The squad is empty." } },
            { "combat.block.NotEnoughEnergy", new[] { "Enerji yetersiz.", "Not enough energy." } },
            { "combat.block.BaseOverrun", new[] { "Üs yıkıldı, önce onar.", "The base is overrun; repair it first." } },
            { "combat.block.UnknownStage", new[] { "Bilinmeyen bölüm.", "Unknown stage." } }
        };
    }
}

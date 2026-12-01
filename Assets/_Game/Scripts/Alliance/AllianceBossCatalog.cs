using System.Collections.Generic;

namespace Deadzone.Alliance
{
    /// <summary>AL.06 boss catalog: five alliance bosses rotate weekly.</summary>
    public sealed class AllianceBossDefinition
    {
        public string id;
        public string nameKey;
        public string elementKey;
        public float hpScale = 1f;
        public float damageScale = 1f;
    }

    public static class AllianceBossCatalog
    {
        public static readonly AllianceBossDefinition[] All =
        {
            new AllianceBossDefinition { id = "titan", nameKey = "alliance.boss.titan", elementKey = "alliance.element.earth", hpScale = 1f, damageScale = 1f },
            new AllianceBossDefinition { id = "venom", nameKey = "alliance.boss.venom", elementKey = "alliance.element.toxin", hpScale = 0.85f, damageScale = 1.15f },
            new AllianceBossDefinition { id = "frostborn", nameKey = "alliance.boss.frostborn", elementKey = "alliance.element.frost", hpScale = 1.1f, damageScale = 0.9f },
            new AllianceBossDefinition { id = "abomination", nameKey = "alliance.boss.abomination", elementKey = "alliance.element.mutation", hpScale = 1.25f, damageScale = 0.85f },
            new AllianceBossDefinition { id = "patient_zero", nameKey = "alliance.boss.patientzero", elementKey = "alliance.element.bio", hpScale = 1.4f, damageScale = 1.1f }
        };

        public const int WeekSeconds = 7 * 24 * 3600;

        public static long WeekOf(long utcSeconds) => utcSeconds / WeekSeconds;

        /// <summary>Deterministic weekly rotation; the same week always brings the same boss.</summary>
        public static AllianceBossDefinition BossForWeek(long utcSeconds)
        {
            int index = (int)(WeekOf(utcSeconds) % All.Length);
            if (index < 0) index += All.Length;
            return All[index];
        }

        public static AllianceBossDefinition Get(string id)
        {
            foreach (AllianceBossDefinition boss in All) if (boss.id == id) return boss;
            return All[0];
        }
    }
}

using System;
using System.Collections.Generic;
using Deadzone.SaveSystem;
using Deadzone.Troops;

namespace Deadzone.Combat
{
    /// <summary>Explicit values: never renumber.</summary>
    public enum FormationPreset { Balanced = 0, Assault = 1, Fortress = 2 }

    [Serializable]
    public sealed class SquadSlotData
    {
        public string troopId;
        public long count;
        public CombatRow row;
    }

    /// <summary>The player's battle squad: up to three heroes and troop slots (save data). Troops stay in the stock until they are lost.</summary>
    [Serializable]
    public sealed class SquadData
    {
        public List<string> heroIds = new List<string>();
        public List<SquadSlotData> slots = new List<SquadSlotData>();
        public FormationPreset preset = FormationPreset.Balanced;
        /// <summary>Saved squad layouts (04.2.2). Optional: saves without the list load with none.</summary>
        public List<SquadTemplateData> templates = new List<SquadTemplateData>();
    }

    /// <summary>A saved squad layout: formation, heroes and troop slots with their rows. Counts are wishes; loading checks them against the stock.</summary>
    [Serializable]
    public sealed class SquadTemplateData
    {
        public bool used;
        public FormationPreset preset = FormationPreset.Balanced;
        public List<string> heroIds = new List<string>();
        public List<SquadSlotData> slots = new List<SquadSlotData>();
    }

    [Serializable]
    public sealed class HealingJobData
    {
        public string jobId;
        public string troopId;
        public long quantity;
        public long startUtc;
        public long endUtc;
        public List<ResourceAmount> paid = new List<ResourceAmount>();
    }

    [Serializable]
    public sealed class BattleReportLine
    {
        public string nameKey;
        public CombatSide side;
        public bool isHero;
        public bool isStructure;
        public int row;          // CombatRow
        public long initial;
        public long lost;
        public long damage;
    }

    [Serializable]
    public sealed class BattleReportData
    {
        public string reportId;
        public string title;
        public long utc;
        public bool victory;
        public int rounds;
        public long damageDealt;
        public long damageTaken;
        public List<BattleReportLine> lines = new List<BattleReportLine>();
        public List<TroopStackData> casualties = new List<TroopStackData>();
        public List<TroopStackData> injured = new List<TroopStackData>();
        public List<ResourceAmount> rewards = new List<ResourceAmount>();
        public long heroExperience;
        /// <summary>Timeline round in which the front line fell while the back line still stood (-1 = never / unknown). Computed while the fight is fresh, saved with the report.</summary>
        public int frontFellRound = -1;
        /// <summary>Replay data of the fight that was just played (not saved): alive counts per round, same order as lines.</summary>
        [NonSerialized] public List<long[]> timeline;
    }

    /// <summary>Save-version-8 combat progress.</summary>
    [Serializable]
    public sealed class CombatProgressData
    {
        public int clearedStage;
        public int defenseWave = 1;
        public long baseHealth = -1; // -1 = full, resolved by the service
        public int battlesWon;
        public int battlesLost;
    }
}

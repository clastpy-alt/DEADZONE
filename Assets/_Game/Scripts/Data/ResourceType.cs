namespace Deadzone.Data
{
    /// <summary>Explicit values: these are persisted in save files, never renumber.</summary>
    public enum ResourceType
    {
        Food = 0,
        Wood = 1,
        Steel = 2,
        Fuel = 3,
        Gold = 4,
        Diamonds = 5,
        Energy = 6,
        AllianceCredits = 7,
        VipPoints = 8,
        /// <summary>Drone training material (stage drops, chests). Old saves have none: the wallet reads a missing entry as 0.</summary>
        TrainingData = 9,
        /// <summary>Battle chip: drone currency earned from VIP, daily quests and the alliance shop.</summary>
        BattleChip = 10
    }
}

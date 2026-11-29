namespace Deadzone.Heroes
{
    /// <summary>Explicit values are persisted by design data; never renumber.</summary>
    public enum HeroClass
    {
        InfantryCommander = 0,
        Sniper = 1,
        HeavyWeapons = 2,
        Medic = 3,
        Engineer = 4,
        DroneOperator = 5
    }

    public enum HeroAbilityKind { Active = 0, Passive = 1 }

    /// <summary>What an ability will do once combat exists (PHASE 04+). Only data for now.</summary>
    public enum HeroAbilityEffect
    {
        None = 0,
        AttackBoost = 1,
        DefenseBoost = 2,
        HealthBoost = 3,
        LeadershipBoost = 4,
        DirectDamage = 5,
        AreaDamage = 6,
        CriticalChance = 7
    }

    public enum HeroActionResult
    {
        Success = 0,
        UnknownHero,
        NotOwned,
        MaxLevel,
        ExperienceFull,
        NotEnoughExperience,
        NotEnoughResources,
        Busy,
        /// <summary>The headquarters level allows no higher hero level yet (5 hero levels per headquarters level).</summary>
        HeadquartersTooLow
    }
}

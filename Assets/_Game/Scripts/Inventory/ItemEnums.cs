namespace Deadzone.Inventory
{
    /// <summary>Explicit values: stored in item assets, never renumber.</summary>
    public enum ItemCategory
    {
        ResourcePack = 0,
        HeroXpBook = 1,
        ConstructionSpeedup = 2,
        ResearchSpeedup = 3,
        TrainingSpeedup = 4,
        Equipment = 5,
        HeroShard = 6,
        Special = 7,
        RecruitmentTicket = 8,
        AbilityBook = 9
    }

    /// <summary>What using the item does. None = the system that would use it does not exist yet, so the item cannot be used.</summary>
    public enum ItemEffect
    {
        None = 0,
        GrantResource = 1,
        HeroExperience = 2,
        ConstructionSpeedup = 3,
        ResearchSpeedup = 4,
        TrainingSpeedup = 5
    }

    /// <summary>What kind of target the player has to pick before using the item.</summary>
    public enum ItemTargetKind
    {
        None,
        Hero,
        Construction,
        Research,     // no explicit target — applies to the running research job
        Training      // target = jobId of the running training queue
    }

    public enum ItemUseResult
    {
        Success,
        UnknownItem,
        NotOwned,
        NotEnoughItems,
        InvalidQuantity,
        QuantityTooHigh,
        NotUsable,
        NoTarget,
        InvalidTarget,
        TargetFull,
        StorageFull,
        Busy
    }

    /// <summary>Result of a use attempt: how many items were consumed and the total effect (resource units, XP or seconds).</summary>
    public readonly struct ItemUseOutcome
    {
        public readonly ItemUseResult result;
        public readonly int used;
        public readonly long effect;

        public ItemUseOutcome(ItemUseResult result, int used = 0, long effect = 0)
        {
            this.result = result;
            this.used = used;
            this.effect = effect;
        }

        public bool Success => result == ItemUseResult.Success;
    }
}

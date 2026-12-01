namespace Deadzone.Inventory
{
    /// <summary>Explicit values: stored in item assets, never renumber.</summary>
    public enum ItemCategory
    {
        ResourcePack = 0,
        HeroXpBook = 1,
        ConstructionSpeedup = 2,   // only construction
        ResearchSpeedup = 3,       // only research / technology
        TrainingSpeedup = 4,       // only troop training
        Equipment = 5,
        HeroShard = 6,
        Special = 7,
        RecruitmentTicket = 8,
        AbilityBook = 9,
        GeneralSpeedup = 10,       // any queue (construction / research / training)
        VipPoints = 11,
        OfficerXp = 12,
        CommanderToken = 13,
        GatherBoost = 14,
        ShardChest = 15,
        Scrap = 16
    }

    /// <summary>What using the item does. None = the system that would use it does not exist yet, so the item cannot be used.</summary>
    public enum ItemEffect
    {
        None = 0,
        GrantResource = 1,
        HeroExperience = 2,
        ConstructionSpeedup = 3,
        ResearchSpeedup = 4,
        TrainingSpeedup = 5,
        GeneralSpeedup = 6,        // applies to whichever queue the player selects
        AddVipPoints = 7,
        AddRandomResource = 8,
        AddOfficerXp = 9,
        AddCommanderToken = 10,
        AddGatherBoost = 11,
        OpenShardChest = 12
    }

    /// <summary>What kind of target the player has to pick before using the item.</summary>
    public enum ItemTargetKind
    {
        None,
        Hero,
        Construction,
        Research,       // applies to the running research job (no explicit target needed)
        Training,       // target = jobId of the running training queue
        AnyQueue,       // general speedup: player picks construction / research / training
        March = 6       // explicit value: a running world march (march speedups)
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

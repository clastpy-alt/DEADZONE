namespace Deadzone.Equipment
{
    /// <summary>Explicit values are persisted by design data; never renumber.</summary>
    public enum EquipmentSlot
    {
        Weapon = 0,
        Helmet = 1,
        Armor = 2,
        Gloves = 3,
        Boots = 4,
        Accessory = 5
    }

    public enum EquipmentResult
    {
        Success = 0,
        UnknownHero,
        UnknownEquipment,
        UnknownDefinition,
        EquippedElsewhere,
        AlreadyEquipped,
        NotEquipped,
        MaxLevel,
        NotEnoughResources,
        Busy,
        /// <summary>Dismantling is refused for a piece a hero wears.</summary>
        InUse,
        /// <summary>The piece is locked by the player and is skipped by every dismantle.</summary>
        Locked,
        /// <summary>The refund would not fit in storage; nothing is dismantled so nothing is lost.</summary>
        StorageFull,
        /// <summary>No crafting recipe with this id (or none for the requested output).</summary>
        UnknownRecipe
    }
}
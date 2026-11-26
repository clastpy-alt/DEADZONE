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
        Busy
    }
}

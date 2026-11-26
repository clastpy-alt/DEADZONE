using System;

namespace Deadzone.Inventory
{
    /// <summary>One stack in the player's inventory (save data). Only the id and the amount are stored; everything else comes from the ItemDefinition.</summary>
    [Serializable]
    public sealed class InventoryItemData
    {
        public string itemId;
        public int amount;
    }
}

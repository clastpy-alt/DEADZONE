using System;

namespace Deadzone.Equipment
{
    /// <summary>
    /// One piece of equipment the player owns (save data). The 'equippedHeroId' lives ON the piece, so a piece can by construction
    /// be worn by at most one hero. Stats are never stored: they are derived from the definition and the level.
    /// </summary>
    [Serializable]
    public sealed class EquipmentInstanceData
    {
        public string instanceId;
        public string definitionId;
        public int level = 1;
        /// <summary>Empty = in the bag.</summary>
        public string equippedHeroId;

        public bool IsEquipped => !string.IsNullOrEmpty(equippedHeroId);
    }
}

namespace Deadzone.Drones
{
    /// <summary>One combat drone slot (0..4). Level 0 = not yet activated on an unlocked slot.</summary>
    [System.Serializable]
    public sealed class DroneSlotData
    {
        public int slot;
        public int level;
    }
}
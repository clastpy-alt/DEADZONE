using UnityEngine;

namespace Deadzone.Visuals
{
    /// <summary>Licensed walking zombie for the world-map close-up (DZ-005). Lives in the git-ignored Fab folder; absent = primitives only.</summary>
    [CreateAssetMenu(menuName = "DEADZONE/World Map Zombie Set", fileName = "WorldMapZombies")]
    public sealed class WorldMapZombieSet : ScriptableObject
    {
        public const string ResourcePath = "WorldMapZombies";
        public GameObject walker;
        [Tooltip("Height in map cells (the primitive horde zombie is about 0.4).")]
        public float height = 0.42f;

        private static WorldMapZombieSet loaded;
        private static bool loadAttempted, overrideActive;
        private static WorldMapZombieSet overrideSet;

        public static WorldMapZombieSet Active
        {
            get
            {
                if (overrideActive) return overrideSet;
                if (!loadAttempted) { loadAttempted = true; loaded = Resources.Load<WorldMapZombieSet>(ResourcePath); }
                return loaded;
            }
        }

        public static void OverrideForTests(WorldMapZombieSet set) { overrideActive = true; overrideSet = set; }
        public static void ClearOverrideForTests() { overrideActive = false; overrideSet = null; }
    }
}

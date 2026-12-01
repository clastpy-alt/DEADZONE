using System.Collections.Generic;
using Deadzone.SaveSystem;

namespace Deadzone.World
{
    /// <summary>
    /// WM.09 save migration: every open-world list/timestamp is brought into a safe state once, so old saves
    /// (before the large world existed) load without null lists, negative timestamps or out-of-bounds tiles.
    /// Idempotent: running it again changes nothing.
    /// </summary>
    public static class WorldSaveMigration
    {
        public static bool Ensure(PlayerData data)
        {
            if (data == null) return false;
            bool changed = false;
            if (data.world == null) { data.world = new WorldProgressData(); changed = true; }
            WorldProgressData world = data.world;

            changed |= Fill(ref world.missions);
            changed |= Fill(ref world.bookmarks);
            changed |= Fill(ref world.objectives);
            changed |= Fill(ref world.scouts);
            if (world.missions == null) { world.missions = new List<WorldMissionData>(); changed = true; }

            int before = world.missions.Count + world.bookmarks.Count + world.scouts.Count;
            world.missions.RemoveAll(m => m == null || string.IsNullOrEmpty(m.missionId) || !WorldGrid.InBounds(m.targetX, m.targetY));
            world.bookmarks.RemoveAll(b => b == null || string.IsNullOrEmpty(b.name) || !WorldGrid.InBounds(b.x, b.y));
            world.scouts.RemoveAll(s => s == null || string.IsNullOrEmpty(s.entityId) || !WorldGrid.InBounds(s.x, s.y));
            changed |= world.missions.Count + world.bookmarks.Count + world.scouts.Count != before;

            if (world.shieldUntilUtc < 0) { world.shieldUntilUtc = 0; changed = true; }
            if (world.lastRelocateUtc < 0) { world.lastRelocateUtc = 0; changed = true; }
            if (!WorldGrid.InBounds(world.baseX, world.baseY))
            {
                world.baseX = WorldSettings.WorldCenter.x;
                world.baseY = WorldSettings.WorldCenter.y;
                changed = true;
            }
            return changed;
        }

        private static bool Fill<T>(ref List<T> list)
        {
            if (list != null) return false;
            list = new List<T>();
            return true;
        }
    }
}

using System.Collections.Generic;
using Deadzone.Alliance;
using Deadzone.Core;
using Deadzone.World;

namespace Deadzone.UI
{
    /// <summary>
    /// Roadmap #7: links StrategicLocation map nodes to the alliance territory zones so the map shows who
    /// holds each one. The mapping is stable (node order → zone index) and read-only.
    /// </summary>
    public static class WorldTerritory
    {
        private static readonly List<WorldNode> strategic = new List<WorldNode>();

        private static List<WorldNode> Strategic()
        {
            if (strategic.Count > 0) return strategic;
            foreach (WorldNode node in WorldMap.Nodes)
                if (node.kind == WorldNodeKind.StrategicLocation) strategic.Add(node);
            strategic.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            return strategic;
        }

        /// <summary>The territory zone shown for a strategic node (null for other node kinds or before the game starts).</summary>
        public static TerritoryZoneData ZoneFor(WorldNode node)
        {
            if (node == null || node.kind != WorldNodeKind.StrategicLocation) return null;
            if (!Game.IsInitialized || Game.Territory == null || Game.Alliance == null) return null;
            int index = Strategic().IndexOf(node);
            if (index < 0) return null;
            return Game.Territory.Zone(TerritoryService.ZoneId(index % (TerritoryService.Columns * TerritoryService.Rows)));
        }

        /// <summary>Localized owner line ("Our alliance", "Zombie-held" or the rival name).</summary>
        public static string OwnerText(WorldNode node)
        {
            TerritoryZoneData zone = ZoneFor(node);
            if (zone == null) return null;
            if (zone.owner == TerritoryService.Ours) return Loc.T("territory.owner.ours");
            if (string.IsNullOrEmpty(zone.owner)) return Loc.T("territory.owner.none");
            return zone.owner;
        }
    }
}

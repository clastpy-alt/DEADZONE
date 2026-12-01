using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.World;

namespace Deadzone.UI
{
    /// <summary>
    /// World-mode search helpers (roadmap #3/#5): the nearest node of a kind and the one worth the most loot,
    /// limited to the explored radius. Pure data, so the map UI and tests share the same rule.
    /// </summary>
    public static class WorldNodeFinder
    {
        /// <summary>Nearest node of the given kind (excluding the origin). Null when none is explored.</summary>
        public static WorldNode Nearest(WorldNode from, WorldNodeKind kind, int exploredRadius)
        {
            WorldNode best = null;
            int bestDistance = int.MaxValue;
            foreach (WorldNode node in WorldMap.Nodes)
            {
                if (node.kind != kind || node == from) continue;
                if (!WorldMap.IsVisible(node.x, node.y, exploredRadius)) continue;
                int distance = from == null ? WorldMap.Distance(node.x, node.y) : Distance(from, node);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = node;
            }
            return best;
        }

        /// <summary>Node of the kind with the highest loot value (explored only). Gather nodes use capacity.</summary>
        public static WorldNode Richest(WorldNodeKind kind, int exploredRadius)
        {
            WorldNode best = null;
            long bestValue = -1;
            foreach (WorldNode node in WorldMap.Nodes)
            {
                if (node.kind != kind) continue;
                if (!WorldMap.IsVisible(node.x, node.y, exploredRadius)) continue;
                long value = Value(node);
                if (value <= bestValue) continue;
                bestValue = value;
                best = node;
            }
            return best;
        }

        /// <summary>Rough worth of a node: loot units for fights, capacity for gathering.</summary>
        public static long Value(WorldNode node)
        {
            if (node == null) return 0;
            if (node.IsGatherable) return node.capacity;
            long total = 0;
            foreach (KeyValuePair<ResourceType, long> loot in WorldMap.Loot(node)) total += loot.Value;
            return total;
        }

        public static int Distance(WorldNode a, WorldNode b)
            => a == null || b == null ? int.MaxValue : System.Math.Max(System.Math.Abs(a.x - b.x), System.Math.Abs(a.y - b.y));
    }
}

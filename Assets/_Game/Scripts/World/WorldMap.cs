using System;
using System.Collections.Generic;
using Deadzone.Combat;
using Deadzone.Data;

namespace Deadzone.World
{
    /// <summary>
    /// The small local world: a fixed 32x32 grid generated from a constant seed (same map for everyone, nothing saved).
    /// Fog of war is a radius around the player base; coordinates, search and distance helpers live here.
    /// </summary>
    public static class WorldMap
    {
        public const int Size = 32;
        public const int BaseX = 16;
        public const int BaseY = 16;
        public const int StartRadius = 6;
        public const int MaxRadius = 22;
        public const int Seed = 20260101;

        private static List<WorldNode> nodes;
        private static Dictionary<string, WorldNode> byId;
        private static Dictionary<int, WorldNode> byCell;

        public static IReadOnlyList<WorldNode> Nodes { get { Ensure(); return nodes; } }

        public static WorldNode Get(string id)
        {
            Ensure();
            if (string.IsNullOrEmpty(id)) return null;
            byId.TryGetValue(id, out WorldNode node);
            return node;
        }

        public static WorldNode At(int x, int y)
        {
            Ensure();
            byCell.TryGetValue(y * Size + x, out WorldNode node);
            return node;
        }

        public static bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Size && y < Size;

        /// <summary>Distance in tiles from the base (diagonal moves count as one, so it is the larger axis difference).</summary>
        public static int Distance(int x, int y) => Math.Max(Math.Abs(x - BaseX), Math.Abs(y - BaseY));

        public static bool IsVisible(int x, int y, int exploredRadius) => Distance(x, y) <= exploredRadius;

        public static string Coordinates(WorldNode node) => node.x + ":" + node.y;

        /// <summary>Nodes of a kind, nearest first. Only revealed nodes when a radius is given.</summary>
        public static List<WorldNode> Search(WorldNodeKind kind, int exploredRadius = int.MaxValue)
        {
            Ensure();
            var list = nodes.FindAll(n => n.kind == kind && Distance(n.x, n.y) <= exploredRadius);
            list.Sort((a, b) => Distance(a.x, a.y).CompareTo(Distance(b.x, b.y)));
            return list;
        }

        /// <summary>Zombies guarding a fightable node: scales with the node level, bosses add a mutant.</summary>
        public static List<KeyValuePair<ZombieKind, long>> Defenders(WorldNode node)
        {
            var list = new List<KeyValuePair<ZombieKind, long>>();
            int level = node.level;
            switch (node.kind)
            {
                case WorldNodeKind.MutantBoss:
                    list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.Walker, 10 + 4L * level));
                    list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.ArmoredInfected, 4 + level));
                    list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.AlphaMutant, 1 + level / 4));
                    break;
                case WorldNodeKind.ZombieHorde:
                    list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.Walker, 8 + 5L * level));
                    list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.Runner, 3 + 2L * level));
                    break;
                default:
                    list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.Walker, 6 + 3L * level));
                    list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.Runner, 2 + level));
                    if (level >= 3) list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.ArmoredInfected, level / 2));
                    break;
            }
            return list;
        }

        /// <summary>Loot for clearing a fightable node (scaled by level). Resources only; paid when the army is home.</summary>
        public static List<KeyValuePair<ResourceType, long>> Loot(WorldNode node)
        {
            long l = node.level;
            var list = new List<KeyValuePair<ResourceType, long>>();
            switch (node.kind)
            {
                case WorldNodeKind.AbandonedCity: list.Add(Pair(ResourceType.Food, 400 * l)); list.Add(Pair(ResourceType.Wood, 300 * l)); break;
                case WorldNodeKind.AbandonedHospital: list.Add(Pair(ResourceType.Gold, 300 * l)); list.Add(Pair(ResourceType.Food, 200 * l)); break;
                case WorldNodeKind.MilitaryCamp: list.Add(Pair(ResourceType.Steel, 400 * l)); list.Add(Pair(ResourceType.Fuel, 250 * l)); break;
                case WorldNodeKind.Laboratory: list.Add(Pair(ResourceType.Gold, 500 * l)); list.Add(Pair(ResourceType.Diamonds, 2 * l)); break;
                case WorldNodeKind.StrategicLocation: list.Add(Pair(ResourceType.Gold, 800 * l)); list.Add(Pair(ResourceType.Steel, 300 * l)); break;
                case WorldNodeKind.MutantBoss: list.Add(Pair(ResourceType.Gold, 1500 * l)); list.Add(Pair(ResourceType.Diamonds, 5 * l)); break;
                default: list.Add(Pair(ResourceType.Gold, 150 * l)); list.Add(Pair(ResourceType.Steel, 100 * l)); break;
            }
            return list;
        }

        private static KeyValuePair<ResourceType, long> Pair(ResourceType t, long a) => new KeyValuePair<ResourceType, long>(t, a);

        private static void Ensure()
        {
            if (nodes != null) return;
            nodes = new List<WorldNode>();
            byId = new Dictionary<string, WorldNode>();
            byCell = new Dictionary<int, WorldNode>();
            Add(new WorldNode { id = "base", kind = WorldNodeKind.PlayerBase, x = BaseX, y = BaseY, level = 1 });

            var rng = new Random(Seed);
            var kinds = new[]
            {
                WorldNodeKind.ResourceNode, WorldNodeKind.ResourceNode, WorldNodeKind.Forest, WorldNodeKind.Forest, WorldNodeKind.OilField,
                WorldNodeKind.ZombieHorde, WorldNodeKind.ZombieHorde, WorldNodeKind.AbandonedCity, WorldNodeKind.AbandonedHospital,
                WorldNodeKind.MilitaryCamp, WorldNodeKind.Laboratory, WorldNodeKind.StrategicLocation, WorldNodeKind.MutantBoss
            };
            var resources = new[] { ResourceType.Food, ResourceType.Steel, ResourceType.Gold };
            int index = 0;
            int attempts = 0;
            while (nodes.Count < 100 && attempts++ < 5000)
            {
                int x = rng.Next(1, Size - 1);
                int y = rng.Next(1, Size - 1);
                if (byCell.ContainsKey(y * Size + x) || Distance(x, y) < 2) continue;
                WorldNodeKind kind = kinds[rng.Next(kinds.Length)];
                int distance = Distance(x, y);
                if (kind == WorldNodeKind.MutantBoss && distance < 8) continue;

                int level = Math.Max(1, Math.Min(10, 1 + distance / 2 + rng.Next(0, 2)));
                var node = new WorldNode { id = "n" + (index++), kind = kind, x = x, y = y, level = level };
                switch (kind)
                {
                    case WorldNodeKind.Forest: node.resource = ResourceType.Wood; break;
                    case WorldNodeKind.OilField: node.resource = ResourceType.Fuel; break;
                    case WorldNodeKind.ResourceNode: node.resource = resources[rng.Next(resources.Length)]; break;
                }
                if (node.IsGatherable) node.capacity = 3000L * level;
                Add(node);
            }
        }

        private static void Add(WorldNode node)
        {
            nodes.Add(node);
            byId[node.id] = node;
            byCell[node.y * Size + node.x] = node;
        }
    }
}

using System;
using System.Collections.Generic;
using Deadzone.World;
using UnityEngine;

namespace Deadzone.Visuals
{
    /// <summary>
    /// Visual-only nature layer of the world map (GFX-005): where real rock / tree models go and where the mountain backdrop
    /// stands. Pure placement data in map space (1 unit = 1 cell). It never touches WorldMap nodes, coordinates, routes or
    /// march logic: props are kept off every node cell and its neighbours and have no colliders.
    /// </summary>
    public static class WorldMapNature
    {
        public enum Kind { Tree, Rock }

        public struct Prop
        {
            public Kind kind;
            public int variant;
            public int cell;            // y * WorldMap.Size + x
            public Vector3 position;    // map space, y = terrain height
            public float yaw;
            public float size01;        // 0..1 size variation
        }

        public struct Backdrop
        {
            public Vector3 position;
            public float yaw;
            public float scale01;
        }

        /// <summary>Share of eligible cells that get a prop, per graphics profile (LOW keeps half the props).</summary>
        public static float DensityFor(GraphicsQuality quality)
        {
            switch (quality)
            {
                case GraphicsQuality.Low: return 0.5f;
                case GraphicsQuality.Medium: return 0.75f;
                default: return 1f;
            }
        }

        public const float TreeChance = 0.22f;
        public const float RockChance = 0.14f;

        /// <summary>
        /// Props on explored open land. Deterministic (same map, radius and caps = same layout). Cells next to a node or the
        /// base are skipped exactly like the primitive scenery. Caps keep the triangle budget fixed whatever the radius.
        /// </summary>
        public static List<Prop> Place(int exploredRadius, int maxTrees, int maxRocks, float density, int rockVariants)
        {
            var props = new List<Prop>();
            density = Mathf.Clamp01(density);
            int trees = 0, rocks = 0;
            maxTrees = Mathf.Max(0, Mathf.RoundToInt(maxTrees * density));
            maxRocks = Mathf.Max(0, Mathf.RoundToInt(maxRocks * density));
            rockVariants = Mathf.Max(1, rockVariants);

            // Nearest cells first so the area the player sees first is filled before the caps are reached.
            var cells = new List<int>();
            for (int y = 0; y < WorldMap.Size; y++)
                for (int x = 0; x < WorldMap.Size; x++)
                    if (Eligible(x, y, exploredRadius)) cells.Add(y * WorldMap.Size + x);
            cells.Sort((a, b) =>
            {
                int da = WorldMap.Distance(a % WorldMap.Size, a / WorldMap.Size), db = WorldMap.Distance(b % WorldMap.Size, b / WorldMap.Size);
                return da != db ? da.CompareTo(db) : a.CompareTo(b);
            });

            foreach (int cell in cells)
            {
                int x = cell % WorldMap.Size, y = cell / WorldMap.Size;
                float roll = WorldMapMarkers.Hash(x * 13 + 7, y * 17 + 3);
                Kind kind;
                if (roll < TreeChance * density && trees < maxTrees) { kind = Kind.Tree; trees++; }
                else if (roll >= TreeChance && roll < (TreeChance + RockChance * density) && rocks < maxRocks) { kind = Kind.Rock; rocks++; }
                else continue;

                float fx = x + 0.2f + WorldMapMarkers.Hash(x + 31, y + 7) * 0.6f;
                float fy = y + 0.2f + WorldMapMarkers.Hash(x + 3, y + 41) * 0.6f;
                props.Add(new Prop
                {
                    kind = kind,
                    variant = kind == Kind.Rock ? (int)(WorldMapMarkers.Hash(x + 5, y + 9) * rockVariants) % rockVariants : 0,
                    cell = cell,
                    position = new Vector3(fx, WorldMapTerrain.HeightAt(fx, fy), fy),
                    yaw = WorldMapMarkers.Hash(x + 11, y + 13) * 360f,
                    size01 = WorldMapMarkers.Hash(x + 17, y + 19),
                });
            }
            return props;
        }

        public static bool Eligible(int x, int y, int exploredRadius) =>
            WorldMap.InBounds(x, y) && WorldMap.IsVisible(x, y, exploredRadius) && !WorldMapMarkers.NodeNear(x, y) && WorldMap.Distance(x, y) >= 2;

        public static HashSet<int> Cells(List<Prop> props)
        {
            var cells = new HashSet<int>();
            foreach (Prop p in props) cells.Add(p.cell);
            return cells;
        }

        public const float MountainSpacing = 9f;     // < mountain width, so neighbouring tiles overlap (no square notches)
        public const float MountainSink = -1.6f;     // base below the map surface: only the peaks show above the edge

        /// <summary>
        /// Continuous backdrop of overlapping mountain tiles behind the far (north) edge and down the east edge, which the
        /// 50°/20° map camera looks towards. Deterministic yaw/size variation so the tiles do not repeat visibly.
        /// </summary>
        public static Backdrop[] Mountains()
        {
            float s = WorldMap.Size;
            var list = new List<Backdrop>();
            int i = 0;
            for (float x = -4f; x <= s + 8f; x += MountainSpacing, i++)
                list.Add(new Backdrop { position = new Vector3(x, MountainSink, s + 7f), yaw = WorldMapMarkers.Hash(i, 3) * 360f, scale01 = 0.6f + WorldMapMarkers.Hash(i, 9) * 0.4f });
            for (float z = s - 4f; z >= s * 0.35f; z -= MountainSpacing, i++)
                list.Add(new Backdrop { position = new Vector3(s + 7f, MountainSink, z), yaw = WorldMapMarkers.Hash(i, 3) * 360f, scale01 = 0.6f + WorldMapMarkers.Hash(i, 9) * 0.4f });
            return list.ToArray();
        }
    }
}

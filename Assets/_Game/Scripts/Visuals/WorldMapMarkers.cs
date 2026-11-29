using System;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.World;
using UnityEngine;

namespace Deadzone.Visuals
{
    /// <summary>Where a tappable map location is (map space, y = terrain height) so a tap can be matched to a node.</summary>
    public struct MapPick
    {
        public string nodeId;
        public Vector3 position;
    }

    /// <summary>
    /// Builds the low-poly placeholder objects ("_PH") of every revealed world node out of merged primitives. Static scenery is merged per
    /// material (about ten draw calls for the whole map); the moving parts (zombie crowd halves, bosses, resource gems, radar dish) are kept in
    /// their own sets so the view can animate each set with a single transform. Pure data: no GameObjects are created here.
    /// </summary>
    public sealed class WorldMapMarkers
    {
        public readonly WorldMapShapes.PartSet Statics = new WorldMapShapes.PartSet();
        public readonly WorldMapShapes.PartSet ZombiesA = new WorldMapShapes.PartSet();
        public readonly WorldMapShapes.PartSet ZombiesB = new WorldMapShapes.PartSet();
        public readonly WorldMapShapes.PartSet ZombiesC = new WorldMapShapes.PartSet();
        public readonly WorldMapShapes.PartSet TreesA = new WorldMapShapes.PartSet();      // swaying foliage (two halves with different phases)
        public readonly WorldMapShapes.PartSet TreesB = new WorldMapShapes.PartSet();
        public readonly WorldMapShapes.PartSet PumpHeads = new WorldMapShapes.PartSet();   // nodding pumpjack beams
        public readonly WorldMapShapes.PartSet Flames = new WorldMapShapes.PartSet();      // flickering flare-stack flames
        public readonly WorldMapShapes.PartSet Bosses = new WorldMapShapes.PartSet();
        public readonly WorldMapShapes.PartSet Gems = new WorldMapShapes.PartSet();
        public readonly WorldMapShapes.PartSet Radar = new WorldMapShapes.PartSet();
        public readonly List<MapPick> Picks = new List<MapPick>();
        public Vector3 BasePosition;
        public static readonly Vector3 RadarOffset = new Vector3(-0.1f, 0f, -0.05f);
        public int VisibleNodes;
        public int HordeZombies;
        /// <summary>Horde whose primitive zombies are replaced by real animated walkers (DZ-005 close-up); null = none.</summary>
        private string realCrowdNodeId;

        /// <summary>Builds markers for every node inside the explored radius. cleared: defeated fightable node; depleted: empty resource node.</summary>
        /// <param name="skipScenery">cells (y * WorldMap.Size + x) whose primitive trees/rocks are replaced by the nature layer (WorldMapNature).</param>
        public static WorldMapMarkers Build(int exploredRadius, Func<WorldNode, bool> cleared, Func<WorldNode, bool> depleted, ICollection<int> skipScenery = null, string realCrowdNodeId = null)
        {
            var result = new WorldMapMarkers { realCrowdNodeId = realCrowdNodeId };
            foreach (WorldNode node in WorldMap.Nodes)
            {
                if (!WorldMap.IsVisible(node.x, node.y, exploredRadius)) continue;
                result.VisibleNodes++;
                float h = WorldMapTerrain.CellHeight(node.x, node.y);
                var origin = new Vector3(node.x + 0.5f, h, node.y + 0.5f);
                bool isCleared = cleared != null && node.IsFightable && cleared(node);
                bool isDepleted = depleted != null && node.IsGatherable && depleted(node);
                result.AddNode(node, origin, isCleared, isDepleted);
                if (node.kind == WorldNodeKind.PlayerBase) result.BasePosition = origin;
                else result.Picks.Add(new MapPick { nodeId = node.id, position = origin + Vector3.up * 0.3f });
            }
            result.AddScenery(exploredRadius, skipScenery);
            return result;
        }

        /// <summary>Loose trees and rocks on explored open land so the map feels lived-in. Deterministic, merged into the existing static sets (no extra draw calls).</summary>
        private void AddScenery(int exploredRadius, ICollection<int> skipScenery)
        {
            for (int y = 0; y < WorldMap.Size; y++)
            {
                for (int x = 0; x < WorldMap.Size; x++)
                {
                    if (!WorldMap.IsVisible(x, y, exploredRadius) || NodeNear(x, y) || WorldMap.Distance(x, y) < 2) continue;
                    if (skipScenery != null && skipScenery.Contains(y * WorldMap.Size + x)) continue;
                    float roll = Hash(x * 7 + 3, y * 11 + 5);
                    if (roll > 0.2f) continue;
                    float fx = x + 0.15f + Hash(x, y + 70) * 0.7f, fy = y + 0.15f + Hash(x + 90, y) * 0.7f;
                    var p = new Vector3(fx, WorldMapTerrain.HeightAt(fx, fy), fy);
                    if (roll < 0.14f)
                    {
                        float ts = 0.2f + Hash(x + 5, y + 5) * 0.16f;
                        Statics.Add("wood", WorldMapShapes.Cylinder, p + new Vector3(0, 0.05f, 0), new Vector3(0.04f, 0.1f, 0.04f));
                        Statics.Add(roll < 0.05f ? "treeDark" : roll < 0.1f ? "tree" : "treeLight", WorldMapShapes.Cone, p + new Vector3(0, 0.1f + ts * 0.7f, 0), new Vector3(ts, ts * 1.4f, ts), Hash(x, y) * 90f);
                    }
                    else
                    {
                        float rs = 0.1f + Hash(x + 8, y + 2) * 0.14f;
                        Statics.Add("rock", WorldMapShapes.Cube, p + new Vector3(0, rs * 0.3f, 0), new Vector3(rs * 1.3f, rs * 0.7f, rs), Hash(x + 1, y) * 180f, 8f, 6f);
                    }
                }
            }
        }

        /// <summary>Zombies drawn at an uncleared horde (3..7 by level); the real close-up crowd uses the same number.</summary>
        public static int CrowdSize(WorldNode node) => Mathf.Clamp(3 + node.level / 2, 3, 7);

        public static bool NodeNear(int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (WorldMap.InBounds(x + dx, y + dy) && WorldMap.At(x + dx, y + dy) != null) return true;
            return false;
        }

        internal static float Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return (h & 0xFFFF) / 65535f;
            }
        }

        private void AddNode(WorldNode node, Vector3 o, bool cleared, bool depleted)
        {
            var s = Statics;
            int seed = node.x * 131 + node.y;
            float top = 0.45f;
            switch (node.kind)
            {
                case WorldNodeKind.PlayerBase:
                    s.Add("concrete", WorldMapShapes.Cube, o + new Vector3(0, 0.05f, 0), new Vector3(1.5f, 0.1f, 1.5f));
                    s.Add("olive", WorldMapShapes.Cube, o + new Vector3(-0.1f, 0.3f, -0.05f), new Vector3(0.75f, 0.4f, 0.6f));
                    s.Add("oliveDark", WorldMapShapes.Cube, o + new Vector3(-0.1f, 0.54f, -0.05f), new Vector3(0.85f, 0.07f, 0.7f));
                    s.Add("concreteDark", WorldMapShapes.Cylinder, o + new Vector3(0.5f, 0.3f, 0.45f), new Vector3(0.22f, 0.5f, 0.22f));
                    s.Add("concreteDark", WorldMapShapes.Cylinder, o + new Vector3(-0.55f, 0.28f, 0.5f), new Vector3(0.2f, 0.46f, 0.2f));
                    s.Add("rust", WorldMapShapes.Cube, o + new Vector3(0.45f, 0.14f, -0.4f), new Vector3(0.4f, 0.2f, 0.28f));
                    s.Add("steel", WorldMapShapes.Cube, o + new Vector3(0.62f, 0.5f, -0.55f), new Vector3(0.025f, 0.9f, 0.025f));
                    s.Add("gold", WorldMapShapes.Cube, o + new Vector3(0.72f, 0.82f, -0.55f), new Vector3(0.2f, 0.12f, 0.02f));
                    // Radar dish: built around its own pivot (RadarOffset from the base centre) so the view can spin it.
                    Radar.Add("steel", WorldMapShapes.Cylinder, new Vector3(0f, 0.68f, 0f), new Vector3(0.05f, 0.2f, 0.05f));
                    Radar.Add("white", WorldMapShapes.Dome, new Vector3(0f, 0.78f, 0f), new Vector3(0.45f, 0.2f, 0.12f), 0f, 0f, 25f);
                    top = 0.95f;
                    break;

                case WorldNodeKind.ResourceNode:
                {
                    string crate = node.resource == ResourceType.Food ? "food" : node.resource == ResourceType.Gold ? "gold" : "steel";
                    s.Add("concreteDark", WorldMapShapes.Cube, o + new Vector3(0, 0.03f, 0), new Vector3(0.95f, 0.06f, 0.95f));
                    s.Add(crate, WorldMapShapes.Cube, o + new Vector3(-0.22f, 0.15f, 0.1f), new Vector3(0.3f, 0.2f, 0.3f), 15f);
                    s.Add(crate, WorldMapShapes.Cube, o + new Vector3(0.18f, 0.14f, -0.12f), new Vector3(0.34f, 0.18f, 0.28f), -12f);
                    s.Add(crate, WorldMapShapes.Cube, o + new Vector3(0.1f, 0.32f, 0.2f), new Vector3(0.22f, 0.16f, 0.22f), 40f);
                    if (!depleted) Gems.Add(node.resource == ResourceType.Food ? "gemFood" : node.resource == ResourceType.Gold ? "gemGold" : "gemSteel",
                        WorldMapShapes.Diamond, o + new Vector3(0, 0.72f, 0), new Vector3(0.28f, 0.34f, 0.28f));
                    top = 0.8f;
                    break;
                }

                case WorldNodeKind.Forest:
                    s.Add("oliveDark", WorldMapShapes.Cylinder, o + new Vector3(0, 0.015f, 0), new Vector3(1.05f, 0.03f, 1.05f));   // mossy ground patch
                    for (int i = 0; i < 9; i++)
                    {
                        float a = Hash(seed, i) * Mathf.PI * 2f, r = 0.1f + Hash(seed, i + 9) * 0.36f;
                        float ts = 0.26f + Hash(seed, i + 3) * 0.2f;
                        var p = o + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                        var crown = i % 2 == 0 ? TreesA : TreesB;
                        string tone = i % 3 == 0 ? "treeLight" : i % 3 == 1 ? "tree" : "treeDark";
                        s.Add("wood", WorldMapShapes.Cylinder, p + new Vector3(0, 0.07f, 0), new Vector3(0.05f, 0.14f, 0.05f));
                        crown.Add(tone, WorldMapShapes.Cone, p + new Vector3(0, 0.14f + ts * 0.45f, 0), new Vector3(ts * 1.15f, ts * 1.1f, ts * 1.15f), Hash(seed, i + 5) * 90f);
                        crown.Add(tone, WorldMapShapes.Cone, p + new Vector3(0, 0.14f + ts * 0.95f, 0), new Vector3(ts * 0.8f, ts * 1.0f, ts * 0.8f), Hash(seed, i + 6) * 90f);
                    }
                    s.Add("wood", WorldMapShapes.Cylinder, o + new Vector3(0.38f, 0.04f, -0.3f), new Vector3(0.07f, 0.34f, 0.07f), 25f, 0f, 90f);   // fallen log
                    s.Add("rock", WorldMapShapes.Cube, o + new Vector3(-0.4f, 0.06f, -0.34f), new Vector3(0.16f, 0.1f, 0.13f), 30f);
                    if (!depleted) Gems.Add("gemWood", WorldMapShapes.Diamond, o + new Vector3(0, 0.85f, 0), new Vector3(0.26f, 0.32f, 0.26f));
                    top = 0.95f;
                    break;

                case WorldNodeKind.OilField:
                    s.Add("concreteDark", WorldMapShapes.Cube, o + new Vector3(0, 0.03f, 0), new Vector3(0.95f, 0.06f, 0.95f));
                    s.Add("oilPatch", WorldMapShapes.Cylinder, o + new Vector3(0.1f, 0.065f, -0.34f), new Vector3(0.5f, 0.012f, 0.34f));   // spilled oil
                    s.Add("oil", WorldMapShapes.Cylinder, o + new Vector3(-0.3f, 0.17f, -0.22f), new Vector3(0.24f, 0.24f, 0.24f));
                    s.Add("rust", WorldMapShapes.Cylinder, o + new Vector3(-0.3f, 0.17f, 0.1f), new Vector3(0.24f, 0.24f, 0.24f));
                    s.Add("steel", WorldMapShapes.Cylinder, o + new Vector3(-0.3f, 0.3f, -0.22f), new Vector3(0.1f, 0.03f, 0.1f));
                    // Pumpjack: static frame + a nodding beam with a horsehead.
                    s.Add("steel", WorldMapShapes.Cube, o + new Vector3(0.18f, 0.1f, 0.12f), new Vector3(0.34f, 0.08f, 0.22f));
                    s.Add("steel", WorldMapShapes.Cube, o + new Vector3(0.1f, 0.34f, 0.12f), new Vector3(0.04f, 0.5f, 0.04f), 0f, 0f, 14f);
                    s.Add("steel", WorldMapShapes.Cube, o + new Vector3(0.26f, 0.34f, 0.12f), new Vector3(0.04f, 0.5f, 0.04f), 0f, 0f, -14f);
                    var ph = PumpHeads;
                    ph.Add("rust", WorldMapShapes.Cube, o + new Vector3(0.18f, 0.6f, 0.12f), new Vector3(0.52f, 0.05f, 0.07f), 0f, 0f, 6f);
                    ph.Add("steel", WorldMapShapes.Cone, o + new Vector3(0.43f, 0.55f, 0.12f), new Vector3(0.1f, 0.16f, 0.1f), 0f, 0f, 90f);
                    ph.Add("concreteDark", WorldMapShapes.Cube, o + new Vector3(-0.06f, 0.55f, 0.12f), new Vector3(0.12f, 0.14f, 0.1f));
                    // Flare stack with a flickering flame.
                    s.Add("steel", WorldMapShapes.Cylinder, o + new Vector3(0.38f, 0.32f, -0.32f), new Vector3(0.04f, 0.64f, 0.04f));
                    s.Add("rust", WorldMapShapes.Cylinder, o + new Vector3(0.38f, 0.08f, -0.32f), new Vector3(0.1f, 0.16f, 0.1f));
                    Flames.Add("flame", WorldMapShapes.Cone, o + new Vector3(0.38f, 0.76f, -0.32f), new Vector3(0.1f, 0.2f, 0.1f));
                    if (!depleted) Gems.Add("gemFuel", WorldMapShapes.Diamond, o + new Vector3(0, 0.98f, 0), new Vector3(0.26f, 0.32f, 0.26f));
                    top = 1.05f;
                    break;

                case WorldNodeKind.AbandonedCity:
                    s.Add("concreteDark", WorldMapShapes.Cube, o + new Vector3(0, 0.03f, 0), new Vector3(1.0f, 0.06f, 1.0f));
                    for (int i = 0; i < 5; i++)
                    {
                        float bx = (Hash(seed, i) - 0.5f) * 0.65f, bz = (Hash(seed, i + 5) - 0.5f) * 0.65f;
                        float bh = 0.25f + Hash(seed, i + 11) * 0.55f;
                        s.Add(i % 2 == 0 ? "concrete" : "concreteDark", WorldMapShapes.Cube, o + new Vector3(bx, bh * 0.5f, bz), new Vector3(0.22f, bh, 0.22f), Hash(seed, i + 2) * 40f);
                    }
                    s.Add("rust", WorldMapShapes.Cube, o + new Vector3(0.3f, 0.2f, -0.3f), new Vector3(0.2f, 0.04f, 0.3f), 0f, 0f, 20f);
                    top = 0.85f;
                    break;

                case WorldNodeKind.AbandonedHospital:
                    s.Add("concreteDark", WorldMapShapes.Cube, o + new Vector3(0, 0.03f, 0), new Vector3(1.0f, 0.06f, 1.0f));
                    s.Add("white", WorldMapShapes.Cube, o + new Vector3(0, 0.26f, 0), new Vector3(0.7f, 0.4f, 0.5f));
                    s.Add("concrete", WorldMapShapes.Cube, o + new Vector3(0.28f, 0.2f, 0.28f), new Vector3(0.3f, 0.28f, 0.22f));
                    s.Add("red", WorldMapShapes.Cube, o + new Vector3(0, 0.47f, 0), new Vector3(0.3f, 0.04f, 0.09f));
                    s.Add("red", WorldMapShapes.Cube, o + new Vector3(0, 0.47f, 0), new Vector3(0.09f, 0.04f, 0.3f));
                    top = 0.65f;
                    break;

                case WorldNodeKind.MilitaryCamp:
                    s.Add("oliveDark", WorldMapShapes.Cube, o + new Vector3(0, 0.03f, 0), new Vector3(1.0f, 0.06f, 1.0f));
                    s.Add("tent", WorldMapShapes.Pyramid, o + new Vector3(-0.22f, 0.2f, -0.1f), new Vector3(0.5f, 0.36f, 0.5f), 45f);
                    s.Add("tent", WorldMapShapes.Pyramid, o + new Vector3(0.2f, 0.17f, 0.2f), new Vector3(0.42f, 0.3f, 0.42f), 45f);
                    s.Add("steel", WorldMapShapes.Cube, o + new Vector3(0.32f, 0.35f, -0.3f), new Vector3(0.025f, 0.6f, 0.025f));
                    s.Add("red", WorldMapShapes.Cube, o + new Vector3(0.4f, 0.55f, -0.3f), new Vector3(0.16f, 0.1f, 0.02f));
                    s.Add("rust", WorldMapShapes.Cube, o + new Vector3(-0.3f, 0.1f, 0.3f), new Vector3(0.22f, 0.12f, 0.16f));
                    top = 0.75f;
                    break;

                case WorldNodeKind.Laboratory:
                    s.Add("concreteDark", WorldMapShapes.Cube, o + new Vector3(0, 0.03f, 0), new Vector3(1.0f, 0.06f, 1.0f));
                    s.Add("white", WorldMapShapes.Cylinder, o + new Vector3(0, 0.22f, 0), new Vector3(0.6f, 0.32f, 0.6f));
                    s.Add("labDome", WorldMapShapes.Dome, o + new Vector3(0, 0.38f, 0), new Vector3(0.52f, 0.5f, 0.52f));
                    s.Add("steel", WorldMapShapes.Cube, o + new Vector3(0.3f, 0.45f, -0.3f), new Vector3(0.02f, 0.6f, 0.02f));
                    top = 0.9f;
                    break;

                case WorldNodeKind.StrategicLocation:
                    s.Add("concreteDark", WorldMapShapes.Cube, o + new Vector3(0, 0.03f, 0), new Vector3(1.0f, 0.06f, 1.0f));
                    s.Add("concrete", WorldMapShapes.Cylinder, o + new Vector3(0, 0.12f, 0), new Vector3(0.5f, 0.12f, 0.5f));
                    s.Add("steel", WorldMapShapes.Cube, o + new Vector3(0, 0.55f, 0), new Vector3(0.16f, 0.8f, 0.16f));
                    s.Add("beacon", WorldMapShapes.Pyramid, o + new Vector3(0, 1.05f, 0), new Vector3(0.24f, 0.26f, 0.24f));
                    for (int i = 0; i < 4; i++)
                        s.Add("concreteDark", WorldMapShapes.Cube, o + new Vector3(i < 2 ? -0.38f : 0.38f, 0.15f, i % 2 == 0 ? -0.38f : 0.38f), new Vector3(0.07f, 0.28f, 0.07f));
                    top = 1.25f;
                    break;

                case WorldNodeKind.ZombieHorde:
                    s.Add("rust", WorldMapShapes.Cube, o + new Vector3(0.35f, 0.07f, -0.35f), new Vector3(0.22f, 0.12f, 0.16f), 25f);
                    if (cleared)
                    {
                        s.Add("steel", WorldMapShapes.Cube, o + new Vector3(0, 0.3f, 0), new Vector3(0.025f, 0.6f, 0.025f));
                        s.Add("food", WorldMapShapes.Cube, o + new Vector3(0.09f, 0.52f, 0), new Vector3(0.16f, 0.1f, 0.02f));
                    }
                    else
                    {
                        int count = CrowdSize(node);
                        if (node.id == realCrowdNodeId) count = 0;   // the real walkers stand here instead
                        for (int i = 0; i < count; i++)
                        {
                            float a = Hash(seed, i + 20) * Mathf.PI * 2f, r = 0.08f + Hash(seed, i + 40) * 0.36f;
                            var p = o + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                            AddZombie(i % 3 == 0 ? ZombiesA : i % 3 == 1 ? ZombiesB : ZombiesC, p, Hash(seed, i + 60) * 360f, 1.3f);
                            HordeZombies++;
                        }
                    }
                    top = 0.7f;
                    break;

                case WorldNodeKind.MutantBoss:
                    s.Add("oilPatch", WorldMapShapes.Cylinder, o + new Vector3(0, 0.02f, 0), new Vector3(1.3f, 0.04f, 1.3f));
                    if (cleared)
                    {
                        s.Add("steel", WorldMapShapes.Cube, o + new Vector3(0, 0.3f, 0), new Vector3(0.025f, 0.6f, 0.025f));
                        s.Add("food", WorldMapShapes.Cube, o + new Vector3(0.09f, 0.52f, 0), new Vector3(0.16f, 0.1f, 0.02f));
                    }
                    else
                    {
                        var b = Bosses;
                        b.Add("boss", WorldMapShapes.Cube, o + new Vector3(0, 0.42f, 0), new Vector3(0.46f, 0.5f, 0.32f));
                        b.Add("boss", WorldMapShapes.Cube, o + new Vector3(0, 0.78f, 0.03f), new Vector3(0.22f, 0.2f, 0.22f));
                        b.Add("boss", WorldMapShapes.Cylinder, o + new Vector3(-0.34f, 0.34f, 0.08f), new Vector3(0.14f, 0.5f, 0.14f), 0f, 0f, -12f);
                        b.Add("boss", WorldMapShapes.Cylinder, o + new Vector3(0.34f, 0.34f, 0.08f), new Vector3(0.14f, 0.5f, 0.14f), 0f, 0f, 12f);
                        b.Add("boss", WorldMapShapes.Cube, o + new Vector3(-0.14f, 0.1f, 0), new Vector3(0.16f, 0.2f, 0.18f));
                        b.Add("boss", WorldMapShapes.Cube, o + new Vector3(0.14f, 0.1f, 0), new Vector3(0.16f, 0.2f, 0.18f));
                        for (int i = 0; i < 4; i++)
                            b.Add("bossSpike", WorldMapShapes.Cone, o + new Vector3(i < 2 ? -0.22f : 0.22f, 0.76f, i % 2 == 0 ? -0.08f : 0.1f), new Vector3(0.1f, 0.26f, 0.1f), 0f, 0f, i < 2 ? 18f : -18f);
                        b.Add("bossGlow", WorldMapShapes.Cube, o + new Vector3(0, 0.46f, 0.17f), new Vector3(0.16f, 0.16f, 0.04f));
                        b.Add("bossGlow", WorldMapShapes.Cube, o + new Vector3(-0.05f, 0.8f, 0.15f), new Vector3(0.04f, 0.04f, 0.03f));
                        b.Add("bossGlow", WorldMapShapes.Cube, o + new Vector3(0.07f, 0.8f, 0.15f), new Vector3(0.04f, 0.04f, 0.03f));
                    }
                    top = 1.1f;
                    break;
            }

            // Level pips (1..5): a short row of small gold cubes above the location.
            if (node.kind != WorldNodeKind.PlayerBase)
            {
                int pips = Mathf.Clamp((node.level + 1) / 2, 1, 5);
                for (int i = 0; i < pips; i++)
                    s.Add("pip", WorldMapShapes.Cube, o + new Vector3((i - (pips - 1) * 0.5f) * 0.11f, top + 0.12f, -0.02f), new Vector3(0.07f, 0.07f, 0.07f), 45f);
            }
        }

        private static void AddZombie(WorldMapShapes.PartSet set, Vector3 p, float yaw, float scale)
        {
            Quaternion q = Quaternion.Euler(0, yaw, 0);
            // Hunched torso leaning forward, head ahead of it, arms stretched out, glowing eyes.
            set.Add("zombie", WorldMapShapes.Cylinder, p + q * new Vector3(0, 0.12f, 0.01f) * scale, new Vector3(0.12f, 0.24f, 0.1f) * scale, yaw, 12f);
            set.Add("zombieSkin", WorldMapShapes.Cube, p + q * new Vector3(0, 0.275f, 0.05f) * scale, new Vector3(0.1f, 0.1f, 0.1f) * scale, yaw);
            set.Add("zombieSkin", WorldMapShapes.Cube, p + q * new Vector3(0.075f, 0.2f, 0.1f) * scale, new Vector3(0.035f, 0.035f, 0.18f) * scale, yaw, 8f);
            set.Add("zombieSkin", WorldMapShapes.Cube, p + q * new Vector3(-0.075f, 0.2f, 0.1f) * scale, new Vector3(0.035f, 0.035f, 0.18f) * scale, yaw, 8f);
            set.Add("zombieEye", WorldMapShapes.Cube, p + q * new Vector3(0.025f, 0.285f, 0.1f) * scale, new Vector3(0.02f, 0.02f, 0.01f) * scale, yaw);
            set.Add("zombieEye", WorldMapShapes.Cube, p + q * new Vector3(-0.025f, 0.285f, 0.1f) * scale, new Vector3(0.02f, 0.02f, 0.01f) * scale, yaw);
        }
    }
}

using System;
using UnityEngine;

namespace Deadzone.World
{
    /// <summary>
    /// Logical open-world configuration (2026-12-01 spec WM.01): 1200×1200 tiles by default, 32×32 chunks.
    /// The saved home region stays the legacy 32×32 map, centred inside the large world; every value is
    /// configurable so a server-specific world can be set before the first generation call.
    /// </summary>
    public static class WorldSettings
    {
        public const int DefaultWidth = 1200;
        public const int DefaultHeight = 1200;
        public const int DefaultChunkSize = 32;
        public const int DefaultSeed = 20260101;

        public static int Width { get; private set; } = DefaultWidth;
        public static int Height { get; private set; } = DefaultHeight;
        public static int ChunkSize { get; private set; } = DefaultChunkSize;
        public static int Seed { get; private set; } = DefaultSeed;

        /// <summary>Size of the legacy, fully simulated home map (WorldMap.Size). It is centred in the large world.</summary>
        public const int HomeRegionSize = 32;

        public static int HomeOriginX => (Width - HomeRegionSize) / 2;
        public static int HomeOriginY => (Height - HomeRegionSize) / 2;
        public static Vector2Int WorldCenter => new Vector2Int(Width / 2, Height / 2);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Reset();

        public static void Configure(int width, int height, int chunkSize, int seed)
        {
            if (width < HomeRegionSize) throw new ArgumentOutOfRangeException(nameof(width));
            if (height < HomeRegionSize) throw new ArgumentOutOfRangeException(nameof(height));
            if (chunkSize < 8 || chunkSize > 256) throw new ArgumentOutOfRangeException(nameof(chunkSize));
            Width = width;
            Height = height;
            ChunkSize = chunkSize;
            Seed = seed;
        }

        public static void Reset()
        {
            Width = DefaultWidth;
            Height = DefaultHeight;
            ChunkSize = DefaultChunkSize;
            Seed = DefaultSeed;
        }
    }

    /// <summary>World tile → chunk → local coordinates, home-region mapping and bounds (pure, no scene objects).</summary>
    public static class WorldGrid
    {
        public static int ChunkCountX => (WorldSettings.Width + WorldSettings.ChunkSize - 1) / WorldSettings.ChunkSize;
        public static int ChunkCountY => (WorldSettings.Height + WorldSettings.ChunkSize - 1) / WorldSettings.ChunkSize;

        public static bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < WorldSettings.Width && y < WorldSettings.Height;

        public static Vector2Int ChunkOf(int x, int y) =>
            new Vector2Int(Mathf.FloorToInt(x / (float)WorldSettings.ChunkSize), Mathf.FloorToInt(y / (float)WorldSettings.ChunkSize));

        public static Vector2Int ChunkOrigin(Vector2Int chunk) =>
            new Vector2Int(chunk.x * WorldSettings.ChunkSize, chunk.y * WorldSettings.ChunkSize);

        public static Vector2Int LocalOf(int x, int y)
        {
            Vector2Int chunk = ChunkOf(x, y);
            return new Vector2Int(x - chunk.x * WorldSettings.ChunkSize, y - chunk.y * WorldSettings.ChunkSize);
        }

        /// <summary>Stable chunk key for spatial indexes and save data ("cx:cy").</summary>
        public static string ChunkKey(Vector2Int chunk) => chunk.x + ":" + chunk.y;

        /// <summary>Legacy WorldMap coordinates (0..31) → large-world tile. Out-of-home coordinates return false.</summary>
        public static bool TryHomeToWorld(int homeX, int homeY, out Vector2Int world)
        {
            world = new Vector2Int(homeX + WorldSettings.HomeOriginX, homeY + WorldSettings.HomeOriginY);
            return homeX >= 0 && homeY >= 0 && homeX < WorldSettings.HomeRegionSize && homeY < WorldSettings.HomeRegionSize;
        }

        /// <summary>Large-world tile → legacy home coordinates, when the tile lies inside the saved home region.</summary>
        public static bool TryWorldToHome(int x, int y, out Vector2Int home)
        {
            home = new Vector2Int(x - WorldSettings.HomeOriginX, y - WorldSettings.HomeOriginY);
            return home.x >= 0 && home.y >= 0 && home.x < WorldSettings.HomeRegionSize && home.y < WorldSettings.HomeRegionSize;
        }
    }

    /// <summary>Deterministic biome layout: 8 regions around the surviving home area (spec section 4).</summary>
    public enum WorldBiome
    {
        SurvivorOutskirts = 0,
        AbandonedMetropolis = 1,
        IndustrialWasteland = 2,
        QuarantineZone = 3,
        FrozenFrontier = 4,
        DesertBadlands = 5,
        InfectedForest = 6,
        DeadzoneCore = 7
    }

    public static class WorldRegions
    {
        public static readonly WorldBiome[] All =
        {
            WorldBiome.SurvivorOutskirts, WorldBiome.AbandonedMetropolis, WorldBiome.IndustrialWasteland,
            WorldBiome.QuarantineZone, WorldBiome.FrozenFrontier, WorldBiome.DesertBadlands,
            WorldBiome.InfectedForest, WorldBiome.DeadzoneCore
        };

        public static string KeyOf(WorldBiome biome) => "world.region." + biome.ToString().ToLowerInvariant();

        /// <summary>
        /// Pure deterministic generation: the home ring is Survivor Outskirts; beyond it the world is split
        /// into eight equal sectors, each holding one biome, and a small centre is the Deadzone Core.
        /// </summary>
        public static WorldBiome BiomeAt(int x, int y)
        {
            // The saved home map keeps its identity: everything inside it is Survivor Outskirts.
            if (WorldGrid.TryWorldToHome(x, y, out _)) return WorldBiome.SurvivorOutskirts;

            int dx = x - WorldSettings.WorldCenter.x;
            int dy = y - WorldSettings.WorldCenter.y;
            float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            int sector = Mathf.Clamp((int)(angle / 45f), 0, 7);
            // Sector 0 starts at +X and runs counter-clockwise; it is the safe outskirts sector too.
            return sector == 0 ? WorldBiome.SurvivorOutskirts : (WorldBiome)sector;
        }

        /// <summary>Deterministic per-tile variation seed (no Random state, stable across sessions).</summary>
        public static int TileSeed(int x, int y)
        {
            unchecked
            {
                int hash = WorldSettings.Seed;
                hash = hash * 397 ^ x;
                hash = hash * 397 ^ y;
                hash = hash * 397 ^ (int)BiomeAt(x, y);
                return hash;
            }
        }
    }

    /// <summary>Chunk load/unload policy: only chunks inside a ring around the camera stay in memory.</summary>
    public static class ChunkStreaming
    {
        public const int DefaultViewRadius = 3; // 7×7 chunks = 224×224 tiles, far outside the portrait frame

        /// <summary>Compares the loaded set with the wanted ring and fills the diff lists. No allocation of the ring itself.</summary>
        public static void Diff(Vector2Int center, int radius, System.Collections.Generic.ICollection<Vector2Int> loaded,
            System.Collections.Generic.List<Vector2Int> toLoad, System.Collections.Generic.List<Vector2Int> toUnload)
        {
            toLoad.Clear();
            toUnload.Clear();
            float maxDistance = radius + 0.5f;
            for (int cy = center.y - radius; cy <= center.y + radius; cy++)
            {
                for (int cx = center.x - radius; cx <= center.x + radius; cx++)
                {
                    var chunk = new Vector2Int(cx, cy);
                    if (cx < 0 || cy < 0 || cx >= WorldGrid.ChunkCountX || cy >= WorldGrid.ChunkCountY) continue;
                    if (loaded.Contains(chunk)) continue;
                    toLoad.Add(chunk);
                }
            }
            foreach (Vector2Int chunk in loaded)
            {
                if (Mathf.Abs(chunk.x - center.x) > maxDistance || Mathf.Abs(chunk.y - center.y) > maxDistance) toUnload.Add(chunk);
            }
        }
    }
}

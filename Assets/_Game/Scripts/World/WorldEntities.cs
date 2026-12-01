using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.SaveSystem;
using UnityEngine;

namespace Deadzone.World
{
    /// <summary>WM.03 entity model on the large world. Ids are stable for the lifetime of a world seed.</summary>
    public enum WorldEntityKind
    {
        ResourceNode = 0,
        ZombieHorde = 1,
        EliteMutant = 2,
        WorldBoss = 3
    }

    public sealed class WorldEntity
    {
        public string id;
        public WorldEntityKind kind;
        public int x;
        public int y;
        public int level;
        public ResourceType resource;
        public long amount;
        public WorldBiome biome;
        public Vector2Int Chunk => WorldGrid.ChunkOf(x, y);
    }

    /// <summary>
    /// Deterministic per-chunk generation (WM.03): resource nodes, zombie hordes, rare elites and a world boss
    /// every 8×8 chunk block. No Random state: the same seed always produces the same entities.
    /// </summary>
    public static class WorldEntityGenerator
    {
        private const int ResourceNodePercent = 3;   // of tiles in a chunk
        private const int HordePercent = 1;
        private const int ElitePercent = 4;          // of 1.000 rolls

        public static List<WorldEntity> ForChunk(Vector2Int chunk, List<WorldEntity> into = null)
        {
            var list = into ?? new List<WorldEntity>();
            Vector2Int origin = WorldGrid.ChunkOrigin(chunk);
            int size = WorldSettings.ChunkSize;

            for (int ly = 0; ly < size; ly++)
            {
                for (int lx = 0; lx < size; lx++)
                {
                    int x = origin.x + lx;
                    int y = origin.y + ly;
                    if (!WorldGrid.InBounds(x, y)) continue;
                    WorldBiome biome = WorldRegions.BiomeAt(x, y);
                    int roll = Roll(x, y, 1);

                    if (roll % 10000 < ElitePercent)
                        list.Add(Entity(WorldEntityKind.EliteMutant, x, y, biome, LevelFor(biome, 3), default, 0, "e"));
                    else if (roll % 100 < HordePercent)
                        list.Add(Entity(WorldEntityKind.ZombieHorde, x, y, biome, LevelFor(biome, 1), default, 0, "h"));
                    else if (roll % 100 < ResourceNodePercent)
                    {
                        ResourceType resource = ResourceFor(biome, x, y);
                        list.Add(Entity(WorldEntityKind.ResourceNode, x, y, biome, LevelFor(biome, 0), resource, 500L + (roll % 7) * 250L, "r"));
                    }
                }
            }

            // One world boss per 8×8 chunk block, at the block centre chunk.
            int blockX = chunk.x / 8, blockY = chunk.y / 8;
            int bossChunkX = blockX * 8 + 4, bossChunkY = blockY * 8 + 4;
            if (chunk.x == bossChunkX && chunk.y == bossChunkY)
            {
                Vector2Int originBoss = WorldGrid.ChunkOrigin(chunk);
                int x = originBoss.x + size / 2, y = originBoss.y + size / 2;
                if (WorldGrid.InBounds(x, y))
                    list.Add(Entity(WorldEntityKind.WorldBoss, x, y, WorldRegions.BiomeAt(x, y), 30, default, 0, "b"));
            }
            return list;
        }

        private static WorldEntity Entity(WorldEntityKind kind, int x, int y, WorldBiome biome, int level,
            ResourceType resource, long amount, string tag) => new WorldEntity
        {
            id = "w:" + x + ":" + y + ":" + tag,
            kind = kind,
            x = x,
            y = y,
            level = level,
            resource = resource,
            amount = amount,
            biome = biome
        };

        private static int Roll(int x, int y, int salt)
        {
            unchecked
            {
                int hash = WorldSettings.Seed * 486187739 + salt;
                hash = hash * 397 ^ x;
                hash = hash * 397 ^ y;
                hash ^= hash >> 16;
                return hash & 0x7fffffff;
            }
        }

        private static int LevelFor(WorldBiome biome, int bonus)
        {
            int baseLevel = biome switch
            {
                WorldBiome.SurvivorOutskirts => 3,
                WorldBiome.AbandonedMetropolis => 8,
                WorldBiome.IndustrialWasteland => 12,
                WorldBiome.QuarantineZone => 16,
                WorldBiome.FrozenFrontier => 20,
                WorldBiome.DesertBadlands => 24,
                WorldBiome.InfectedForest => 28,
                _ => 35
            };
            return baseLevel + bonus;
        }

        private static ResourceType ResourceFor(WorldBiome biome, int x, int y)
        {
            int pick = Roll(x, y, 2) % 3;
            return biome switch
            {
                WorldBiome.SurvivorOutskirts => pick == 0 ? ResourceType.Food : ResourceType.Wood,
                WorldBiome.AbandonedMetropolis => pick == 0 ? ResourceType.Steel : ResourceType.Gold,
                WorldBiome.IndustrialWasteland => pick == 0 ? ResourceType.Steel : ResourceType.Fuel,
                WorldBiome.QuarantineZone => pick == 0 ? ResourceType.Energy : ResourceType.Steel,
                WorldBiome.FrozenFrontier => pick == 0 ? ResourceType.Wood : ResourceType.Steel,
                WorldBiome.DesertBadlands => pick == 0 ? ResourceType.Fuel : ResourceType.Gold,
                WorldBiome.InfectedForest => pick == 0 ? ResourceType.Wood : ResourceType.Energy,
                _ => pick == 0 ? ResourceType.Gold : ResourceType.Steel
            };
        }
    }

    /// <summary>
    /// Spatial index for streamed chunks (WM.03): only loaded chunks hold entities in memory.
    /// Queries never allocate the whole world.
    /// </summary>
    public sealed class WorldEntityIndex
    {
        private readonly Dictionary<string, List<WorldEntity>> byChunk = new Dictionary<string, List<WorldEntity>>();
        private readonly Dictionary<string, WorldEntity> byId = new Dictionary<string, WorldEntity>();

        public int LoadedChunks => byChunk.Count;
        public int Count { get; private set; }

        public IReadOnlyList<WorldEntity> LoadChunk(Vector2Int chunk)
        {
            string key = WorldGrid.ChunkKey(chunk);
            if (byChunk.TryGetValue(key, out List<WorldEntity> existing)) return existing;
            var entities = new List<WorldEntity>();
            WorldEntityGenerator.ForChunk(chunk, entities);
            byChunk[key] = entities;
            foreach (WorldEntity entity in entities) byId[entity.id] = entity;
            Count += entities.Count;
            return entities;
        }

        public void UnloadChunk(Vector2Int chunk)
        {
            string key = WorldGrid.ChunkKey(chunk);
            if (!byChunk.TryGetValue(key, out List<WorldEntity> entities)) return;
            foreach (WorldEntity entity in entities) byId.Remove(entity.id);
            Count -= entities.Count;
            byChunk.Remove(key);
        }

        public WorldEntity Get(string id) => id != null && byId.TryGetValue(id, out WorldEntity entity) ? entity : null;

        /// <summary>Entities of a kind around a tile, limited to loaded chunks. Results are sorted by distance.</summary>
        public List<WorldEntity> Query(int x, int y, int radius, WorldEntityKind? kind = null)
        {
            var result = new List<WorldEntity>();
            Vector2Int center = WorldGrid.ChunkOf(x, y);
            int chunkRadius = Mathf.CeilToInt(radius / (float)WorldSettings.ChunkSize) + 1;
            for (int cy = center.y - chunkRadius; cy <= center.y + chunkRadius; cy++)
            {
                for (int cx = center.x - chunkRadius; cx <= center.x + chunkRadius; cx++)
                {
                    if (!byChunk.TryGetValue(WorldGrid.ChunkKey(new Vector2Int(cx, cy)), out List<WorldEntity> list)) continue;
                    foreach (WorldEntity entity in list)
                    {
                        if (kind.HasValue && entity.kind != kind.Value) continue;
                        if (Mathf.Abs(entity.x - x) > radius || Mathf.Abs(entity.y - y) > radius) continue;
                        result.Add(entity);
                    }
                }
            }
            result.Sort((a, b) =>
            {
                int da = Mathf.Abs(a.x - x) + Mathf.Abs(a.y - y);
                int db = Mathf.Abs(b.x - x) + Mathf.Abs(b.y - y);
                return da != db ? da.CompareTo(db) : string.CompareOrdinal(a.id, b.id);
            });
            return result;
        }
    }

    /// <summary>WM.03 bookmarks: up to 20 named coordinates, saved with the player data.</summary>
    public static class WorldBookmarks
    {
        public const int MaxBookmarks = 20;

        public static List<WorldBookmarkData> Ensure(PlayerData data)
        {
            if (data.world == null) data.world = new WorldProgressData();
            if (data.world.bookmarks == null) data.world.bookmarks = new List<WorldBookmarkData>();
            data.world.bookmarks.RemoveAll(b => b == null || !WorldGrid.InBounds(b.x, b.y) || string.IsNullOrEmpty(b.name));
            return data.world.bookmarks;
        }

        public static bool Add(PlayerData data, string name, int x, int y)
        {
            List<WorldBookmarkData> list = Ensure(data);
            if (list.Count >= MaxBookmarks || string.IsNullOrWhiteSpace(name) || !WorldGrid.InBounds(x, y)) return false;
            if (list.Exists(b => b.x == x && b.y == y)) return false;
            list.Add(new WorldBookmarkData { name = name.Trim(), x = x, y = y });
            return true;
        }

        public static bool RemoveAt(PlayerData data, int index)
        {
            List<WorldBookmarkData> list = Ensure(data);
            if (index < 0 || index >= list.Count) return false;
            list.RemoveAt(index);
            return true;
        }

        public static bool Remove(PlayerData data, int x, int y)
        {
            List<WorldBookmarkData> list = Ensure(data);
            return list.RemoveAll(b => b.x == x && b.y == y) > 0;
        }
    }
}

using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.SaveSystem;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>WM.03: deterministic world entities, spatial index queries and saved bookmarks.</summary>
    public sealed class WorldEntityTests
    {
        [SetUp]
        public void SetUp() => WorldSettings.Reset();

        [TearDown]
        public void TearDown() => WorldSettings.Reset();

        [Test]
        public void Generation_IsDeterministic_AndIdsAreStable()
        {
            var first = WorldEntityGenerator.ForChunk(new Vector2Int(12, 12));
            var second = WorldEntityGenerator.ForChunk(new Vector2Int(12, 12));
            Assert.AreEqual(first.Count, second.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].id, second[i].id);
                Assert.AreEqual(first[i].kind, second[i].kind);
                Assert.AreEqual(first[i].x, second[i].x);
                Assert.AreEqual(first[i].y, second[i].y);
            }
        }

        [Test]
        public void Entities_AreInsideTheChunk_AndHaveKnownBiomes()
        {
            var chunk = new Vector2Int(20, 20);
            Vector2Int origin = WorldGrid.ChunkOrigin(chunk);
            foreach (WorldEntity entity in WorldEntityGenerator.ForChunk(chunk))
            {
                Assert.GreaterOrEqual(entity.x, origin.x);
                Assert.Less(entity.x, origin.x + WorldSettings.ChunkSize);
                Assert.GreaterOrEqual(entity.y, origin.y);
                Assert.Less(entity.y, origin.y + WorldSettings.ChunkSize);
                Assert.AreEqual(WorldRegions.BiomeAt(entity.x, entity.y), entity.biome);
            }
        }

        [Test]
        public void AChunk_ProducesResourceNodes_AndABossBlockHasABoss()
        {
            var chunk = new Vector2Int(4, 4); // centre of the first 8×8 block
            List<WorldEntity> entities = WorldEntityGenerator.ForChunk(chunk);
            Assert.IsTrue(entities.Exists(e => e.kind == WorldEntityKind.ResourceNode));
            Assert.IsTrue(entities.Exists(e => e.kind == WorldEntityKind.WorldBoss), "boss block centre");

            var other = new Vector2Int(13, 13);
            Assert.IsFalse(WorldEntityGenerator.ForChunk(other).Exists(e => e.kind == WorldEntityKind.WorldBoss));
        }

        [Test]
        public void Index_LoadsAndUnloadsChunks()
        {
            var index = new WorldEntityIndex();
            var chunk = new Vector2Int(10, 10);
            int loaded = index.LoadChunk(chunk).Count;
            Assert.Greater(loaded, 0);
            Assert.AreEqual(1, index.LoadedChunks);
            Assert.AreEqual(loaded, index.Count);

            index.UnloadChunk(chunk);
            Assert.AreEqual(0, index.LoadedChunks);
            Assert.AreEqual(0, index.Count);
            Assert.IsNull(index.Get("w:0:0:r"));
        }

        [Test]
        public void Index_GetAndQuery_FilterByKindAndDistance()
        {
            var index = new WorldEntityIndex();
            var chunk = new Vector2Int(12, 12);
            var entities = index.LoadChunk(chunk);
            WorldEntity first = null;
            foreach (WorldEntity candidate in entities) if (candidate.kind == WorldEntityKind.ResourceNode) { first = candidate; break; }
            Assert.IsNotNull(first);
            Assert.AreSame(first, index.Get(first.id));

            List<WorldEntity> queried = index.Query(first.x, first.y, 40, WorldEntityKind.ResourceNode);
            Assert.IsNotEmpty(queried);
            foreach (WorldEntity entity in queried)
            {
                Assert.AreEqual(WorldEntityKind.ResourceNode, entity.kind);
                Assert.LessOrEqual(System.Math.Abs(entity.x - first.x), 40);
                Assert.LessOrEqual(System.Math.Abs(entity.y - first.y), 40);
            }
        }

        [Test]
        public void Query_DistancesAreSorted()
        {
            var index = new WorldEntityIndex();
            index.LoadChunk(new Vector2Int(12, 12));
            var all = index.Query(400, 400, 200);
            for (int i = 1; i < all.Count; i++)
            {
                int previous = System.Math.Abs(all[i - 1].x - 400) + System.Math.Abs(all[i - 1].y - 400);
                int current = System.Math.Abs(all[i].x - 400) + System.Math.Abs(all[i].y - 400);
                Assert.LessOrEqual(previous, current);
            }
        }
    }

    public sealed class WorldBookmarkTests
    {
        [SetUp]
        public void SetUp() => WorldSettings.Reset();

        [TearDown]
        public void TearDown() => WorldSettings.Reset();

        [Test]
        public void AddRemove_AndDuplicateRules()
        {
            var data = new PlayerData();
            Assert.IsTrue(WorldBookmarks.Add(data, "Karargâh", 600, 600));
            Assert.IsFalse(WorldBookmarks.Add(data, "Aynı", 600, 600), "no duplicate coordinates");
            Assert.IsFalse(WorldBookmarks.Add(data, "  ", 10, 10));
            Assert.IsFalse(WorldBookmarks.Add(data, "Dışarı", -1, 0));
            Assert.AreEqual(1, A(data).Count);
            Assert.IsTrue(WorldBookmarks.Remove(data, 600, 600));
            Assert.AreEqual(0, A(data).Count);
        }

        [Test]
        public void List_IsCapped()
        {
            var data = new PlayerData();
            for (int i = 0; i < WorldBookmarks.MaxBookmarks + 5; i++)
                Assert.AreEqual(i < WorldBookmarks.MaxBookmarks, WorldBookmarks.Add(data, "B" + i, i, 0));
            Assert.AreEqual(WorldBookmarks.MaxBookmarks, A(data).Count);
        }

        [Test]
        public void OldSavesWithNullBookmarks_AreSanitized()
        {
            var data = new PlayerData { world = new WorldProgressData { bookmarks = null } };
            Assert.AreEqual(0, WorldBookmarks.Ensure(data).Count);
            data.world.bookmarks.Add(new WorldBookmarkData { name = "bozuk", x = -5, y = 0 });
            data.world.bookmarks.Add(new WorldBookmarkData { name = "", x = 5, y = 5 });
            Assert.AreEqual(0, WorldBookmarks.Ensure(data).Count, "invalid entries are dropped");
            WorldBookmarks.Add(data, "iyi", 100, 100);
            Assert.AreEqual(1, WorldBookmarks.Ensure(data).Count);
        }

        private static List<WorldBookmarkData> A(PlayerData data) => WorldBookmarks.Ensure(data);
    }
}

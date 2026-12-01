using System.Collections.Generic;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>WM.01: large-world coordinates, chunks, deterministic regions and the chunk streaming diff.</summary>
    public sealed class WorldGridTests
    {
        [TearDown]
        public void TearDown() => WorldSettings.Reset();

        [Test]
        public void DefaultsAreTheSpecifiedLargeWorld()
        {
            WorldSettings.Reset();
            Assert.AreEqual(1200, WorldSettings.Width);
            Assert.AreEqual(1200, WorldSettings.Height);
            Assert.AreEqual(32, WorldSettings.ChunkSize);
            Assert.AreEqual(38, WorldGrid.ChunkCountX);
            Assert.AreEqual(38, WorldGrid.ChunkCountY);
        }

        [Test]
        public void Configure_IsValidatedAndApplied()
        {
            WorldSettings.Configure(256, 128, 32, 7);
            Assert.AreEqual(256, WorldSettings.Width);
            Assert.AreEqual(128, WorldSettings.Height);
            Assert.AreEqual(8, WorldGrid.ChunkCountX);
            Assert.AreEqual(4, WorldGrid.ChunkCountY);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => WorldSettings.Configure(31, 1200, 32, 1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => WorldSettings.Configure(1200, 1200, 4, 1));
        }

        [Test]
        public void ChunkCoordinatesRoundTrip()
        {
            var chunk = WorldGrid.ChunkOf(37, 70);
            Assert.AreEqual(new Vector2Int(1, 2), chunk);
            Assert.AreEqual(new Vector2Int(32, 64), WorldGrid.ChunkOrigin(chunk));
            Assert.AreEqual(new Vector2Int(5, 6), WorldGrid.LocalOf(37, 70));
            Assert.AreEqual("1:2", WorldGrid.ChunkKey(chunk));
        }

        [Test]
        public void BoundsCoverTheWholeWorld()
        {
            Assert.IsTrue(WorldGrid.InBounds(0, 0));
            Assert.IsTrue(WorldGrid.InBounds(1199, 1199));
            Assert.IsFalse(WorldGrid.InBounds(-1, 0));
            Assert.IsFalse(WorldGrid.InBounds(0, 1200));
        }

        [Test]
        public void HomeRegionSitsInTheCentreOfTheWorld()
        {
            Assert.AreEqual(584, WorldSettings.HomeOriginX);
            Assert.AreEqual(584, WorldSettings.HomeOriginY);
            Assert.IsTrue(WorldGrid.TryHomeToWorld(16, 16, out Vector2Int world));
            Assert.AreEqual(new Vector2Int(600, 600), world);
            Assert.IsTrue(WorldGrid.TryWorldToHome(world.x, world.y, out Vector2Int home));
            Assert.AreEqual(new Vector2Int(16, 16), home);
            Assert.IsFalse(WorldGrid.TryWorldToHome(0, 0, out _), "far outside the saved home map");
            Assert.IsFalse(WorldGrid.TryHomeToWorld(32, 0, out _));
        }

        [Test]
        public void BiomeGeneration_IsDeterministic()
        {
            for (int i = 0; i < 50; i++)
            {
                int x = (i * 397) % WorldSettings.Width;
                int y = (i * 811) % WorldSettings.Height;
                Assert.AreEqual(WorldRegions.BiomeAt(x, y), WorldRegions.BiomeAt(x, y));
                Assert.AreEqual(WorldRegions.TileSeed(x, y), WorldRegions.TileSeed(x, y));
            }
        }

        [Test]
        public void HomeTiles_AreSurvivorOutskirts()
        {
            for (int y = WorldSettings.HomeOriginY; y < WorldSettings.HomeOriginY + WorldSettings.HomeRegionSize; y += 7)
                for (int x = WorldSettings.HomeOriginX; x < WorldSettings.HomeOriginX + WorldSettings.HomeRegionSize; x += 7)
                    Assert.AreEqual(WorldBiome.SurvivorOutskirts, WorldRegions.BiomeAt(x, y));
        }

        [Test]
        public void AllEightBiomes_AppearAroundTheWorld()
        {
            var seen = new HashSet<WorldBiome>();
            for (int i = 0; i < 720; i++)
            {
                float angle = i * Mathf.PI / 360f;
                int x = (int)(WorldSettings.WorldCenter.x + Mathf.Cos(angle) * 300f);
                int y = (int)(WorldSettings.WorldCenter.y + Mathf.Sin(angle) * 300f);
                if (!WorldGrid.InBounds(x, y)) continue;
                seen.Add(WorldRegions.BiomeAt(x, y));
            }
            CollectionAssert.AreEquivalent(WorldRegions.All, seen);
        }

        [Test]
        public void RegionNames_ExistInBothLanguages()
        {
            foreach (WorldBiome biome in WorldRegions.All)
                Assert.IsTrue(Core.Loc.Has(WorldRegions.KeyOf(biome)), WorldRegions.KeyOf(biome));
        }
    }

    /// <summary>WM.01: chunk streaming keeps only the ring around the camera.</summary>
    public sealed class ChunkStreamingTests
    {
        [SetUp]
        public void SetUp() => WorldSettings.Reset();

        [TearDown]
        public void TearDown() => WorldSettings.Reset();

        [Test]
        public void FirstFrame_LoadsTheFullRing()
        {
            var loaded = new List<Vector2Int>();
            var toLoad = new List<Vector2Int>();
            var toUnload = new List<Vector2Int>();
            ChunkStreaming.Diff(new Vector2Int(10, 10), 2, loaded, toLoad, toUnload);

            Assert.AreEqual(25, toLoad.Count, "5×5 ring");
            Assert.IsEmpty(toUnload);
            CollectionAssert.Contains(toLoad, new Vector2Int(8, 8));
            CollectionAssert.Contains(toLoad, new Vector2Int(12, 12));
        }

        [Test]
        public void MovingTheCamera_KeepsSharedChunks_AndUnloadsTheFarSide()
        {
            var loaded = new List<Vector2Int>();
            var toLoad = new List<Vector2Int>();
            var toUnload = new List<Vector2Int>();
            ChunkStreaming.Diff(new Vector2Int(10, 10), 2, loaded, toLoad, toUnload);
            loaded.AddRange(toLoad);

            ChunkStreaming.Diff(new Vector2Int(11, 10), 2, loaded, toLoad, toUnload);
            Assert.AreEqual(5, toLoad.Count, "the new column");
            Assert.AreEqual(5, toUnload.Count, "the far column leaves the ring");
            CollectionAssert.Contains(toUnload, new Vector2Int(8, 10));

            ChunkStreaming.Diff(new Vector2Int(14, 10), 2, loaded, toLoad, toUnload);
            CollectionAssert.Contains(toUnload, new Vector2Int(8, 8));
            CollectionAssert.DoesNotContain(toUnload, new Vector2Int(14, 10));
        }

        [Test]
        public void EdgeChunks_AreClampedToTheWorld()
        {
            var loaded = new List<Vector2Int>();
            var toLoad = new List<Vector2Int>();
            var toUnload = new List<Vector2Int>();
            ChunkStreaming.Diff(Vector2Int.zero, 2, loaded, toLoad, toUnload);
            foreach (Vector2Int chunk in toLoad)
            {
                Assert.GreaterOrEqual(chunk.x, 0);
                Assert.GreaterOrEqual(chunk.y, 0);
                Assert.Less(chunk.x, WorldGrid.ChunkCountX);
                Assert.Less(chunk.y, WorldGrid.ChunkCountY);
            }
        }
    }
}

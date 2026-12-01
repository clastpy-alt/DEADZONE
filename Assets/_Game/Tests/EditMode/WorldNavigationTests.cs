using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>WM.02: camera limits and coordinate navigation over the large world.</summary>
    public sealed class WorldCameraMathTests
    {
        [SetUp]
        public void SetUp() => WorldSettings.Reset();

        [TearDown]
        public void TearDown() => WorldSettings.Reset();

        [Test]
        public void ClampCenter_KeepsTheViewInsideTheWorld()
        {
            Vector2 center = WorldCameraMath.ClampCenter(new Vector2(-50f, 5000f), 40f);
            Assert.GreaterOrEqual(center.x, 40f);
            Assert.LessOrEqual(center.x, WorldSettings.Width - 40f);
            Assert.GreaterOrEqual(center.y, 40f);
            Assert.LessOrEqual(center.y, WorldSettings.Height - 40f);
        }

        [Test]
        public void ZoomedOutBeyondTheWorld_CentresIt()
        {
            Vector2 center = WorldCameraMath.ClampCenter(new Vector2(10f, 10f), 5000f);
            Assert.AreEqual(WorldSettings.Width * 0.5f, center.x, 0.001f);
            Assert.AreEqual(WorldSettings.Height * 0.5f, center.y, 0.001f);
        }

        [Test]
        public void Pan_RespectsTheClamp()
        {
            Vector2 start = new Vector2(600f, 600f);
            Vector2 moved = WorldCameraMath.Pan(start, new Vector2(-9999f, 0f), 30f);
            Assert.AreEqual(30f, moved.x, 0.001f);
        }

        [Test]
        public void Zoom_IsClampedToItsLimits()
        {
            Assert.AreEqual(WorldCameraMath.MinHalfViewTiles, WorldCameraMath.ClampHalfView(-5f));
            Assert.AreEqual(WorldCameraMath.MaxHalfViewTiles, WorldCameraMath.ClampHalfView(9999f));
            Assert.AreEqual(50f, WorldCameraMath.ClampHalfView(50f));
        }

        [Test]
        public void ScreenAndTileMapping_RoundTrips()
        {
            var center = new Vector2(600f, 600f);
            Vector2 screen = new Vector2(0.25f, 0.75f);
            Vector2 tile = WorldCameraMath.ScreenToTile(screen, center, 40f, 0.5625f);
            Vector2 back = WorldCameraMath.TileToScreen(tile, center, 40f, 0.5625f);
            Assert.AreEqual(screen.x, back.x, 1e-4f);
            Assert.AreEqual(screen.y, back.y, 1e-4f);
        }

        [Test]
        public void CenterChunk_IsClampedAtTheEdges()
        {
            Assert.AreEqual(new Vector2Int(0, 0), WorldCameraMath.CenterChunk(new Vector2(-10f, -10f)));
            Assert.AreEqual(new Vector2Int(WorldGrid.ChunkCountX - 1, WorldGrid.ChunkCountY - 1),
                WorldCameraMath.CenterChunk(new Vector2(5000f, 5000f)));
        }
    }

    public sealed class WorldNavigationTests
    {
        [SetUp]
        public void SetUp() => WorldSettings.Reset();

        [TearDown]
        public void TearDown() => WorldSettings.Reset();

        [Test]
        public void Parse_AcceptsTheCommonCoordinateForms()
        {
            Assert.IsTrue(WorldNavigation.TryParse("600:600", out Vector2Int colon));
            Assert.AreEqual(new Vector2Int(600, 600), colon);
            Assert.IsTrue(WorldNavigation.TryParse("12, 34", out Vector2Int comma));
            Assert.AreEqual(new Vector2Int(12, 34), comma);
            Assert.IsTrue(WorldNavigation.TryParse("  7 8 ", out Vector2Int spaces));
            Assert.AreEqual(new Vector2Int(7, 8), spaces);
        }

        [Test]
        public void Parse_RejectsBadInput_AndOutOfBounds()
        {
            Assert.IsFalse(WorldNavigation.TryParse("", out _));
            Assert.IsFalse(WorldNavigation.TryParse("hello", out _));
            Assert.IsFalse(WorldNavigation.TryParse("12", out _));
            Assert.IsFalse(WorldNavigation.TryParse("-1:0", out _));
            Assert.IsFalse(WorldNavigation.TryParse("1200:0", out _));
            Assert.IsFalse(WorldNavigation.TryParse("1:2:3", out _));
        }

        [Test]
        public void Format_RoundTripsThroughParse()
        {
            var tile = new Vector2Int(1199, 1);
            Assert.IsTrue(WorldNavigation.TryParse(WorldNavigation.Format(tile), out Vector2Int parsed));
            Assert.AreEqual(tile, parsed);
        }

        [Test]
        public void Clamp_KeepsTilesInside()
        {
            Assert.AreEqual(new Vector2Int(0, 0), WorldNavigation.Clamp(new Vector2Int(-4, -9)));
            Assert.AreEqual(new Vector2Int(1199, 1199), WorldNavigation.Clamp(new Vector2Int(5000, 5000)));
        }

        [Test]
        public void RegionName_IsLocalized()
        {
            Assert.AreEqual(Core.Loc.T("world.region.survivoroutskirts"), WorldNavigation.RegionName(600, 600));
            Assert.IsNotEmpty(WorldNavigation.RegionName(1000, 100));
        }

        [Test]
        public void HomeToWorld_AddsTheHomeOrigin()
        {
            Assert.AreEqual(new Vector2Int(600, 600), WorldNavigation.HomeToWorld(new Vector2Int(16, 16)));
        }
    }
}

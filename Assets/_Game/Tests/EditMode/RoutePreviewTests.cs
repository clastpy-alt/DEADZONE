using Deadzone.UI;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>05.07 route preview geometry: dots between the base and the target, with a gap around both ends, following the terrain.</summary>
    public sealed class RoutePreviewTests
    {
        [Test]
        public void Route_StaysBetweenTheTwoEnds_WithGaps_AndEvenSpacing()
        {
            var from = new Vector3(16.5f, 0f, 16.5f);
            var to = new Vector3(16.5f, 0f, 26.5f);                 // 10 cells north
            var points = WorldMapView.RoutePoints(from, to, 0.5f, 1f, 1f);
            Assert.Greater(points.Count, 10);
            Assert.AreEqual(16.5f, points[0].x, 0.001f);
            Assert.AreEqual(17.5f, points[0].z, 0.001f, "starts one cell away from the base");
            Assert.LessOrEqual(points[points.Count - 1].z, 25.5f + 0.001f, "stops before the target model");
            for (int i = 1; i < points.Count; i++)
                Assert.AreEqual(0.5f, Vector2.Distance(new Vector2(points[i].x, points[i].z), new Vector2(points[i - 1].x, points[i - 1].z)), 0.001f);
            foreach (Vector3 p in points) Assert.Greater(p.y, 0.1f, "dots float just above the ground");
        }

        [Test]
        public void ARouteThatIsTooShort_HasNoDots_AndALongerOneHasMore()
        {
            var from = new Vector3(16.5f, 0f, 16.5f);
            Assert.IsEmpty(WorldMapView.RoutePoints(from, new Vector3(17.5f, 0f, 17.5f)), "neighbouring cells leave no room for a route");
            int near = WorldMapView.RoutePoints(from, new Vector3(16.5f, 0f, 20.5f)).Count;
            int far = WorldMapView.RoutePoints(from, new Vector3(16.5f, 0f, 28.5f)).Count;
            Assert.Greater(far, near);
        }

        [Test]
        public void Route_IsDiagonalAware_AndDeterministic()
        {
            var from = new Vector3(16.5f, 0f, 16.5f);
            var to = new Vector3(24.5f, 0f, 24.5f);
            var a = WorldMapView.RoutePoints(from, to);
            var b = WorldMapView.RoutePoints(from, to);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i], b[i]);
            Assert.Greater(a[a.Count - 1].x, a[0].x);
            Assert.Greater(a[a.Count - 1].z, a[0].z);
        }
    }
}

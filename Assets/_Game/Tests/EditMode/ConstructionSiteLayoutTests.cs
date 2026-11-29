using System.Collections.Generic;
using Deadzone.Buildings;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    public sealed class ConstructionSiteLayoutTests
    {
        private static readonly Vector3 Center = new Vector3(10f, 0.25f, -4f);
        private static readonly Vector2 Half = new Vector2(3f, 2.5f);

        private static List<ConstructionSiteLayout.Placement> Layout(int perimeter = 6, int material = 5, int seed = 42) =>
            ConstructionSiteLayout.Compute(Center, Half, 0.25f, perimeter, material, seed, 0.8f);

        [Test]
        public void Compute_ReturnsRequestedCounts_PerKind()
        {
            var placements = Layout();
            Assert.AreEqual(6, placements.FindAll(p => p.kind == ConstructionSiteLayout.Kind.Perimeter).Count);
            Assert.AreEqual(5, placements.FindAll(p => p.kind == ConstructionSiteLayout.Kind.Material).Count);
        }

        [Test]
        public void EveryProp_IsOutsideTheFootprint_AndOnTheGround()
        {
            foreach (var p in Layout())
            {
                bool insideX = Mathf.Abs(p.position.x - Center.x) < Half.x;
                bool insideZ = Mathf.Abs(p.position.z - Center.z) < Half.y;
                Assert.IsFalse(insideX && insideZ, $"prop at {p.position} is inside the building footprint");
                Assert.AreEqual(0.25f, p.position.y, 1e-4f, "props stand on the footprint's ground height");
            }
        }

        [Test]
        public void PropsOnTheSameRing_KeepMinimumSpacing()
        {
            var placements = Layout(perimeter: 12, material: 12);
            foreach (ConstructionSiteLayout.Kind kind in new[] { ConstructionSiteLayout.Kind.Perimeter, ConstructionSiteLayout.Kind.Material })
            {
                var ring = placements.FindAll(p => p.kind == kind);
                for (int i = 0; i < ring.Count; i++)
                for (int j = i + 1; j < ring.Count; j++)
                {
                    float d = Vector3.Distance(ring[i].position, ring[j].position);
                    // Straight-line distance can be shorter than ring distance around a corner (factor 1/sqrt 2).
                    Assert.GreaterOrEqual(d, ConstructionSiteLayout.MinSpacing * 0.7f, $"{kind} props {i} and {j} overlap ({d:0.00} m)");
                }
            }
        }

        [Test]
        public void SameSeed_GivesSameSite_DifferentSeed_GivesDifferentSite()
        {
            var a = Layout(seed: 7);
            var b = Layout(seed: 7);
            var c = Layout(seed: 8);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].position, b[i].position);
                Assert.AreEqual(a[i].yawDegrees, b[i].yawDegrees);
            }
            Assert.AreNotEqual(a[0].position, c[0].position, "a different building id gets a different arrangement");
        }

        [Test]
        public void TinyFootprint_CapsCountInsteadOfOverlapping()
        {
            var placements = ConstructionSiteLayout.Compute(Vector3.zero, new Vector2(0.1f, 0.1f), 0f, 50, 50, 1, 0.2f);
            int perimeterCapacity = ConstructionSiteLayout.Capacity(new Vector2(0.3f, 0.3f));
            Assert.LessOrEqual(placements.FindAll(p => p.kind == ConstructionSiteLayout.Kind.Perimeter).Count, perimeterCapacity);
            Assert.Less(placements.Count, 100);
        }

        [Test]
        public void ZeroOrNegativeCounts_ProduceNothing()
        {
            Assert.AreEqual(0, ConstructionSiteLayout.Compute(Center, Half, 0f, 0, -3, 1).Count);
        }

        [Test]
        public void SeedFor_IsStable_ForTheSameBuildingId()
        {
            Assert.AreEqual(ConstructionSiteLayout.SeedFor("steel_mill"), ConstructionSiteLayout.SeedFor("steel_mill"));
            Assert.AreNotEqual(ConstructionSiteLayout.SeedFor("steel_mill"), ConstructionSiteLayout.SeedFor("food_farm"));
            Assert.AreEqual(ConstructionSiteLayout.SeedFor(null), ConstructionSiteLayout.SeedFor(string.Empty));
        }
    }
}

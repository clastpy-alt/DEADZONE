using System.Linq;
using Deadzone.EditorTools;
using Deadzone.Visuals;
using Deadzone.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>DZ-005 world-map close-up crowd: caps, slot placement, primitive swap, licensed walker gate.</summary>
    public sealed class WorldMapZombieCrowdTests
    {
        private static WorldNode FirstHorde(int radius) =>
            WorldMap.Nodes.First(n => n.kind == WorldNodeKind.ZombieHorde && WorldMap.IsVisible(n.x, n.y, radius));

        [Test]
        public void Cap_GrowsWithTheProfile_AndHighCoversTheBiggestHorde()
        {
            Assert.Less(WorldMapZombieCrowd.CapFor(GraphicsQuality.Low), WorldMapZombieCrowd.CapFor(GraphicsQuality.Medium));
            Assert.Less(WorldMapZombieCrowd.CapFor(GraphicsQuality.Medium), WorldMapZombieCrowd.CapFor(GraphicsQuality.High));
            int biggest = WorldMap.Nodes.Where(n => n.kind == WorldNodeKind.ZombieHorde).Max(WorldMapMarkers.CrowdSize);
            Assert.GreaterOrEqual(WorldMapZombieCrowd.CapFor(GraphicsQuality.High), biggest);
        }

        [Test]
        public void Slots_AreDeterministic_AndStayOnTheHordeRing()
        {
            var center = new Vector3(10.5f, 0.3f, 7.5f);
            var a = WorldMapZombieCrowd.Slots(center, 7, 42);
            var b = WorldMapZombieCrowd.Slots(center, 7, 42);
            Assert.AreEqual(7, a.Count);
            CollectionAssert.AreEqual(a, b);
            foreach (Vector3 p in a)
            {
                float r = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(center.x, center.z));
                Assert.That(r, Is.InRange(0.11f, 0.43f), "inside the horde's own cell area");
            }
        }

        [Test]
        public void RealCrowd_ReplacesExactlyThatHordesPrimitives_TapTargetsUnchanged()
        {
            int radius = WorldMap.Size;
            WorldNode horde = FirstHorde(radius);
            WorldMapMarkers plain = WorldMapMarkers.Build(radius, null, null);
            WorldMapMarkers swapped = WorldMapMarkers.Build(radius, null, null, null, horde.id);
            Assert.AreEqual(plain.HordeZombies - WorldMapMarkers.CrowdSize(horde), swapped.HordeZombies);
            Assert.AreEqual(plain.Picks.Count, swapped.Picks.Count);
            for (int i = 0; i < plain.Picks.Count; i++)
                Assert.AreEqual(plain.Picks[i].position, swapped.Picks[i].position);
        }

        [Test]
        public void VariantScale_GivesThreeDeterministicSizes()
        {
            Assert.AreEqual(0.94f, WorldMapZombieCrowd.VariantScale(0), 1e-4f);
            Assert.AreEqual(0.99f, WorldMapZombieCrowd.VariantScale(1), 1e-4f);
            Assert.AreEqual(1.04f, WorldMapZombieCrowd.VariantScale(2), 1e-4f);
            Assert.AreEqual(WorldMapZombieCrowd.VariantScale(0), WorldMapZombieCrowd.VariantScale(3), "the cycle repeats");
            Assert.AreEqual(WorldMapZombieCrowd.VariantScale(1), WorldMapZombieCrowd.VariantScale(-2), "negative indices are safe");
        }

        [Test]
        public void NormalisedScale_MakesTheModelTheRequestedHeight()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);   // 1 unit tall
            try { Assert.AreEqual(0.42f, WorldMapZombieCrowd.NormalisedScale(cube, 0.42f), 1e-4f); }
            finally { Object.DestroyImmediate(cube); }
        }

        [Test]
        public void InstalledWalker_HasAWalkingAnimator_AndAMobileTriangleCount()
        {
            var set = AssetDatabase.LoadAssetAtPath<WorldMapZombieSet>(WorldMapNatureTools.ZombieSetPath);
            if (set == null || set.walker == null) Assert.Ignore("Zombie_Walker (Asset Store, git-ignored) not installed: Tools > DEADZONE > Fab > Build World Map Zombie Set.");
            Animator animator = set.walker.GetComponentInChildren<Animator>(true);
            Assert.IsNotNull(animator, "walker has an Animator");
            var controller = animator.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
            Assert.IsNotNull(controller, "walker uses the shared humanoid controller");
            Assert.IsTrue(controller.parameters.Any(p => p.name == WorldMapZombieCrowd.SpeedParameter), "controller has the Speed parameter the crowd drives");
            int tris = set.walker.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s.sharedMesh != null)
                .Sum(s => Enumerable.Range(0, s.sharedMesh.subMeshCount).Sum(i => (int)s.sharedMesh.GetIndexCount(i) / 3));
            TestContext.WriteLine($"Zombie_Walker triangles: {tris}; worst case HIGH crowd: {tris * WorldMapZombieCrowd.CapFor(GraphicsQuality.High)}");
            Assert.Greater(tris, 0);
            Assert.LessOrEqual(tris * WorldMapZombieCrowd.CapFor(GraphicsQuality.High), 200000, "one close-up crowd stays within a desktop/mobile-high budget");
        }
    }
}

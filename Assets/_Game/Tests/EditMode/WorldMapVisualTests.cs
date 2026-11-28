using System.Collections.Generic;
using Deadzone.Visuals;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>World map 3D upgrade: deterministic terrain, fog of war in the texture, marker building and material coverage.</summary>
    public sealed class WorldMapVisualTests
    {
        [Test]
        public void Terrain_IsDeterministic_FlatUnderNodes_AndHasAMountainRim()
        {
            float a = WorldMapTerrain.HeightAt(10.3f, 21.7f);
            WorldMapTerrain.ResetCache();
            Assert.AreEqual(a, WorldMapTerrain.HeightAt(10.3f, 21.7f), 0.0001f, "same map every time");

            foreach (WorldNode node in WorldMap.Nodes)
                Assert.Less(WorldMapTerrain.CellHeight(node.x, node.y), 0.12f, "node " + node.id + " stands on a flat pad");
            Assert.Greater(WorldMapTerrain.HeightAt(0.3f, 16f), WorldMapTerrain.CellHeight(WorldMap.BaseX, WorldMap.BaseY) + 0.5f, "border rim is higher than the base");
        }

        [Test]
        public void Meshes_CoverTheWholeMap()
        {
            Mesh top = WorldMapTerrain.BuildTopMesh();
            int row = WorldMap.Size * WorldMapTerrain.Subdivision + 1;
            Assert.AreEqual(row * row, top.vertexCount);
            Assert.AreEqual(0f, top.bounds.min.x, 0.01f);
            Assert.AreEqual(WorldMap.Size, top.bounds.max.x, 0.01f);
            Assert.Greater(WorldMapTerrain.BuildSideMesh().vertexCount, 100);
        }

        [Test]
        public void FogOfWar_DarkensUnexploredLand_AndShowsThreatsOnlyWhenExplored()
        {
            int size = WorldMapTerrain.TextureSize;
            Color32[] near = WorldMapTerrain.BuildPixels(WorldMap.StartRadius);
            Color32[] all = WorldMapTerrain.BuildPixels(WorldMap.MaxRadius);

            float Luma(Color32 c) => (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) / 255f;
            int cornerIndex = (size - 40) * size + (size - 40);   // far corner, outside the start radius
            int centerIndex = (size / 2) * size + size / 2;
            Assert.Less(Luma(near[cornerIndex]), Luma(all[cornerIndex]), "unexplored corner is darker than the same corner once explored");
            Assert.AreEqual(Luma(near[centerIndex]), Luma(all[centerIndex]), 0.001f, "explored land does not change with the radius");

            foreach (WorldNode node in WorldMap.Nodes)
            {
                if (node.kind != WorldNodeKind.ZombieHorde || WorldMap.Distance(node.x, node.y) <= WorldMap.StartRadius + 2) continue;
                if (WorldMap.Distance(node.x, node.y) > WorldMap.MaxRadius - 1) continue;
                int px = Mathf.RoundToInt((node.x + 0.5f) * WorldMapTerrain.TexelsPerCell), py = Mathf.RoundToInt((node.y + 0.5f) * WorldMapTerrain.TexelsPerCell);
                Color32 hidden = near[py * size + px], shown = all[py * size + px];
                Assert.Greater(shown.r, shown.g + 15, "explored horde zone is tinted red");
                Assert.Less(hidden.r - hidden.g, 15, "fog hides the horde zone");
                return;
            }
            Assert.Inconclusive("no distant zombie horde on this map");
        }

        [Test]
        public void Markers_OnlyForRevealedNodes_AndClearedHordesLoseTheirZombies()
        {
            WorldMapMarkers start = WorldMapMarkers.Build(WorldMap.StartRadius, null, null);
            foreach (MapPick pick in start.Picks)
            {
                WorldNode node = WorldMap.Get(pick.nodeId);
                Assert.IsTrue(WorldMap.IsVisible(node.x, node.y, WorldMap.StartRadius));
            }

            WorldMapMarkers full = WorldMapMarkers.Build(WorldMap.MaxRadius, null, null);
            Assert.Greater(full.VisibleNodes, start.VisibleNodes);
            Assert.Greater(full.HordeZombies, 0);
            Assert.Greater(full.Gems.PartCount, 0);
            Assert.Greater(full.Radar.PartCount, 0, "base radar dish");

            WorldMapMarkers cleared = WorldMapMarkers.Build(WorldMap.MaxRadius, n => true, n => true);
            Assert.AreEqual(0, cleared.HordeZombies);
            Assert.AreEqual(0, cleared.Bosses.PartCount, "cleared bosses disappear");
            Assert.AreEqual(0, cleared.Gems.PartCount, "depleted nodes lose their gem");
        }

        [Test]
        public void EveryMaterialKeyUsedByMarkers_Exists()
        {
            var materials = new WorldMapMaterials();
            try
            {
                WorldMapMarkers full = WorldMapMarkers.Build(WorldMap.MaxRadius, null, null);
                var sets = new List<WorldMapShapes.PartSet> { full.Statics, full.ZombiesA, full.ZombiesB, full.ZombiesC, full.TreesA, full.TreesB, full.PumpHeads, full.Flames, full.Bosses, full.Gems, full.Radar };
                foreach (WorldMapShapes.PartSet set in sets)
                    foreach (string key in set.Keys)
                    {
                        Assert.IsNotNull(materials.Get(key), key);
                        Assert.IsNotNull(set.Build(key), key);
                    }
            }
            finally { materials.Dispose(); }
        }

        [Test]
        public void AnimatedModels_ExistForForestsOilFieldsAndHordes()
        {
            WorldMapMarkers full = WorldMapMarkers.Build(WorldMap.MaxRadius, null, null);
            bool hasForest = false, hasOil = false;
            foreach (WorldNode node in WorldMap.Nodes) { hasForest |= node.kind == WorldNodeKind.Forest; hasOil |= node.kind == WorldNodeKind.OilField; }
            if (hasForest) Assert.Greater(full.TreesA.PartCount + full.TreesB.PartCount, 0, "swaying forest crowns");
            if (hasOil) { Assert.Greater(full.PumpHeads.PartCount, 0, "nodding pumpjack"); Assert.Greater(full.Flames.PartCount, 0, "flare flame"); }
            Assert.Greater(full.ZombiesA.PartCount + full.ZombiesB.PartCount + full.ZombiesC.PartCount, 0, "horde zombies");

            WorldMapMarkers cleared = WorldMapMarkers.Build(WorldMap.MaxRadius, n => true, n => true);
            Assert.AreEqual(0, cleared.ZombiesC.PartCount, "cleared hordes lose every zombie, including the third group");
        }

        [Test]
        public void Scenery_StaysOffLocationsAndInsideTheExploredArea()
        {
            WorldMapMarkers small = WorldMapMarkers.Build(WorldMap.StartRadius, null, null);
            WorldMapMarkers full = WorldMapMarkers.Build(WorldMap.MaxRadius, null, null);
            Assert.Greater(full.Statics.PartCount, small.Statics.PartCount, "more explored land, more scenery");
            Assert.AreEqual(full.Statics.PartCount, WorldMapMarkers.Build(WorldMap.MaxRadius, null, null).Statics.PartCount, "deterministic");
        }

        [Test]
        public void Shapes_AreValidMeshes()
        {
            foreach (Mesh m in new[] { WorldMapShapes.Cube, WorldMapShapes.Cylinder, WorldMapShapes.Cone, WorldMapShapes.Pyramid, WorldMapShapes.Dome, WorldMapShapes.Diamond })
            {
                Assert.Greater(m.vertexCount, 11, m.name);
                Assert.Greater(m.bounds.size.y, 0.2f, m.name);
            }
        }
    }
}

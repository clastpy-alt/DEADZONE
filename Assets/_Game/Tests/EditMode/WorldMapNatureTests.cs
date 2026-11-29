using System.Collections.Generic;
using System.Linq;
using Deadzone.EditorTools;
using Deadzone.Visuals;
using Deadzone.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>GFX-005 nature layer: placement rules, separation from map logic, merged-mesh maths and the licensed-asset gate.</summary>
    public sealed class WorldMapNatureTests
    {
        private const int Radius = 9;

        [Test]
        public void Placement_IsDeterministic()
        {
            var a = WorldMapNature.Place(Radius, 40, 60, 1f, 4);
            var b = WorldMapNature.Place(Radius, 40, 60, 1f, 4);
            Assert.Greater(a.Count, 0);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].cell, b[i].cell);
                Assert.AreEqual(a[i].position, b[i].position);
                Assert.AreEqual(a[i].kind, b[i].kind);
            }
        }

        [Test]
        public void Props_StayOnExploredOpenLand_NeverNextToANodeOrTheBase()
        {
            foreach (WorldMapNature.Prop p in WorldMapNature.Place(WorldMap.Size, 400, 400, 1f, 4))
            {
                int x = p.cell % WorldMap.Size, y = p.cell / WorldMap.Size;
                Assert.IsTrue(WorldMap.InBounds(x, y));
                Assert.IsFalse(WorldMapMarkers.NodeNear(x, y), $"prop on a node or next to one at {x},{y}");
                Assert.GreaterOrEqual(WorldMap.Distance(x, y), 2, "keeps the base surroundings clear");
                Assert.AreEqual(x, Mathf.FloorToInt(p.position.x), "prop stays inside its own cell (x)");
                Assert.AreEqual(y, Mathf.FloorToInt(p.position.z), "prop stays inside its own cell (y)");
                Assert.AreEqual(WorldMapTerrain.HeightAt(p.position.x, p.position.z), p.position.y, 1e-4f, "stands on the terrain");
            }
            foreach (WorldMapNature.Prop p in WorldMapNature.Place(Radius, 400, 400, 1f, 4))
                Assert.IsTrue(WorldMap.IsVisible(p.cell % WorldMap.Size, p.cell / WorldMap.Size, Radius), "only explored cells get props");
        }

        [Test]
        public void OnePropPerCell_AndCapsHold()
        {
            var props = WorldMapNature.Place(WorldMap.Size, 7, 9, 1f, 4);
            Assert.AreEqual(props.Count, props.Select(p => p.cell).Distinct().Count());
            Assert.LessOrEqual(props.Count(p => p.kind == WorldMapNature.Kind.Tree), 7);
            Assert.LessOrEqual(props.Count(p => p.kind == WorldMapNature.Kind.Rock), 9);
            Assert.IsTrue(props.Where(p => p.kind == WorldMapNature.Kind.Rock).All(p => p.variant >= 0 && p.variant < 4));
        }

        [Test]
        public void LowProfile_PlacesFewerPropsThanHigh()
        {
            int low = WorldMapNature.Place(WorldMap.Size, 40, 60, WorldMapNature.DensityFor(GraphicsQuality.Low), 4).Count;
            int high = WorldMapNature.Place(WorldMap.Size, 40, 60, WorldMapNature.DensityFor(GraphicsQuality.High), 4).Count;
            Assert.Less(low, high);
            Assert.Less(WorldMapNature.DensityFor(GraphicsQuality.Low), WorldMapNature.DensityFor(GraphicsQuality.Medium));
        }

        [Test]
        public void Mountains_StandOutsideThePlayableMap()
        {
            foreach (WorldMapNature.Backdrop b in WorldMapNature.Mountains())
                Assert.IsTrue(b.position.x > WorldMap.Size || b.position.z > WorldMap.Size, $"mountain at {b.position} is outside the map");
        }

        [Test]
        public void NatureCells_ReplaceThePrimitiveScenery_NodesAndPicksAreUnchanged()
        {
            var props = WorldMapNature.Place(Radius, 40, 60, 1f, 4);
            WorldMapMarkers plain = WorldMapMarkers.Build(Radius, null, null);
            WorldMapMarkers withNature = WorldMapMarkers.Build(Radius, null, null, WorldMapNature.Cells(props));
            Assert.Less(withNature.Statics.PartCount, plain.Statics.PartCount, "primitive trees/rocks step aside on nature cells");
            Assert.AreEqual(plain.VisibleNodes, withNature.VisibleNodes);
            Assert.AreEqual(plain.Picks.Count, withNature.Picks.Count);
            for (int i = 0; i < plain.Picks.Count; i++)
            {
                Assert.AreEqual(plain.Picks[i].nodeId, withNature.Picks[i].nodeId);
                Assert.AreEqual(plain.Picks[i].position, withNature.Picks[i].position, "tap targets do not move");
            }
            Assert.AreEqual(plain.BasePosition, withNature.BasePosition);
        }

        private static Mesh Box(int subMeshes)
        {
            var mesh = new Mesh();
            var v = new List<Vector3>();
            var tris = new List<int>[subMeshes];
            for (int s = 0; s < subMeshes; s++)
            {
                tris[s] = new List<int>();
                int o = v.Count;
                v.AddRange(new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(0, 3, 0), new Vector3(0, 0, 1) });
                tris[s].AddRange(new[] { o, o + 2, o + 1, o + 1, o + 2, o + 3, o + 3, o + 2, o });
            }
            mesh.SetVertices(v);
            mesh.subMeshCount = subMeshes;
            for (int s = 0; s < subMeshes; s++) mesh.SetTriangles(tris[s], s);
            mesh.RecalculateBounds();
            return mesh;
        }

        [Test]
        public void Layer_MergesOneMeshPerMaterial_WithExactTriangles_OnTheGround()
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var set = ScriptableObject.CreateInstance<WorldMapNatureSet>();
            set.rocks = new[] { Box(1), Box(1) };
            set.rockMaterial = material;
            set.tree = Box(2);
            set.treeMaterials = new[] { material, material };
            set.mountain = Box(1);
            set.mountainMaterial = material;
            try
            {
                var props = WorldMapNature.Place(Radius, 10, 10, 1f, 2);
                int rocks = props.Count(p => p.kind == WorldMapNature.Kind.Rock), trees = props.Count(p => p.kind == WorldMapNature.Kind.Tree);
                Assert.Greater(rocks, 0); Assert.Greater(trees, 0);
                List<WorldMapNatureLayer.Part> parts = WorldMapNatureLayer.Build(set, props, true);
                Assert.AreEqual(new[] { "Nature_Rocks", "Nature_Tree0", "Nature_Tree1", "Nature_Mountains" }, parts.Select(p => p.name).ToArray());
                Assert.AreEqual(rocks * 3, parts[0].triangles);
                Assert.AreEqual(trees * 3, parts[1].triangles);
                Assert.AreEqual(WorldMapNature.Mountains().Length * 3, parts[3].triangles);

                float lowestGround = props.Where(p => p.kind == WorldMapNature.Kind.Rock).Min(p => p.position.y);
                Assert.GreaterOrEqual(parts[0].mesh.bounds.min.y, lowestGround - 1e-3f, "rocks are not sunk below the terrain");
                Assert.AreEqual(0, WorldMapNatureLayer.Build(set, props, false).Count(p => p.name == "Nature_Mountains"), "LOW: no mountains");
                foreach (var p in parts) Object.DestroyImmediate(p.mesh);
            }
            finally
            {
                Object.DestroyImmediate(set);
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void MissingSet_BuildsNothing()
        {
            Assert.AreEqual(0, WorldMapNatureLayer.Build(null, WorldMapNature.Place(Radius, 5, 5, 1f, 1), true).Count);
            var empty = ScriptableObject.CreateInstance<WorldMapNatureSet>();
            Assert.IsFalse(empty.IsUsable);
            Assert.AreEqual(0, WorldMapNatureLayer.Build(empty, WorldMapNature.Place(Radius, 5, 5, 1f, 1), true).Count);
            Object.DestroyImmediate(empty);
        }

        // ---- licensed asset gate (Mountain Terrain pack is git-ignored: Ignored on a clean clone, never Passed)

        private static WorldMapNatureSet InstalledSetOrIgnore()
        {
            var set = AssetDatabase.LoadAssetAtPath<WorldMapNatureSet>(WorldMapNatureTools.SetPath);
            if (set == null) Assert.Ignore("Mountain Terrain nature set not installed (git-ignored): Tools > DEADZONE > Fab > Build World Map Nature Set.");
            return set;
        }

        [Test]
        public void InstalledSet_MeshesAreReadable_MaterialsAreUrp_TreeIsMapScale()
        {
            WorldMapNatureSet set = InstalledSetOrIgnore();
            Assert.IsTrue(set.IsUsable);
            foreach (Mesh m in set.ValidRocks().Append(set.tree).Append(set.mountain).Where(m => m != null))
                Assert.IsTrue(m.isReadable, m.name + " must be Read/Write (merged at runtime)");
            Assert.IsNotNull(set.tree);
            Assert.LessOrEqual(WorldMapNatureTools.Tris(set.tree), 2000, "map tree is the decimated copy, not the 7.6k original");
            Assert.AreEqual(set.tree.subMeshCount, set.treeMaterials.Length);
            foreach (Material mat in set.treeMaterials.Append(set.rockMaterial).Append(set.mountainMaterial).Where(m => m != null))
                StringAssert.StartsWith("Universal Render Pipeline/", mat.shader.name, mat.name + " would render pink");
        }

        [Test]
        public void InstalledSet_MeshDataIsUpright()
        {
            // The layer merges raw mesh data (no model root rotation), so "up" must already be +Y inside the mesh.
            WorldMapNatureSet set = InstalledSetOrIgnore();
            Vector3 t = set.tree.bounds.size;
            Assert.Greater(t.y, Mathf.Max(t.x, t.z), "tree mesh is upright (tallest along Y), not lying down");
            int leafSub = System.Array.FindIndex(set.treeMaterials, m => m != null && m.name.ToLowerInvariant().Contains("lea"));
            if (leafSub >= 0 && set.tree.subMeshCount > 1)
            {
                Vector3[] tv = set.tree.vertices;
                float Mean(int sub) => set.tree.GetTriangles(sub).Select(i => tv[i].y).Average();
                Assert.Greater(Mean(leafSub), Mean(leafSub == 0 ? 1 : 0), "tree crown (leaves) is above the trunk, not upside down");
            }
            if (set.mountain != null)
            {
                Vector3 m = set.mountain.bounds.size;
                Assert.Less(m.y, Mathf.Min(m.x, m.z), "mountain tile is a wide patch with Y as height, not standing on its side");
                // Peaks up: the patch border lies at ground level (bottom of the bounds), not at the top.
                Bounds b = set.mountain.bounds;
                Vector3[] v = set.mountain.vertices;
                float edge = 0.03f, sum = 0f; int n = 0;
                foreach (Vector3 p in v)
                {
                    bool border = Mathf.Abs(p.x - b.min.x) < b.size.x * edge || Mathf.Abs(p.x - b.max.x) < b.size.x * edge
                               || Mathf.Abs(p.z - b.min.z) < b.size.z * edge || Mathf.Abs(p.z - b.max.z) < b.size.z * edge;
                    if (border) { sum += p.y; n++; }
                }
                Assert.Greater(n, 0);
                Assert.Less(sum / n, b.center.y, "mountain tile is upside down (its border sits above the middle)");
            }
        }

        [Test]
        public void InstalledSet_WorstCaseTriangleBudget()
        {
            WorldMapNatureSet set = InstalledSetOrIgnore();
            int rockMax = set.ValidRocks().Max(WorldMapNatureTools.Tris);
            int worst = set.maxTrees * WorldMapNatureTools.Tris(set.tree) + set.maxRocks * rockMax
                        + (set.mountain != null ? WorldMapNature.Mountains().Length * WorldMapNatureTools.Tris(set.mountain) : 0);
            TestContext.WriteLine($"worst-case nature triangles (HIGH): {worst}");
            Assert.LessOrEqual(worst, 150000, "whole-map nature layer stays inside a mobile-friendly triangle budget");
        }
    }
}

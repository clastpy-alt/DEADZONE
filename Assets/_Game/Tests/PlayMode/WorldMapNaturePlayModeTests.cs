using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.UI;
using Deadzone.Visuals;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>GFX-005 on the real map tab: the nature layer appears, map logic and taps stay identical, the budget holds.</summary>
    public sealed class WorldMapNaturePlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private string saveDirectory;
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private int errorLogs;

        private void CountErrors(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errorLogs++;
        }

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-nature-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
            Application.logMessageReceived += CountErrors;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= CountErrors;
            WorldMapNatureSet.ClearOverrideForTests();
            var panel = UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>();
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            foreach (UnityEngine.Object o in created) if (o != null) UnityEngine.Object.Destroy(o);
            created.Clear();
            GraphicsSettingsService.ResetForTests();
            GraphicsSettingsService.Load();
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static IEnumerator OpenMap()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            MilitaryPanel.Open(MilitaryPanel.Tab.Map);
            for (int i = 0; i < 4; i++) yield return null;
        }

        private static void CloseMap()
        {
            var panel = UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>();
            if (panel != null) UnityEngine.Object.DestroyImmediate(panel.gameObject);
        }

        private Mesh Spike(int subMeshes)
        {
            var mesh = new Mesh();
            var v = new List<Vector3>();
            mesh.subMeshCount = subMeshes;
            var tris = new List<int>[subMeshes];
            for (int s = 0; s < subMeshes; s++)
            {
                int o = v.Count;
                v.AddRange(new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(0, 3, 0), new Vector3(0, 0, 1) });
                tris[s] = new List<int> { o, o + 2, o + 1, o + 1, o + 2, o + 3, o + 3, o + 2, o };
            }
            mesh.SetVertices(v);
            for (int s = 0; s < subMeshes; s++) mesh.SetTriangles(tris[s], s);
            mesh.RecalculateBounds();
            created.Add(mesh);
            return mesh;
        }

        private WorldMapNatureSet PrimitiveSet()
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            created.Add(material);
            var set = ScriptableObject.CreateInstance<WorldMapNatureSet>();
            created.Add(set);
            set.rocks = new[] { Spike(1) };
            set.rockMaterial = material;
            set.tree = Spike(2);
            set.useTrees = true;
            set.treeMaterials = new[] { material, material };
            set.mountain = Spike(1);
            set.mountainMaterial = material;
            return set;
        }

        private static List<MapPick> Snapshot(WorldMapView view) => view.Picks.ToList();

        [UnityTest]
        public IEnumerator NatureLayer_Appears_AndMapLogicAndTapTargetsAreUnchanged()
        {
            WorldMapNatureSet.OverrideForTests(null);
            yield return OpenMap();
            WorldMapView plain = UnityEngine.Object.FindAnyObjectByType<WorldMapView>();
            Assert.IsNotNull(plain);
            List<MapPick> before = Snapshot(plain);
            int renderersBefore = plain.DrawnRenderers;
            Assert.AreEqual(0, plain.NatureProps, "no set installed: the map is unchanged");
            int radius = Game.Marches.ExploredRadius;
            CloseMap();
            yield return null;

            GraphicsSettingsService.Set(GraphicsQuality.High, false);
            WorldMapNatureSet.OverrideForTests(PrimitiveSet());
            MilitaryPanel.Open(MilitaryPanel.Tab.Map);
            for (int i = 0; i < 4; i++) yield return null;
            WorldMapView view = UnityEngine.Object.FindAnyObjectByType<WorldMapView>();
            Assert.Greater(view.NatureProps, 0, "rocks/trees placed on explored land");
            Assert.Greater(view.NatureTriangles, 0);
            Assert.AreEqual(Game.Marches.ExploredRadius, radius, "exploration state untouched");
            List<MapPick> after = Snapshot(view);
            Assert.AreEqual(before.Count, after.Count, "same tappable locations");
            for (int i = 0; i < before.Count; i++)
            {
                Assert.AreEqual(before[i].nodeId, after[i].nodeId);
                Assert.AreEqual(before[i].position, after[i].position, "tap targets did not move");
            }
            Assert.LessOrEqual(view.DrawnRenderers - renderersBefore, 4, "nature costs at most 4 renderers (rocks, 2 tree parts, mountains)");
            Assert.Less(view.DrawnRenderers, 80, "still inside the mobile renderer budget");

            Transform markers = view.MapCamera.transform.parent.Find("Markers");
            Assert.IsNotNull(markers);
            Assert.AreEqual(0, markers.GetComponentsInChildren<Collider>(true).Length, "nature never blocks taps or marches");
            Assert.AreEqual(0, errorLogs);
        }

        [UnityTest]
        public IEnumerator LowProfile_UsesTheLowDensity_AndNoMountains()
        {
            GraphicsSettingsService.Set(GraphicsQuality.Low, false);
            WorldMapNatureSet set = PrimitiveSet();
            WorldMapNatureSet.OverrideForTests(set);
            yield return OpenMap();
            WorldMapView view = UnityEngine.Object.FindAnyObjectByType<WorldMapView>();
            int expected = WorldMapNature.Place(Game.Marches.ExploredRadius, set.TreeCap, set.maxRocks,
                                                WorldMapNature.DensityFor(GraphicsQuality.Low), set.RockVariants).Count;
            Assert.AreEqual(expected, view.NatureProps);
            Transform markers = view.MapCamera.transform.parent.Find("Markers");
            Assert.IsNull(markers.Find("Nature_Mountains"), "LOW keeps the mountain backdrop off");
        }

        private static Texture2D Read(RenderTexture rt)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            t.Apply();
            RenderTexture.active = previous;
            return t;
        }

        private static void Save(Texture2D t, string name)
        {
            string folder = Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "graphics_overhaul_v20");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name), t.EncodeToPNG());
        }

        [UnityTest]
        public IEnumerator InstalledPack_RendersBeforeAfterFrames()
        {
            if (Resources.Load<WorldMapNatureSet>(WorldMapNatureSet.ResourcePath) == null)
                Assert.Ignore("Mountain Terrain nature set not installed (git-ignored).");
            GraphicsSettingsService.Set(GraphicsQuality.High, false);
            var shots = new List<string>();
            foreach (bool withNature in new[] { false, true })
            {
                if (withNature) WorldMapNatureSet.ClearOverrideForTests(); else WorldMapNatureSet.OverrideForTests(null);
                CloseMap();
                if (!withNature) yield return OpenMap();
                else { MilitaryPanel.Open(MilitaryPanel.Tab.Map); for (int i = 0; i < 4; i++) yield return null; }
                WorldMapView view = UnityEngine.Object.FindAnyObjectByType<WorldMapView>();
                for (int i = 0; i < 30; i++) yield return null;   // camera settles on the home zoom
                string suffix = withNature ? "after" : "before";
                Texture2D frame = Read((RenderTexture)view.MapCamera.targetTexture);
                Save(frame, $"06_world_map_{suffix}.png");
                UnityEngine.Object.Destroy(frame);
                if (withNature)
                {
                    view.ToggleBaseOverview();                         // zoom out to the maximum: mountain backdrop in view
                    for (int i = 0; i < 60; i++) yield return null;
                    Texture2D far = Read((RenderTexture)view.MapCamera.targetTexture);
                    Save(far, "07_world_map_far_after.png");
                    UnityEngine.Object.Destroy(far);
                    Debug.Log($"[GFX-005] nature props {view.NatureProps}, triangles {view.NatureTriangles}, renderers {view.DrawnRenderers}");
                    Assert.Greater(view.NatureProps, 0);
                    Assert.LessOrEqual(view.NatureTriangles, 150000);
                }
                shots.Add(suffix);
            }
            Assert.AreEqual(2, shots.Count);
            Assert.AreEqual(0, errorLogs);
        }
    }
}

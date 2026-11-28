using System;
using System.Collections;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.UI;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>World map 3D upgrade: the map tab renders a live 3D view, taps pick locations, and redraws keep the same view.</summary>
    public sealed class WorldMapViewPlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private string saveDirectory;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-worldmap-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
        }

        [TearDown]
        public void TearDown()
        {
            var panel = UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>();
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);   // fresh panel and map view for every test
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

        private static float Variance(RenderTexture texture, out Texture2D readable)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = texture;
            readable = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            readable.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            readable.Apply();
            RenderTexture.active = previous;
            Color32[] pixels = readable.GetPixels32();
            double mean = 0, sq = 0;
            foreach (Color32 p in pixels) { double l = (p.r + p.g + p.b) / 765.0; mean += l; sq += l * l; }
            mean /= pixels.Length;
            return (float)(sq / pixels.Length - mean * mean);
        }

        private static void SaveShot(Texture2D shot, string name)
        {
            string folder = Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "worldmap3d");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name), shot.EncodeToPNG());
            UnityEngine.Object.Destroy(shot);
        }

        [UnityTest]
        public IEnumerator MapTab_RendersA3DViewWithRevealedLocations()
        {
            yield return OpenMap();
            var view = UnityEngine.Object.FindAnyObjectByType<WorldMapView>();
            Assert.IsNotNull(view, "3D world map view exists");
            Assert.IsTrue(view.MapCamera.enabled, "map camera renders while the tab is open");
            Assert.Greater(view.VisibleMarkers, 1, "base and at least one revealed location");
            Assert.Less(view.DrawnRenderers, 80, "mobile-friendly renderer count at the start radius");
            Debug.Log($"[WorldMap] base paint {WorldMapTerrain.LastBasePaintMilliseconds} ms, fog paint {WorldMapTerrain.LastFogPaintMilliseconds} ms (editor, desktop), renderers {view.DrawnRenderers}");
            Assert.Less(WorldMapTerrain.LastBasePaintMilliseconds, 4000);

            float variance = Variance(view.MapCamera.targetTexture, out Texture2D shot);
            Assert.Greater(variance, 0.001f, "the map is not a flat colour");
            SaveShot(shot, "start_radius.png");
        }

        [UnityTest]
        public IEnumerator TappingALocation_PicksIt_AndRedrawKeepsTheSameView()
        {
            yield return OpenMap();
            var view = UnityEngine.Object.FindAnyObjectByType<WorldMapView>();
            Assert.IsNotNull(view);

            WorldNode target = null;
            foreach (WorldNode node in WorldMap.Nodes)
                if (node.kind != WorldNodeKind.PlayerBase && WorldMap.IsVisible(node.x, node.y, Game.Marches.ExploredRadius)) { target = node; break; }
            Assert.IsNotNull(target, "a revealed location exists");

            view.FocusOn(target.id);
            for (int i = 0; i < 40; i++) yield return null;
            Assert.IsTrue(view.TryGetViewportPoint(target.id, out Vector2 vp), "node projects into the view");
            Assert.IsTrue(view.TryPick(vp, out string picked));
            Assert.AreEqual(target.id, picked, "tap on the marker picks that location");

            view.Sync(Game.Marches.ExploredRadius, target.id, n => false, n => false);
            Assert.AreEqual(target.id, view.SelectedId);
            yield return null;
            Assert.AreSame(view, UnityEngine.Object.FindAnyObjectByType<WorldMapView>());
        }

        [UnityTest]
        public IEnumerator FullyExploredMap_StaysWithinRendererBudget_AndWritesScreenshot()
        {
            yield return OpenMap();
            Game.Player.world.exploredRadius = WorldMap.MaxRadius;
            MilitaryPanel.Open(MilitaryPanel.Tab.Map);
            var view = UnityEngine.Object.FindAnyObjectByType<WorldMapView>();
            view.CenterOnBase();
            for (int i = 0; i < 6; i++) yield return null;
            view.ZoomBy(1.6f);
            for (int i = 0; i < 40; i++) yield return null;

            Assert.Greater(view.VisibleMarkers, 20);
            Assert.Less(view.DrawnRenderers, 70, "merged scenery keeps the whole map to a few dozen renderers");
            float variance = Variance(view.MapCamera.targetTexture, out Texture2D shot);
            Assert.Greater(variance, 0.001f);
            SaveShot(shot, "full_radius.png");
        }

        /// <summary>Renders the whole military panel (UI + map) into a 1080x1920 texture for visual review (a screenshot substitute that works headless).</summary>
        [UnityTest]
        public IEnumerator PanelLayout_WritesAFullPortraitScreenshot()
        {
            yield return OpenMap();
            var panel = UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>();
            WorldNode pick = null;
            foreach (WorldNode node in WorldMap.Nodes)
                if (node.kind == WorldNodeKind.ZombieHorde && WorldMap.IsVisible(node.x, node.y, Game.Marches.ExploredRadius)) { pick = node; break; }
            if (pick == null)
                foreach (WorldNode node in WorldMap.Nodes)
                    if (node.kind != WorldNodeKind.PlayerBase && WorldMap.IsVisible(node.x, node.y, Game.Marches.ExploredRadius)) { pick = node; break; }
            typeof(MilitaryPanel).GetField("selectedNodeId", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(panel, pick.id);
            MilitaryPanel.Open(MilitaryPanel.Tab.Map);
            UnityEngine.Object.FindAnyObjectByType<WorldMapView>().FocusOn(pick.id);
            for (int i = 0; i < 30; i++) yield return null;
            var canvas = panel.GetComponent<Canvas>();
            var cameraObject = new GameObject("PanelShotCamera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.cullingMask = 1 << canvas.gameObject.layer;
            var target = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            for (int i = 0; i < 8; i++) yield return null;

            Variance(target, out Texture2D shot);
            SaveShot(shot, "panel_portrait.png");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            UnityEngine.Object.Destroy(cameraObject);
            target.Release();
        }
    }
}

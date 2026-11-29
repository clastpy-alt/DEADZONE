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
    /// <summary>DZ-005 on the real map tab: zooming in on a horde swaps its primitives for pooled walkers and back, map logic unchanged.</summary>
    public sealed class WorldMapZombieCrowdPlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private string saveDirectory;
        private GameObject template;
        private WorldMapZombieSet set;
        private int errorLogs;

        private void CountErrors(string m, string s, LogType t)
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) errorLogs++;
        }

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-crowd-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
            template = GameObject.CreatePrimitive(PrimitiveType.Capsule);   // has a collider: the crowd must strip it
            template.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(template);
            set = ScriptableObject.CreateInstance<WorldMapZombieSet>();
            set.walker = template;
            WorldMapZombieSet.OverrideForTests(set);
            Application.logMessageReceived += CountErrors;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= CountErrors;
            WorldMapZombieSet.ClearOverrideForTests();
            var panel = UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>();
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            UnityEngine.Object.Destroy(template);
            UnityEngine.Object.Destroy(set);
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

        private static WorldNode VisibleHorde() => WorldMap.Nodes.First(n =>
            n.kind == WorldNodeKind.ZombieHorde && WorldMap.IsVisible(n.x, n.y, Game.Marches.ExploredRadius));

        private static IEnumerator ZoomTo(WorldMapView view, WorldNode node, bool closeUp)
        {
            view.Sync(Game.Marches.ExploredRadius, closeUp ? node.id : null, n => false, n => false);
            if (closeUp) view.FocusOn(node.id, true); else view.ToggleBaseOverview();
            for (int i = 0; i < 90; i++) yield return null;   // camera eases in/out
        }

        [UnityTest]
        public IEnumerator ZoomingInOnAHorde_ShowsPooledWalkers_ZoomingOutRestoresThePrimitives()
        {
            GraphicsSettingsService.Set(GraphicsQuality.High, false);
            yield return OpenMap();
            WorldMapView view = UnityEngine.Object.FindAnyObjectByType<WorldMapView>();
            WorldNode horde = VisibleHorde();
            int primitivesBefore = view.PrimitiveHordeZombies;
            List<MapPick> picksBefore = view.Picks.ToList();

            yield return ZoomTo(view, horde, true);
            Assert.LessOrEqual(view.Zoom, WorldMapView.CrowdZoom, "camera reached the close-up zoom");
            Assert.AreEqual(horde.id, view.CrowdNodeId);
            int expected = Mathf.Min(WorldMapMarkers.CrowdSize(horde), WorldMapZombieCrowd.CapFor(GraphicsQuality.High));
            Assert.AreEqual(expected, view.CrowdWalkers, "the horde's zombies are real walkers now");
            Assert.AreEqual(primitivesBefore - WorldMapMarkers.CrowdSize(horde), view.PrimitiveHordeZombies, "no double crowd at that horde");
            CollectionAssert.AreEqual(picksBefore.Select(p => p.position).ToList(), view.Picks.Select(p => p.position).ToList(), "tap targets unchanged");
            Transform crowdRoot = view.MapCamera.transform.parent.Find("ZombieCrowd");
            Assert.IsNotNull(crowdRoot);
            yield return null;
            Assert.AreEqual(0, crowdRoot.GetComponentsInChildren<Collider>(true).Length, "walkers never block taps or marches");
            int pooled = view.CrowdPool;

            yield return ZoomTo(view, horde, false);
            Assert.AreEqual(0, view.CrowdWalkers, "zoomed out: walkers hidden");
            Assert.AreEqual(primitivesBefore, view.PrimitiveHordeZombies, "primitives are back");

            yield return ZoomTo(view, horde, true);
            Assert.AreEqual(expected, view.CrowdWalkers);
            Assert.AreEqual(pooled, view.CrowdPool, "instances are reused, not created again");
            Assert.AreEqual(0, errorLogs);
        }

        [UnityTest]
        public IEnumerator LowProfile_CapsTheWalkers()
        {
            GraphicsSettingsService.Set(GraphicsQuality.Low, false);
            yield return OpenMap();
            WorldMapView view = UnityEngine.Object.FindAnyObjectByType<WorldMapView>();
            WorldNode horde = VisibleHorde();
            yield return ZoomTo(view, horde, true);
            Assert.AreEqual(Mathf.Min(WorldMapMarkers.CrowdSize(horde), WorldMapZombieCrowd.CapFor(GraphicsQuality.Low)), view.CrowdWalkers);
            Assert.LessOrEqual(view.CrowdWalkers, 3);
        }

        [UnityTest]
        public IEnumerator WithoutTheLicensedWalker_TheMapStaysAsBefore()
        {
            WorldMapZombieSet.OverrideForTests(null);
            yield return OpenMap();
            WorldMapView view = UnityEngine.Object.FindAnyObjectByType<WorldMapView>();
            int before = view.PrimitiveHordeZombies;
            yield return ZoomTo(view, VisibleHorde(), true);
            Assert.AreEqual(0, view.CrowdWalkers);
            Assert.AreEqual(before, view.PrimitiveHordeZombies);
            Assert.AreEqual(0, errorLogs);
        }

        [UnityTest]
        public IEnumerator InstalledWalker_CloseUpFrame()
        {
            var real = Resources.Load<WorldMapZombieSet>(WorldMapZombieSet.ResourcePath);
            if (real == null || real.walker == null) Assert.Ignore("Zombie_Walker (git-ignored) not installed.");
            WorldMapZombieSet.ClearOverrideForTests();
            GraphicsSettingsService.Set(GraphicsQuality.High, false);
            yield return OpenMap();
            WorldMapView view = UnityEngine.Object.FindAnyObjectByType<WorldMapView>();
            WorldNode horde = VisibleHorde();
            yield return ZoomTo(view, horde, true);
            for (int i = 0; i < 30; i++) yield return null;
            Assert.Greater(view.CrowdWalkers, 0);
            var rt = (RenderTexture)view.MapCamera.targetTexture;
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;
            var frame = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            frame.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            frame.Apply();
            RenderTexture.active = previous;
            string folder = Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "graphics_overhaul_v20");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, "08_zombie_walker_closeup.png"), frame.EncodeToPNG());
            UnityEngine.Object.Destroy(frame);
            Debug.Log($"[DZ-005] walkers {view.CrowdWalkers} at {horde.id}, zoom {view.Zoom:0.0}");
            Assert.AreEqual(0, errorLogs);
        }
    }
}

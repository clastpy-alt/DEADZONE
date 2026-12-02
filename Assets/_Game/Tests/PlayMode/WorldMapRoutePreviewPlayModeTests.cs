using System;
using System.Collections;
using System.IO;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.UI;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>
    /// 05.07 route preview: selecting a target on the world map shows the route from the base BEFORE any army is sent. The preview follows the
    /// selection, disappears when the selection is cleared, never dispatches or spends anything, and does not disturb active march lines.
    /// </summary>
    public sealed class WorldMapRoutePreviewPlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-route-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
        }

        [TearDown]
        public void TearDown()
        {
            var panel = UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>();
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static IEnumerator OpenWorld(Action<WorldMapScreen> ready)
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            Game.Troops.AddTroops("recruit_t1", 30);
            Assert.AreEqual(SquadResult.Success, Game.Squad.SetTroops("recruit_t1", 10, CombatRow.Front));
            MilitaryPanel.Open(MilitaryPanel.Tab.Map);
            for (int i = 0; i < 4; i++) yield return null;
            var screen = UnityEngine.Object.FindAnyObjectByType<WorldMapScreen>();
            Assert.IsNotNull(screen, "the world tab opens the full-screen map");
            ready(screen);
        }

        private static WorldNode[] GatherTargets() =>
            WorldMap.Nodes.Where(n => n.IsGatherable && WorldMap.IsVisible(n.x, n.y, Game.Marches.ExploredRadius))
                .OrderBy(n => WorldMap.Distance(n.x, n.y)).ToArray();

        private static string Snapshot() =>
            string.Join(",", Enum.GetValues(typeof(ResourceType)).Cast<ResourceType>().Select(t => t + "=" + Game.Wallet.Get(t)))
            + "|troops=" + Game.Troops.GetCount("recruit_t1") + "|marches=" + Game.Marches.Marches.Count;

        [UnityTest]
        public IEnumerator HudChip_ShowsCurrentCoordinatesAndRegion()
        {
            WorldMapScreen screen = null;
            yield return OpenWorld(s => screen = s);
            yield return null;
            Assert.IsNotEmpty(screen.PositionChipText, "the persistent position chip is visible");
            StringAssert.Contains(":", screen.PositionChipText, "it shows map coordinates");
            string region = Loc.T(WorldRegions.KeyOf(Deadzone.World.WorldBiome.SurvivorOutskirts));
            StringAssert.Contains(region, screen.PositionChipText, "the 32×32 home map is named Survivor Outskirts, not a large-world sector");
            Assert.IsTrue(screen.HasMiniMap, "the regional minimap is present");
            Assert.AreEqual(WorldMiniMap.Size, screen.MiniMapTexture.width);
            Assert.AreEqual(WorldMiniMap.Size, screen.MiniMapTexture.height);
            Assert.IsNotEmpty(screen.OperationsText, "shield/scout/base status is connected to the running game");
            Assert.IsNotNull(Game.Shield, "the shield service is part of the running game");
            Assert.IsNotNull(Game.Scouts, "the scout service is part of the running game");
            Assert.IsNotNull(Game.Relocation, "the relocation service is part of the running game");
        }

        [UnityTest]
        public IEnumerator NothingSelected_NoPreview()
        {
            WorldMapScreen screen = null;
            yield return OpenWorld(s => screen = s);
            Assert.IsNull(screen.View.RoutePreviewNodeId);
            Assert.AreEqual(0, screen.View.RoutePreviewDots);
        }

        [UnityTest]
        public IEnumerator SelectingATarget_ShowsTheRoute_WithoutSendingOrSpending()
        {
            WorldMapScreen screen = null;
            yield return OpenWorld(s => screen = s);
            WorldNode[] all = GatherTargets();
            WorldNode target = all.FirstOrDefault(n => WorldMap.Distance(n.x, n.y) >= 4) ?? all[all.Length - 1];   // a visible route, not a neighbour
            string before = Snapshot();

            screen.Select(target.id, false);
            yield return null;

            Assert.AreEqual(target.id, screen.View.RoutePreviewNodeId, "the preview points at the selected location");
            Assert.Greater(screen.View.RoutePreviewDots, 0, "a dotted route is drawn");
            Assert.AreEqual(before, Snapshot(), "previewing a route sends no army and spends nothing");
            Assert.AreEqual(0, screen.View.ActiveMarchLines);

            for (int i = 0; i < 10; i++) yield return null;
            RenderTexture texture = screen.View.MapCamera.targetTexture;
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = texture;
            var shot = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            shot.Apply();
            RenderTexture.active = previous;
            string folder = Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "worldmap3d");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, "route_preview.png"), shot.EncodeToPNG());
            UnityEngine.Object.Destroy(shot);
        }

        [UnityTest]
        public IEnumerator ChangingTheTarget_MovesThePreview_AndClearingRemovesIt()
        {
            WorldMapScreen screen = null;
            yield return OpenWorld(s => screen = s);
            WorldNode[] targets = GatherTargets();
            Assert.GreaterOrEqual(targets.Length, 2);
            WorldNode near = targets[0], far = targets[targets.Length - 1];
            Assert.AreNotEqual(WorldMap.Distance(near.x, near.y), WorldMap.Distance(far.x, far.y), "two targets at different distances");

            screen.Select(near.id, false);
            int nearDots = screen.View.RoutePreviewDots;
            screen.Select(far.id, false);
            Assert.AreEqual(far.id, screen.View.RoutePreviewNodeId, "the preview follows the new target");
            Assert.Greater(screen.View.RoutePreviewDots, nearDots, "a farther target has a longer route");

            screen.Select(null, false);
            Assert.IsNull(screen.View.RoutePreviewNodeId, "the preview is gone when the selection is cleared");
            Assert.AreEqual(0, screen.View.RoutePreviewDots);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SendingTheArmy_HandsOverToTheActiveMarchLine_AndAnotherPreviewCoexists()
        {
            WorldMapScreen screen = null;
            yield return OpenWorld(s => screen = s);
            WorldNode[] targets = GatherTargets();
            WorldNode first = targets[0], second = targets[1];

            screen.Select(first.id, false);
            Assert.AreEqual(first.id, screen.View.RoutePreviewNodeId);
            var army = new System.Collections.Generic.List<Deadzone.Troops.TroopStackData> { new Deadzone.Troops.TroopStackData { troopId = "recruit_t1", count = 10 } };
            Assert.AreEqual(MarchBlockReason.None, Game.Marches.Dispatch(first.id, army, out _));   // the explicit action: only now an army leaves
            Assert.AreEqual(1, Game.Marches.Marches.Count);
            screen.Select(first.id, false);                   // refresh the same selection
            for (int i = 0; i < 5; i++) yield return null;
            Assert.IsNull(screen.View.RoutePreviewNodeId, "the active march line takes over from the preview");
            Assert.AreEqual(1, screen.View.ActiveMarchLines, "the active march line is drawn");

            string before = Snapshot();
            screen.Select(second.id, false);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(second.id, screen.View.RoutePreviewNodeId, "another target can still be previewed");
            Assert.AreEqual(1, screen.View.ActiveMarchLines, "the first army's line keeps running");
            Assert.AreEqual(before, Snapshot(), "previewing the second route changes nothing");
        }
    }
}

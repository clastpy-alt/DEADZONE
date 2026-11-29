using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>
    /// 06.7 localization layout: military tabs, inventory, construction queue, Headquarters upgrade + level table,
    /// and hero detail (Marcus + Raven) in Turkish and English at 1080x1920 — no clipped or overflowing text.
    /// Report: Logs/loc_layout_report.txt.
    /// </summary>
    public sealed class LocalizationLayoutPlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private string saveDirectory;
        private Camera camera;
        private RenderTexture target;
        private Language startLanguage;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-loc-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
            startLanguage = Loc.Current;
        }

        [TearDown]
        public void TearDown()
        {
            HeroPreviewScreen.Close();
            BuildingUpgradePanel.CloseCurrent(false);
            Loc.SetLanguage(startLanguage);
            var panel = UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>();
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            if (camera != null) UnityEngine.Object.Destroy(camera.gameObject);
            if (target != null) target.Release();
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private void EnsureCamera()
        {
            if (camera != null) return;
            var go = new GameObject("LocLayoutCamera");
            camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            target = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;
        }

        /// <summary>Puts every overlay canvas on the 1080x1920 render texture so its layout is the portrait layout, whatever the Game view size is.</summary>
        private void Retarget()
        {
            EnsureCamera();
            foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
            }
        }

        private struct Issue
        {
            public string screen, path, text, why;
        }

        private static string PathOf(Transform t)
        {
            var sb = new StringBuilder(t.name);
            for (Transform p = t.parent; p != null && sb.Length < 120; p = p.parent) sb.Insert(0, p.name + "/");
            return sb.ToString();
        }

        private static int scannedTexts;

        private static void Scan(string screen, List<Issue> issues)
        {
            // Panels rebuild their content on a timer; make sure every layout is settled before the boxes are measured.
            Canvas.ForceUpdateCanvases();
            foreach (Canvas root in UnityEngine.Object.FindObjectsByType<Canvas>())
                if (root.isRootCanvas && root.isActiveAndEnabled) UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)root.transform);
            Canvas.ForceUpdateCanvases();
            foreach (TMP_Text text in UnityEngine.Object.FindObjectsByType<TMP_Text>())
            {
                if (!text.gameObject.activeInHierarchy || string.IsNullOrWhiteSpace(text.text)) continue;
                Canvas canvas = text.canvas;
                if (canvas == null || !canvas.isActiveAndEnabled) continue;
                text.ForceMeshUpdate();
                Rect rect = text.rectTransform.rect;
                if (rect.width < 1f || rect.height < 1f) continue;
                scannedTexts++;
                Vector2 size = text.textBounds.size;
                string why = null;
                if (text.isTextTruncated) why = "truncated";
                else if (!text.enableAutoSizing && size.y > rect.height + 2f) why = $"taller than its box ({size.y:0}>{rect.height:0})";
                else if (!text.enableAutoSizing && text.textWrappingMode == TextWrappingModes.NoWrap && size.x > rect.width + 2f) why = $"wider than its box ({size.x:0}>{rect.width:0})";
                if (why == null) continue;
                string content = text.text.Replace('\n', ' ');
                issues.Add(new Issue { screen = screen, path = PathOf(text.transform), text = content.Length > 60 ? content.Substring(0, 60) + "…" : content, why = why });
            }
        }

        private IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static BuildingSelectable FindBuilding(string buildingId)
        {
            foreach (BuildingSelectable building in UnityEngine.Object.FindObjectsByType<BuildingSelectable>())
                if (building.BuildingId == buildingId) return building;
            return null;
        }

        private IEnumerator OpenGame()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            Game.Guide.Skip();
            Game.Guide.SetTipsEnabled(false);
            Game.Wallet.Add(ResourceType.Energy, 500);
        }

        [UnityTest]
        public IEnumerator Scan_DetectsAKnownOverflow()
        {
            yield return OpenGame();
            Retarget();
            var root = new GameObject("OverflowProbe", typeof(RectTransform));
            root.transform.SetParent(UnityEngine.Object.FindAnyObjectByType<Canvas>().transform, false);
            var text = new GameObject("Probe", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(root.transform, false);
            text.rectTransform.sizeDelta = new Vector2(120f, 24f);
            text.fontSize = 28f;
            text.enableAutoSizing = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.text = "This sentence is far too long for a very small box and must be reported";
            yield return Frames(2);
            var issues = new List<Issue>();
            Scan("probe", issues);
            UnityEngine.Object.Destroy(root);
            Assert.IsTrue(issues.Exists(i => i.path.Contains("OverflowProbe")), "the checker flags a text that cannot fit its box");
        }

        [UnityTest]
        public IEnumerator EveryScreenFitsItsText_InTurkishAndEnglish()
        {
            yield return OpenGame();
            var issues = new List<Issue>();
            foreach (Language language in new[] { Language.Turkish, Language.English })
            {
                Loc.SetLanguage(language);
                yield return Frames(2);
                Retarget();
                yield return Frames(5);
                Scan(language + "/HUD", issues);

                foreach (MilitaryPanel.Tab tab in Enum.GetValues(typeof(MilitaryPanel.Tab)))
                {
                    MilitaryPanel.Open(tab);
                    Retarget();
                    yield return Frames(5);
                    Scan(language + "/Military." + tab, issues);
                }
                MilitaryPanel.Close();

                HeroesPanel.Open(); Retarget(); yield return Frames(5); Scan(language + "/Heroes", issues);
                UnityEngine.Object.FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include)?.Hide();
                InventoryPanel.Open(); Retarget(); yield return Frames(5); Scan(language + "/Inventory", issues);
                UnityEngine.Object.FindAnyObjectByType<InventoryPanel>(FindObjectsInactive.Include)?.Hide();
                ConstructionQueuePanel.Open(); Retarget(); yield return Frames(5); Scan(language + "/ConstructionQueue", issues);
                UnityEngine.Object.FindAnyObjectByType<ConstructionQueuePanel>(FindObjectsInactive.Include)?.Hide();

                BuildingSelectable hq = FindBuilding(HeadquartersScreen.HqId);
                if (hq != null)
                {
                    GameEvents.RaiseBuildingSelected(hq);
                    Retarget();
                    yield return Frames(8);
                    Scan(language + "/HQ.Upgrade", issues);
                    BuildingUpgradePanel hqPanel = HeadquartersScreen.Current;
                    if (hqPanel != null)
                    {
                        hqPanel.ShowTable();
                        Retarget();
                        yield return Frames(6);
                        Scan(language + "/HQ.Table", issues);
                        hqPanel.CloseOverlay();
                    }
                    BuildingUpgradePanel.CloseCurrent(false);
                }

                HeroPreviewScreen marcus = HeroPreviewScreen.Open("marcus");
                if (marcus != null)
                {
                    Retarget();
                    yield return Frames(6);
                    Scan(language + "/HeroDetail.marcus.Stats", issues);
                    foreach (HeroPreviewScreen.DetailTab tab in new[] { HeroPreviewScreen.DetailTab.Abilities, HeroPreviewScreen.DetailTab.Parts })
                    {
                        marcus.SelectTab(tab);
                        Retarget();
                        yield return Frames(6);
                        Scan(language + "/HeroDetail.marcus." + tab, issues);
                    }
                    HeroPreviewScreen.Close();
                }

                HeroPreviewScreen raven = HeroPreviewScreen.Open("raven");
                if (raven != null)
                {
                    foreach (HeroPreviewScreen.DetailTab tab in new[] { HeroPreviewScreen.DetailTab.Stats, HeroPreviewScreen.DetailTab.Abilities, HeroPreviewScreen.DetailTab.Parts })
                    {
                        raven.SelectTab(tab);
                        Retarget();
                        yield return Frames(6);
                        Scan(language + "/HeroDetail.raven." + tab, issues);
                    }
                    HeroPreviewScreen.Close();
                }
            }

            Assert.Greater(scannedTexts, 300, "the scan must really look at the screens (it saw " + scannedTexts + " texts)");
            var report = new StringBuilder($"Localization layout report: {issues.Count} problem(s), {scannedTexts} visible texts checked\n");
            foreach (Issue issue in issues) report.AppendLine($"[{issue.screen}] {issue.why} :: \"{issue.text}\" :: {issue.path}");
            string folder = Path.Combine(Application.dataPath, "..", "Logs");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "loc_layout_report.txt"), report.ToString());
            Debug.Log(report.ToString());
            Assert.IsEmpty(issues, report.ToString());
        }
    }
}
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
using UnityEngine.UI;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>
    /// 02.5.5 screens at other aspect ratios than the 1080x1920 phone: a 3:4 tablet, a low-resolution 9:16 phone, a very tall 9:20 phone and a 2:3 phone. Every screen
    /// is opened in Turkish (the longer language); no visible text may be clipped, and no button outside a scroll list may sit beyond the screen edge. The smallest
    /// touch target seen is written to the report. This checks layout in the editor on render textures, not on a device.
    /// </summary>
    public sealed class AspectRatioLayoutPlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-aspect-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
            startLanguage = Loc.Current;
        }

        [TearDown]
        public void TearDown()
        {
            Loc.SetLanguage(startLanguage);
            var panel = UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>();
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            if (camera != null) UnityEngine.Object.Destroy(camera.gameObject);
            if (target != null) target.Release();
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private void Retarget(int width, int height)
        {
            if (camera == null)
            {
                camera = new GameObject("AspectCamera").AddComponent<Camera>();
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                camera.targetTexture = target;
            }
            foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
            }
        }

        private static string PathOf(Transform t)
        {
            var sb = new StringBuilder(t.name);
            for (Transform p = t.parent; p != null && sb.Length < 100; p = p.parent) sb.Insert(0, p.name + "/");
            return sb.ToString();
        }

        /// <summary>Canvas units (1080 wide reference) below which a target is listed as small: about 5 mm on a typical phone.</summary>
        private const float SmallTouch = 80f;
        /// <summary>Regression floor for the smallest touch target; the goal is higher (about 7 to 9 mm), this only stops it from getting smaller. Raised from 60 to 80 after the guide, map handle and sub-tab buttons were enlarged.</summary>
        private const float TouchFloor = 80f;
        private static readonly SortedSet<string> smallTargets = new SortedSet<string>();
        private static float smallestTouch = float.MaxValue;
        private static string smallestTouchName = string.Empty;

        private static void Scan(string screen, List<string> issues)
        {
            Canvas.ForceUpdateCanvases();
            foreach (Canvas root in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (root.isRootCanvas && root.isActiveAndEnabled) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)root.transform);
            Canvas.ForceUpdateCanvases();

            foreach (TMP_Text text in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            {
                if (!text.gameObject.activeInHierarchy || string.IsNullOrWhiteSpace(text.text)) continue;
                if (text.canvas == null || !text.canvas.isActiveAndEnabled) continue;
                text.ForceMeshUpdate();
                Rect rect = text.rectTransform.rect;
                if (rect.width < 1f || rect.height < 1f) continue;
                Vector2 size = text.textBounds.size;
                string why = null;
                if (text.isTextTruncated) why = "truncated";
                else if (!text.enableAutoSizing && size.y > rect.height + 2f) why = $"taller than its box ({size.y:0}>{rect.height:0})";
                else if (!text.enableAutoSizing && text.textWrappingMode == TextWrappingModes.NoWrap && size.x > rect.width + 2f) why = $"wider than its box ({size.x:0}>{rect.width:0})";
                if (why != null) issues.Add($"[{screen}] {why} :: {PathOf(text.transform)}");
            }

            foreach (Button button in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (!button.gameObject.activeInHierarchy || !button.interactable || button.targetGraphic == null) continue;
                Canvas canvas = button.GetComponentInParent<Canvas>();
                if (canvas == null || !canvas.isActiveAndEnabled) continue;
                var rect = (RectTransform)button.transform;
                if (rect.rect.width < 1f || rect.rect.height < 1f) continue;
                if (button.GetComponentInParent<ScrollRect>() != null) continue;           // list content may continue below the fold
                var canvasRect = (RectTransform)canvas.rootCanvas.transform;
                var canvasCorners = new Vector3[4];
                var corners = new Vector3[4];
                canvasRect.GetWorldCorners(canvasCorners);
                rect.GetWorldCorners(corners);
                float tolerance = 2f;
                bool outside = corners.Any(c => c.x < canvasCorners[0].x - tolerance || c.x > canvasCorners[2].x + tolerance || c.y < canvasCorners[0].y - tolerance || c.y > canvasCorners[2].y + tolerance);
                if (outside) issues.Add($"[{screen}] button beyond the screen edge :: {PathOf(button.transform)}");

                // Touch target in canvas units (reference 1080 wide): the smaller side of the button.
                float side = Mathf.Min(rect.rect.width, rect.rect.height);
                if (side < smallestTouch) { smallestTouch = side; smallestTouchName = screen + " " + PathOf(button.transform); }
                if (side < SmallTouch) smallTargets.Add($"{side:0} {PathOf(button.transform)}");
            }
        }

        private IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator Screens_FitOtherAspectRatios(
            [ValueSource(nameof(Sizes))] Vector2Int size)
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            Game.Wallet.Add(ResourceType.Energy, 500);
            Game.Guide.Skip();
            Game.Guide.SetTipsEnabled(false);
            Loc.SetLanguage(Language.Turkish);
            smallestTouch = float.MaxValue;
            smallTargets.Clear();

            var issues = new List<string>();
            string label = $"{size.x}x{size.y}";
            yield return Frames(2);
            Retarget(size.x, size.y);
            yield return Frames(5);
            Scan(label + "/HUD", issues);

            foreach (MilitaryPanel.Tab tab in Enum.GetValues(typeof(MilitaryPanel.Tab)))
            {
                MilitaryPanel.Open(tab);
                Retarget(size.x, size.y);
                yield return Frames(5);
                Scan(label + "/Military." + tab, issues);
            }
            MilitaryPanel.Close();
            HeroesPanel.Open(); Retarget(size.x, size.y); yield return Frames(5); Scan(label + "/Heroes", issues);
            InventoryPanel.Open(); Retarget(size.x, size.y); yield return Frames(5); Scan(label + "/Inventory", issues);
            ConstructionQueuePanel.Open(); Retarget(size.x, size.y); yield return Frames(5); Scan(label + "/ConstructionQueue", issues);

            string report = $"Aspect ratio {label}: {issues.Count} problem(s); smallest touch target {smallestTouch:0} units ({smallestTouchName}); {smallTargets.Count} target(s) under {SmallTouch} units"
                + Environment.NewLine + string.Join(Environment.NewLine, issues.Concat(smallTargets.Take(40).Select(t => "small: " + t)));
            string folder = Path.Combine(Application.dataPath, "..", "Logs");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, $"aspect_layout_{label}.txt"), report);
            Debug.Log(report);
            Assert.IsEmpty(issues, report);
            Assert.GreaterOrEqual(smallestTouch, TouchFloor, "a touch target got smaller than the recorded floor: " + smallestTouchName);
        }

        private static readonly Vector2Int[] Sizes =
        {
            new Vector2Int(1200, 1600),     // 3:4 tablet
            new Vector2Int(720, 1280),      // low-resolution 9:16 phone
            new Vector2Int(1080, 2400),     // tall 9:20 phone
            new Vector2Int(1080, 1620),     // 2:3 phone
        };
    }
}

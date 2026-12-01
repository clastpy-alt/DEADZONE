using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deadzone.Core;
using Deadzone.UI;
using Deadzone.Buildings;
using Deadzone.World;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>
    /// Research UI smoke (2026-12-01 spec): the technology screen builds all five branch cards, its nodes are
    /// tappable, and a real frame is captured into Docs/Screenshots/research for the human visual check.
    /// </summary>
    public sealed class ResearchScreenPlayModeTests
    {
        private GameObject canvas;
        private string saveDirectory;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-research-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
            Game.EnsureInitialized(); // no scene is loaded here: build the services explicitly
            canvas = new GameObject("ResearchCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var created = canvas.GetComponent<Canvas>();
            created.renderMode = RenderMode.ScreenSpaceOverlay;
            created.sortingOrder = 100;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
        }

        [TearDown]
        public void TearDown()
        {
            if (canvas != null) UnityEngine.Object.Destroy(canvas);
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        [UnityTest]
        public IEnumerator TechnologyScreen_BuildsFiveBranches_AndCapturesAFrame()
        {
            Assert.IsTrue(Game.IsInitialized, "the research screen needs the game services");
            var screen = TechTreeScreen.Create(canvas.transform);
            Assert.IsNotNull(screen);
            screen.Show(); // Create builds the shell only; Show fills the tree
            yield return null;
            yield return null;

            List<string> texts = canvas.GetComponentsInChildren<TMP_Text>(true).Select(t => t.text).ToList();
            foreach (ResearchBranch branch in ResearchBranches.All())
            {
                string title = Loc.T(ResearchBranches.KeyOf(branch));
                Assert.IsTrue(texts.Any(t => t != null && t.Contains(title)), "branch card missing: " + title);
            }

            int buttons = canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true).Length;
            Assert.Greater(buttons, 10, "the tree and its cards are built");

            // ScreenCapture needs a Game View; in batch mode the UI checks above are the real gate.
            if (Application.isBatchMode) yield break;
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "research"));
            Directory.CreateDirectory(directory);
            yield return null;
            yield return null;
            Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                Assert.IsNotNull(frame);
                File.WriteAllBytes(Path.Combine(directory, "01_technology_screen.png"), frame.EncodeToPNG());
                long variance = 0;
                Color first = frame.GetPixel(frame.width / 2, frame.height / 2);
                for (int i = 1; i < 40; i++)
                {
                    Color sample = frame.GetPixel(frame.width * i / 40, frame.height / 3);
                    variance += Math.Abs(Mathf.RoundToInt((sample.r - first.r) * 255)) + Math.Abs(Mathf.RoundToInt((sample.g - first.g) * 255));
                }
                Assert.Greater(variance, 0, "the captured frame is not blank");
            }
            finally { UnityEngine.Object.Destroy(frame); }
        }
    }
}

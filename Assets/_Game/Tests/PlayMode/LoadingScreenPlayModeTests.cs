using System;
using System.Collections;
using System.IO;
using System.Linq;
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
    /// <summary>09.17: the loading overlay shows real progress during a scene change, a long-wait hint, and a failure with retry.</summary>
    public sealed class LoadingScreenPlayModeTests
    {
        private string saveDirectory;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-loading-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, null);
        }

        [TearDown]
        public void TearDown()
        {
            SceneLoader.MinimumVisibleSeconds = 0.25f;
            LoadingOverlay.LongWaitSeconds = 8f;
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        [UnityTest]
        public IEnumerator ASceneChange_ShowsRealProgress_ThenHidesAndLandsInTheScene()
        {
            SceneLoader.MinimumVisibleSeconds = 0.6f;
            Assert.IsNotNull(LoadingOverlay.Instance, "the overlay exists from the start");
            Assert.AreEqual(LoadingOverlayState.Hidden, LoadingOverlay.Instance.State);

            var seen = new System.Collections.Generic.List<float>();
            SceneLoadState last = SceneLoadState.Idle;
            SceneLoader.Changed += (state, scene, progress) => { last = state; if (state == SceneLoadState.Loading) seen.Add(progress); };
            SceneLoader.Load(SceneNames.Base);

            yield return null; yield return null;
            Assert.AreNotEqual(LoadingOverlayState.Hidden, LoadingOverlay.Instance.State, "visible while loading");
            Assert.IsNotEmpty(LoadingOverlay.Instance.StatusText);

            float deadline = Time.realtimeSinceStartup + 20f;
            while (SceneManager.GetActiveScene().name != SceneNames.Base && Time.realtimeSinceStartup < deadline) yield return null;
            deadline = Time.realtimeSinceStartup + 20f;
            while (LoadingOverlay.Instance.State != LoadingOverlayState.Hidden && Time.realtimeSinceStartup < deadline) yield return null;

            Assert.AreEqual(SceneNames.Base, SceneManager.GetActiveScene().name);
            Assert.AreEqual(LoadingOverlayState.Hidden, LoadingOverlay.Instance.State, "hidden again after the scene is ready");
            Assert.AreEqual(SceneLoadState.Idle, last);
            Assert.IsNotEmpty(seen);
            Assert.AreEqual(1f, seen.Max(), 0.001f, "progress reached 100%");
            for (int i = 1; i < seen.Count; i++) Assert.GreaterOrEqual(seen[i], seen[i - 1], "progress never goes backwards");
        }

        [UnityTest]
        public IEnumerator ASceneThatCannotBeLoaded_ShowsAFailureAndRetryTriesAgain()
        {
            LogAssert.ignoreFailingMessages = true;
            SceneLoader.Load("NoSuchScene");
            yield return null; yield return null; yield return null;

            LoadingOverlay overlay = LoadingOverlay.Instance;
            Assert.AreEqual(SceneLoadState.Failed, SceneLoader.State);
            Assert.AreEqual(LoadingOverlayState.Failed, overlay.State);
            Assert.IsTrue(overlay.RetryVisible, "a retry button is offered");
            StringAssert.Contains(Loc.T("loading.failed"), overlay.StatusText);

            // retry runs the same load again (still failing here, which proves it was started)
            int failures = 0;
            SceneLoader.Changed += (state, scene, progress) => { if (state == SceneLoadState.Failed) failures++; };
            overlay.GetComponentsInChildren<UnityEngine.UI.Button>(true).First().onClick.Invoke();
            yield return null; yield return null; yield return null;
            Assert.AreEqual(1, failures, "retry started a new attempt");
            LogAssert.ignoreFailingMessages = false;
        }

        [UnityTest]
        public IEnumerator ALongWait_ShowsAHintInBothLanguages()
        {
            LoadingOverlay.LongWaitSeconds = 0.2f;
            LoadingOverlay overlay = LoadingOverlay.Instance;
            overlay.Show("loading.status.scene", 0.3f);
            Assert.IsFalse(overlay.LongHintVisible);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(LoadingOverlayState.LongWait, overlay.State);
            Assert.IsTrue(overlay.LongHintVisible);

            Language before = Loc.Current;
            Loc.SetLanguage(Language.English);
            string english = string.Join("|", overlay.GetComponentsInChildren<TMP_Text>(true).Select(t => t.text));
            StringAssert.Contains("longer than usual", english);
            Loc.SetLanguage(Language.Turkish);
            string turkish = string.Join("|", overlay.GetComponentsInChildren<TMP_Text>(true).Select(t => t.text));
            StringAssert.Contains("normalden uzun", turkish);
            Loc.SetLanguage(before);
            LoadingOverlay.LongWaitSeconds = 8f; // static: restore for the next test
            overlay.Hide();
        }
    }
}

using System;
using System.Collections;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>02.5.7 in the real scene: the toast of the Base HUD keeps a refusal visible when a background event arrives in the same moment.</summary>
    public sealed class ToastPriorityPlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-toast-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
        }

        [TearDown]
        public void TearDown()
        {
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        [UnityTest]
        public IEnumerator ARefusalStaysVisible_WhenABackgroundMessageArrivesRightAfter()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;

            ToastView.Warn("Yetersiz çelik");
            ToastView.Background("Bina tamamlandı");
            Assert.AreEqual("Yetersiz çelik", ToastView.CurrentMessage, "the refusal is still on screen");

            ToastView.Show("Kaydedildi");
            Assert.AreEqual("Yetersiz çelik", ToastView.CurrentMessage, "a plain answer does not cut a refusal short either");

            float waited = 0f;
            while (waited < ToastQueue.VisibleSeconds + 0.6f && ToastView.CurrentMessage == "Yetersiz çelik") { waited += Time.unscaledDeltaTime; yield return null; }
            Assert.AreNotEqual("Yetersiz çelik", ToastView.CurrentMessage, "the refusal ends after its time");
            Assert.IsNotNull(ToastView.CurrentMessage, "the waiting messages follow");
        }
    }
}

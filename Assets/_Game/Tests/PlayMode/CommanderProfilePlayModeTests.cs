using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Deadzone.Core;
using Deadzone.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Deadzone.Tests.PlayMode
{
    public sealed class CommanderProfilePlayModeTests
    {
        private string saveDirectory;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-profile-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, null);
        }

        [TearDown]
        public void TearDown()
        {
            var panel = UnityEngine.Object.FindAnyObjectByType<CommanderProfilePanel>(FindObjectsInactive.Include);
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        [UnityTest]
        public IEnumerator TappingHudAvatarOpensProfileAndBackClosesIt()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Base);
            yield return null;

            var hud = UnityEngine.Object.FindAnyObjectByType<HudController>();
            Assert.IsNotNull(hud);
            var avatar = typeof(HudController).GetField("avatarButton", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(hud) as Button;
            Assert.IsNotNull(avatar, "The Base HUD exposes its avatar button.");
            avatar.onClick.Invoke();
            yield return null;

            var panel = UnityEngine.Object.FindAnyObjectByType<CommanderProfilePanel>();
            Assert.IsNotNull(panel);
            var safe = panel.transform.Find("SafeArea");
            Assert.AreEqual(Game.Player.playerName, safe.Find("PlayerName").GetComponent<TMP_Text>().text);
            Assert.IsNotNull(safe.Find("CommanderPortrait").GetComponent<Image>().sprite);
            Assert.IsTrue(safe.Find("Page0").gameObject.activeInHierarchy);

            safe.Find("PortraitButton").GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(safe.Find("Page1").gameObject.activeInHierarchy);
            Assert.IsFalse(safe.Find("Page0").gameObject.activeInHierarchy);
            safe.Find("profile.screen.posts").GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(safe.Find("Page2").gameObject.activeInHierarchy);

            safe.Find("profile.screen.back").GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(panel.gameObject.activeInHierarchy);
            avatar.onClick.Invoke();
            Assert.AreSame(panel, UnityEngine.Object.FindAnyObjectByType<CommanderProfilePanel>());
            Assert.IsTrue(safe.Find("Page0").gameObject.activeInHierarchy);
        }
    }
}

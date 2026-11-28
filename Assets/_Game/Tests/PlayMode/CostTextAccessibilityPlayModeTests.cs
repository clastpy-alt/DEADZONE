using System;
using System.Collections;
using System.IO;
using System.Linq;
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
    /// <summary>02.5.6 colour-independent cues: a cost the wallet cannot pay is written as "have/needed", not only drawn in red.</summary>
    public sealed class CostTextAccessibilityPlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-costtext-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
        }

        [TearDown]
        public void TearDown()
        {
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static string CostLine(HeroesPanel panel)
        {
            string prefix = Loc.T("equip.cost").Split('{')[0];
            string line = panel.GetComponentsInChildren<TMP_Text>(false).Select(t => t.text).FirstOrDefault(t => t != null && t.StartsWith(prefix)) ?? string.Empty;
            return System.Text.RegularExpressions.Regex.Replace(line, "<[^>]*>", string.Empty);          // what the player reads, without the colour tags
        }

        [UnityTest]
        public IEnumerator AShortageIsWrittenAsHaveOverNeeded_AndEnoughIsPlain()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;
            Game.Guide.Skip();
            Game.Guide.SetTipsEnabled(false);

            var panel = UnityEngine.Object.FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include);
            FeatureRouter.Open(HudFeature.Heroes);
            yield return null;
            panel.GetComponentsInChildren<HeroRowView>(false).First(r => r.gameObject.activeInHierarchy).Button.onClick.Invoke();
            yield return null;
            panel.GetComponentsInChildren<EquipmentSlotView>(true).First(s => s.name == "Slot0").Button.onClick.Invoke();
            yield return null;

            Game.Wallet.Add(ResourceType.Steel, 1_000_000);
            Game.Wallet.Add(ResourceType.Gold, 1_000_000);
            panel.SendMessage("RefreshEquip");
            yield return null;
            string plenty = CostLine(panel);
            Assert.IsNotEmpty(plenty, "the upgrade cost line is on the equipment view");
            Assert.IsFalse(plenty.Contains("/"), "when the wallet can pay, the cost is a plain amount: " + plenty);

            Game.Wallet.TrySpend(ResourceType.Steel, Game.Wallet.Get(ResourceType.Steel));
            panel.SendMessage("RefreshEquip");
            yield return null;
            string short1 = CostLine(panel);
            Assert.IsTrue(short1.Contains("0/"), "a shortage reads 'have/needed' even without colours: " + short1);
        }
    }
}

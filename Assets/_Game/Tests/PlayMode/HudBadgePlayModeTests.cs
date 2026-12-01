using System.Collections;
using Deadzone.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>UI-002: the HUD badge appears only when its count is above zero and shows the number.</summary>
    public sealed class HudBadgePlayModeTests
    {
        private GameObject root;

        [TearDown]
        public void TearDown()
        {
            HudBadges.Clear(HudFeature.Heroes);
            HudBadges.Clear(HudFeature.Missions);
            if (root != null) Object.Destroy(root);
        }

        [UnityTest]
        public IEnumerator HeroesBadge_ShowsCount_AndHidesAtZero()
        {
            root = new GameObject("Nav", typeof(RectTransform), typeof(Image), typeof(Button), typeof(NavButton));
            var nav = root.GetComponent<NavButton>();
            nav.SetFeature(HudFeature.Heroes);
            yield return null;

            Transform badge = root.transform.Find("Badge");
            Assert.IsNotNull(badge, "a badge is created for the Heroes button");

            HudBadges.Set(HudFeature.Heroes, 3);
            yield return null;
            Assert.IsTrue(badge.gameObject.activeSelf, "badge visible above zero");
            Assert.AreEqual("3", badge.Find("Count").GetComponent<TextMeshProUGUI>().text);

            HudBadges.Set(HudFeature.Heroes, 120);
            yield return null;
            Assert.AreEqual("99+", badge.Find("Count").GetComponent<TextMeshProUGUI>().text, "large counts are capped");

            HudBadges.Clear(HudFeature.Heroes);
            yield return null;
            Assert.IsFalse(badge.gameObject.activeSelf, "badge hides at zero");
        }

        [UnityTest]
        public IEnumerator InventoryButton_HasNoBadge()
        {
            root = new GameObject("Nav", typeof(RectTransform), typeof(Image), typeof(Button), typeof(NavButton));
            root.GetComponent<NavButton>().SetFeature(HudFeature.Inventory);
            yield return null;
            Assert.IsNull(root.transform.Find("Badge"), "only tracked features get a badge");
        }
    }
}

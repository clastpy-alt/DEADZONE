using Deadzone.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace Deadzone.Tests
{
    public sealed class ConfirmationDialogLayoutTests
    {
        [Test]
        public void PrepareMessageText_EnablesWrapAndAutosize_ForLongCopy()
        {
            var go = new GameObject("Message", typeof(RectTransform), typeof(TextMeshProUGUI));
            var message = go.GetComponent<TextMeshProUGUI>();

            ConfirmationDialogView.PrepareMessageText(message);

            Assert.AreEqual(TextWrappingModes.Normal, message.textWrappingMode);
            Assert.IsTrue(message.enableAutoSizing);
            Assert.AreEqual(22f, message.fontSizeMin, 0.001f);
            Assert.AreEqual(34f, message.fontSizeMax, 0.001f);
            Assert.AreEqual(TextOverflowModes.Ellipsis, message.overflowMode);
            Assert.AreEqual(TextAlignmentOptions.TopLeft, message.alignment);

            Object.DestroyImmediate(go);
        }
    }
}
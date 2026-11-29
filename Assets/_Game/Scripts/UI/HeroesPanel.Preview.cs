using Deadzone.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>The hero screen's way into the 3D preview: the portrait on the detail view is a button, with a small "3D" tag so it can be found.</summary>
    public sealed partial class HeroesPanel
    {
        private Button portraitButton;

        private void PreviewOnEnable()
        {
            if (w.portrait == null) return;
            if (portraitButton == null)
            {
                portraitButton = w.portrait.GetComponent<Button>();
                if (portraitButton == null) portraitButton = w.portrait.gameObject.AddComponent<Button>();
                portraitButton.targetGraphic = w.portrait;
                TMP_Text tag = MilitaryPanel.NewText(w.portrait.transform, Loc.T("heropreview.tag"), 24, UIColors.Gold, TextAlignmentOptions.BottomRight);
                tag.name = "PreviewTag";
                tag.raycastTarget = false;
                MilitaryPanel.Stretch((RectTransform)tag.transform, 4, 4, 8, 4);
            }
            portraitButton.onClick.RemoveListener(OpenPreview);
            portraitButton.onClick.AddListener(OpenPreview);
        }

        private void PreviewOnDisable()
        {
            if (portraitButton != null) portraitButton.onClick.RemoveListener(OpenPreview);
        }

        private void OpenPreview()
        {
            if (!Game.IsInitialized || string.IsNullOrEmpty(selectedId)) return;
            HeroPreviewScreen.Open(selectedId);
        }
    }
}

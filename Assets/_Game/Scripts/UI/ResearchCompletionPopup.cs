using Deadzone.Core;
using Deadzone.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>Research completion popup (2026-12-01 spec): name, level, bonus and technology power gain.</summary>
    public static class ResearchCompletionPopup
    {
        private static GameObject root;

        public static void Show(ResearchDefinition definition, int level)
        {
            Close();
            if (definition == null) return;
            AudioDirector.Play(Sfx.Research);

            var canvasGo = new GameObject("[ResearchCompletion]", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 620;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            root = canvasGo;

            Image dim = NewImage(canvasGo.transform, new Color(0f, 0f, 0f, 0.65f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            dim.gameObject.AddComponent<Button>().onClick.AddListener(Close);

            RectTransform card = NewRect(canvasGo.transform);
            card.anchorMin = new Vector2(0.08f, 0.32f);
            card.anchorMax = new Vector2(0.92f, 0.68f);
            card.offsetMin = card.offsetMax = Vector2.zero;
            var background = card.gameObject.AddComponent<Image>();
            background.color = new Color(0.08f, 0.09f, 0.10f, 0.98f);

            var accent = NewImage(card, new Color(0.86f, 0.70f, 0.36f, 1f));
            accent.rectTransform.anchorMin = new Vector2(0f, 1f);
            accent.rectTransform.anchorMax = new Vector2(1f, 1f);
            accent.rectTransform.offsetMin = new Vector2(0f, -6f);
            accent.rectTransform.offsetMax = Vector2.zero;

            Label(card, Loc.T("research.completed.title"), 40, new Color(0.86f, 0.70f, 0.36f, 1f), FontStyles.Bold,
                new Vector2(0.06f, 0.76f), new Vector2(0.94f, 0.94f), TextAlignmentOptions.Center);
            Label(card, Loc.T(definition.nameKey), 34, Color.white, FontStyles.Bold,
                new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.76f), TextAlignmentOptions.Center);
            Label(card, "Sv. " + level, 28, new Color(0.78f, 0.80f, 0.84f, 1f), FontStyles.Normal,
                new Vector2(0.06f, 0.50f), new Vector2(0.94f, 0.62f), TextAlignmentOptions.Center);
            Label(card, string.Format(Loc.T("research.completed.bonus"), definition.percentPerLevel, Loc.T("research.effect." + definition.effect.ToString().ToLowerInvariant())),
                26, new Color(0.56f, 0.84f, 0.52f, 1f), FontStyles.Normal,
                new Vector2(0.06f, 0.36f), new Vector2(0.94f, 0.50f), TextAlignmentOptions.Center);
            Label(card, string.Format(Loc.T("research.completed.power"), ResearchPower.PowerForLevel(level, definition.powerBase)),
                30, new Color(0.86f, 0.70f, 0.36f, 1f), FontStyles.Bold,
                new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.36f), TextAlignmentOptions.Center);

            Button close = NewButton(card, Loc.T("popup.close"), new Vector2(0.30f, 0.06f), new Vector2(0.70f, 0.18f));
            close.onClick.AddListener(Close);
        }

        public static void Close()
        {
            if (root != null) Object.Destroy(root);
            root = null;
        }

        private static RectTransform NewRect(Transform parent)
        {
            var go = new GameObject("Rect", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static Image NewImage(Transform parent, Color color)
        {
            var go = new GameObject("Image", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text Label(RectTransform parent, string text, float size, Color color, FontStyles style,
            Vector2 min, Vector2 max, TextAlignmentOptions align)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = text; label.fontSize = size; label.color = color; label.fontStyle = style;
            label.alignment = align; label.enableAutoSizing = true; label.fontSizeMin = size * 0.6f; label.fontSizeMax = size;
            label.raycastTarget = false;
            return label;
        }

        private static Button NewButton(RectTransform parent, string text, Vector2 min, Vector2 max)
        {
            var go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0.20f, 0.22f, 0.24f, 1f);
            Label(rect, text, 26f, Color.white, FontStyles.Bold, Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
            return go.GetComponent<Button>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}

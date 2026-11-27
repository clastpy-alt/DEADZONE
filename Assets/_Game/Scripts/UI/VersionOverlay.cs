using TMPro;
using UnityEngine;

namespace Deadzone.UI
{
    /// <summary>Small always-on version label (bottom-left) so every playtest build shows which version it is. Built from code, no scene edits.</summary>
    public static class VersionOverlay
    {
        private static GameObject instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance != null || !Application.isPlaying) return;

            instance = new GameObject("[VersionOverlay]", typeof(RectTransform), typeof(Canvas));
            Object.DontDestroyOnLoad(instance);
            var canvas = instance.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;

            var label = new GameObject("Version", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(instance.transform, false);
            var text = label.GetComponent<TextMeshProUGUI>();
            text.text = "v" + Application.version + (Debug.isDebugBuild ? " dev" : "");
            text.fontSize = 13;
            text.color = new Color(0.68f, 0.72f, 0.77f, 0.7f);
            text.alignment = TextAlignmentOptions.TopLeft;
            text.raycastTarget = false;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(6f, -1f);
            rect.sizeDelta = new Vector2(300f, 18f);
        }
    }
}

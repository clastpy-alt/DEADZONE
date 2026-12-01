using System.Collections;
using Deadzone.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// 7.txt §30: a short original launch splash shown over the Bootstrap initialization — logo reveal,
    /// amber line, development badge. It never delays loading (Bootstrap starts loading in parallel),
    /// any tap skips it, reduced motion removes the pulse, and it destroys itself once the menu is ready.
    /// </summary>
    public sealed class LaunchSplash : MonoBehaviour
    {
        public static LaunchSplash Instance { get; private set; }
        public bool IsVisible => root != null && root.activeSelf;
        public Canvas Canvas => root != null ? root.GetComponent<Canvas>() : null;

        private const float MinimumSeconds = 1.1f;
        private const float FadeSeconds = 0.35f;

        private GameObject root;
        private CanvasGroup group;
        private RectTransform line;
        private float elapsed;
        private bool fading;
        private bool targetReady;
        private static bool hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            if (hooked || !Application.isPlaying) return;
            hooked = true;
            SceneManager.sceneLoaded -= OnAnySceneLoaded;
            SceneManager.sceneLoaded += OnAnySceneLoaded;
            if (SceneManager.GetActiveScene().name == SceneNames.Bootstrap) Spawn();
        }

        private static void OnAnySceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == SceneNames.Bootstrap) Spawn();
        }

        private static void Spawn()
        {
            if (Instance != null) return;
            var go = new GameObject("[LaunchSplash]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<LaunchSplash>();
            Instance.Build();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            hooked = false;
            SceneManager.sceneLoaded -= OnAnySceneLoaded;
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void Build()
        {
            root = new GameObject("SplashCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 700; // above the loading overlay and the version label
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            fading = false;
            elapsed = 0f;

            var background = new GameObject("Background", typeof(RectTransform), typeof(Image), typeof(Button));
            background.transform.SetParent(root.transform, false);
            var bgImage = background.GetComponent<Image>();
            bgImage.color = UIColors.Background;
            bgImage.raycastTarget = true;
            var bgRect = background.GetComponent<RectTransform>();
            Stretch(bgRect);
            background.GetComponent<Button>().onClick.AddListener(Skip);

            TMP_Text wordmark = NewText("Wordmark", root.transform, "DEADZONE", 150, UIColors.Gold, FontStyles.Bold);
            Anchor(wordmark.rectTransform, 0.05f, 0.50f, 0.95f, 0.62f);
            TMP_Text subtitle = NewText("Subtitle", root.transform, Loc.T("loading.subtitle"), 48, UIColors.Silver, FontStyles.Bold);
            Anchor(subtitle.rectTransform, 0.10f, 0.45f, 0.90f, 0.50f);
            TMP_Text dev = NewText("DevBadge", root.transform, Loc.T("login.dev"), 26, UIColors.Gold, FontStyles.Bold);
            Anchor(dev.rectTransform, 0.06f, 0.90f, 0.94f, 0.95f);

            var lineObject = new GameObject("Line", typeof(RectTransform), typeof(Image));
            lineObject.transform.SetParent(root.transform, false);
            lineObject.GetComponent<Image>().color = UIColors.Gold;
            lineObject.GetComponent<Image>().raycastTarget = false;
            line = lineObject.GetComponent<RectTransform>();
            Anchor(line, 0.30f, 0.435f, 0.70f, 0.441f);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == SceneNames.Bootstrap) return;
            targetReady = true;
        }

        private void Update()
        {
            if (fading) return;
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(elapsed / FadeSeconds);
            if (line != null && !AccessibilitySettings.ReduceMotion)
            {
                float width = 0.22f + 0.06f * Mathf.Sin(elapsed * 4f);
                line.anchorMin = new Vector2(0.5f - width * 0.5f, 0.435f);
                line.anchorMax = new Vector2(0.5f + width * 0.5f, 0.441f);
            }
            if (targetReady && elapsed >= MinimumSeconds) Skip();
        }

        /// <summary>Fades the splash out at the next safe moment (tap or the menu being ready).</summary>
        public void Skip()
        {
            if (!fading) StartCoroutine(FadeOut());
        }

        private IEnumerator FadeOut()
        {
            fading = true;
            float duration = AccessibilitySettings.ReduceMotion ? 0.12f : FadeSeconds;
            float t = 0f;
            float from = group.alpha;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, 0f, Mathf.Clamp01(t / duration));
                yield return null;
            }
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private static TMP_Text NewText(string name, Transform parent, string text, float size, Color color, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.fontStyle = style;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * 0.6f;
            label.fontSizeMax = size;
            label.raycastTarget = false;
            return label;
        }

        private static void Anchor(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}

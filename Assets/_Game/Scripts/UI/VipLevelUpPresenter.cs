using System.Collections;
using System.Text;
using Deadzone.Core;
using Deadzone.Shop;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// 4.txt §6: a short VIP level-up presentation. It listens for the existing profile-changed event,
    /// compares the VIP level and shows a gold banner with the newly unlocked benefits. Visual only:
    /// it never changes VIP points, rewards or gameplay. The first observed level (save load) is silent.
    /// </summary>
    public sealed class VipLevelUpPresenter : MonoBehaviour
    {
        public static bool IsVisible => instance != null && instance.root != null && instance.root.activeSelf;
        public static int CurrentLevel { get; private set; } = -1;
        public static Canvas Canvas => instance != null && instance.root != null ? instance.root.GetComponent<Canvas>() : null;

        private static VipLevelUpPresenter instance;
        private GameObject root;
        private CanvasGroup group;
        private TMP_Text title, body;
        private RectTransform banner;
        private int lastLevel = -1;
        private bool subscribed;
        private VipService vip;
        private float shown;
        private const float HoldSeconds = 2.6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            if (instance != null || !Application.isPlaying) return;
            var go = new GameObject("[VipLevelUp]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<VipLevelUpPresenter>();
            instance.Build();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            CurrentLevel = -1;
        }

        private void OnDisable()
        {
            if (vip != null) vip.LevelChanged -= OnVipLevel;
            subscribed = false;
            vip = null;
        }

        private void OnVipLevel(int level)
        {
            if (level <= lastLevel) { lastLevel = level; return; }
            lastLevel = level;
            Show(level);
        }

        private void Build()
        {
            root = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 625;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            Image dim = NewImage("Dim", root.transform, new Color(0f, 0f, 0f, 0.55f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            var tap = dim.gameObject.AddComponent<Button>();
            tap.onClick.AddListener(Hide);

            Image panel = NewImage("Banner", root.transform, UIColors.WithAlpha(UIColors.Background, 0.97f));
            banner = panel.rectTransform;
            banner.anchorMin = banner.anchorMax = new Vector2(0.5f, 0.62f);
            banner.pivot = new Vector2(0.5f, 0.5f);
            banner.sizeDelta = new Vector2(840f, 360f);
            AddBorder(banner, UIColors.Gold);

            title = NewText("Title", banner, "", 54f, UIColors.Gold, FontStyles.Bold);
            Anchor(title.rectTransform, 0.04f, 0.62f, 0.96f, 0.92f);
            body = NewText("Body", banner, "", 28f, UIColors.TextPrimary, FontStyles.Normal);
            Anchor(body.rectTransform, 0.06f, 0.10f, 0.94f, 0.60f);

            root.SetActive(false);
        }

        private void Show(int level)
        {
            if (root == null) return;
            CurrentLevel = level;
            title.text = string.Format(Loc.T("vip.levelup.title"), level);
            var benefits = new StringBuilder();
            foreach (VipBenefit benefit in VipService.AllBenefits)
            {
                if (benefit.level != level) continue;
                if (benefits.Length > 0) benefits.Append('\n');
                benefits.Append("• ").Append(Loc.T(benefit.key));
            }
            body.text = benefits.Length > 0
                ? string.Format(Loc.T("vip.levelup.body"), benefits)
                : Loc.T("vip.levelup.none");
            root.SetActive(true);
            shown = 0f;
            group.alpha = 0f;
            StopAllCoroutines();
            StartCoroutine(FadeIn());
        }

        private IEnumerator FadeIn()
        {
            float duration = AccessibilitySettings.ReduceMotion ? 0.08f : 0.28f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(t / duration);
                yield return null;
            }
        }

        private void Update()
        {
            if (!subscribed && Game.IsInitialized && Game.Vip != null)
            {
                subscribed = true;
                vip = Game.Vip;
                lastLevel = vip.Level;
                vip.LevelChanged += OnVipLevel;
            }
            if (root == null || !root.activeSelf) return;
            shown += Time.unscaledDeltaTime;
            if (!AccessibilitySettings.ReduceMotion && banner != null)
            {
                float pulse = 1f + 0.015f * Mathf.Sin(shown * 5f);
                banner.localScale = new Vector3(pulse, pulse, 1f);
            }
            if (shown >= HoldSeconds) Hide();
        }

        private void Hide()
        {
            if (root == null) return;
            root.SetActive(false);
            if (banner != null) banner.localScale = Vector3.one;
        }

        /// <summary>Test hook: hides the banner immediately.</summary>
        public static void HideForTests() => instance?.Hide();

        private static void AddBorder(RectTransform parent, Color color)
        {
            AddEdge(parent, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 4), color);
            AddEdge(parent, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 4), color);
            AddEdge(parent, new Vector2(0, 0), new Vector2(0, 1), new Vector2(4, 0), color);
            AddEdge(parent, new Vector2(1, 0), new Vector2(1, 1), new Vector2(4, 0), color);
        }

        private static void AddEdge(RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Color color)
        {
            Image image = NewImage("Edge", parent, color);
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private static Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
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

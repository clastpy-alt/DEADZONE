using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>HUD button bound to a feature. Shows a lock overlay while the feature is unavailable.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class NavButton : MonoBehaviour
    {
        [SerializeField] private HudFeature feature;
        [SerializeField] private GameObject lockOverlay;
        [SerializeField] private CanvasGroup canvasGroup;
        private NotificationBadgeView badge;

        public void Configure(HudFeature newFeature, GameObject overlay, CanvasGroup group)
        {
            feature = newFeature;
            lockOverlay = overlay;
            canvasGroup = group;
            CreateBadge();
            Refresh();
        }

        public void SetFeature(HudFeature newFeature)
        {
            feature = newFeature;
            CreateBadge();
            Refresh();
        }

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(OnClicked);
            ApplyHudStyle();
            CreateBadge();
            Refresh();
        }

        private void OnEnable()
        {
            HudBadges.Changed += RefreshBadge;
            RefreshBadge();
        }

        private void OnDisable() => HudBadges.Changed -= RefreshBadge;

        /// <summary>Small red counter on the features whose claimable state is tracked (free recruit, quests).</summary>
        private void CreateBadge()
        {
            if (badge != null || !UsesBadge(feature)) return;
            HudBadges.EnsureDriver();

            var dot = new GameObject("Badge", typeof(RectTransform), typeof(Image));
            var dotRect = (RectTransform)dot.transform;
            dotRect.SetParent(transform, false);
            dotRect.anchorMin = dotRect.anchorMax = new Vector2(1f, 1f);
            dotRect.pivot = new Vector2(1f, 1f);
            dotRect.sizeDelta = new Vector2(42f, 42f);
            dotRect.anchoredPosition = new Vector2(6f, 6f);
            var circle = dot.GetComponent<Image>();
            circle.color = new Color(0.86f, 0.26f, 0.26f, 1f);
            circle.raycastTarget = false;

            var labelGo = new GameObject("Count", typeof(RectTransform), typeof(TextMeshProUGUI));
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.SetParent(dotRect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            var label = labelGo.GetComponent<TextMeshProUGUI>();
            label.fontSize = 24f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.raycastTarget = false;

            badge = dot.AddComponent<NotificationBadgeView>();
            badge.Bind(label);
            RefreshBadge();
        }

        private static bool UsesBadge(HudFeature value) => value == HudFeature.Heroes || value == HudFeature.Missions;

        private void RefreshBadge()
        {
            if (badge != null) badge.SetCount(HudBadges.Get(feature));
        }

        private void ApplyHudStyle()
        {
            bool bottomNav = transform.parent != null && transform.parent.name == "BottomNav";
            if (!bottomNav && !gameObject.name.StartsWith("Side_", System.StringComparison.Ordinal)) return;

            if (TryGetComponent(out Outline outline)) outline.enabled = false;
            if (TryGetComponent(out Image surface))
                surface.color = UIColors.WithAlpha(feature == HudFeature.Base ? UIColors.Panel : UIColors.Background, 0.94f);
            if (bottomNav && transform.parent.TryGetComponent(out Outline railOutline)) railOutline.enabled = false;

            var label = transform.Find("Label")?.GetComponent<TMP_Text>();
            if (label == null) return;
            label.enableAutoSizing = true;
            label.fontSizeMax = bottomNav ? 30f : 24f;
            label.color = feature == HudFeature.Base ? UIColors.Gold : UIColors.TextPrimary;
        }

        private void OnClicked()
        {
            Deadzone.Audio.SoundService.PlayUi("ui.click");
            FeatureRouter.Open(feature);
        }

        private void Refresh()
        {
            bool available = FeatureRouter.IsAvailable(feature);
            if (lockOverlay != null) lockOverlay.SetActive(!available);
            if (canvasGroup != null) canvasGroup.alpha = available ? 1f : 0.7f;
        }
    }
}

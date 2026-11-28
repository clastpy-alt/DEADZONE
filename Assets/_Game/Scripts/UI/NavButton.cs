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

        public void Configure(HudFeature newFeature, GameObject overlay, CanvasGroup group)
        {
            feature = newFeature;
            lockOverlay = overlay;
            canvasGroup = group;
            Refresh();
        }

        public void SetFeature(HudFeature newFeature)
        {
            feature = newFeature;
            Refresh();
        }

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(OnClicked);
            ApplyHudStyle();
            Refresh();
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

        private void OnClicked() => FeatureRouter.Open(feature);

        private void Refresh()
        {
            bool available = FeatureRouter.IsAvailable(feature);
            if (lockOverlay != null) lockOverlay.SetActive(!available);
            if (canvasGroup != null) canvasGroup.alpha = available ? 1f : 0.7f;
        }
    }
}

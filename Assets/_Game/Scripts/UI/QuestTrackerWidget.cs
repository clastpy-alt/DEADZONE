using System.Collections.Generic;
using Deadzone.Core;
using Deadzone.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// UI-006: a right-edge quest tracker showing the three most advanced active quests. Collapsed as a
    /// small tab, slides out on tap; a card opens the missions screen. Overlay canvas on the Base scene only.
    /// </summary>
    public sealed class QuestTrackerWidget : MonoBehaviour
    {
        private const string BaseScene = "Base";
        private const int MaxCards = 3;
        private const float SlideSpeed = 5f;

        private RectTransform panel;
        private TMP_Text tabLabel;
        private readonly List<Card> cards = new List<Card>(MaxCards);
        private bool open;
        private float tick;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure(scene);

        private static void Ensure(Scene scene)
        {
            if (scene.name != BaseScene || FindAnyObjectByType<QuestTrackerWidget>() != null) return;
            var go = new GameObject("QuestTrackerWidget", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(QuestTrackerWidget));
            SceneManager.MoveGameObjectToScene(go, scene);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            go.GetComponent<QuestTrackerWidget>().Build();
        }

        private void Build()
        {
            Image background = MilitaryPanel.NewImage("Panel", transform, UIColors.WithAlpha(UIColors.Background, 0.92f));
            background.raycastTarget = true;
            panel = background.rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1f, 0.5f);
            panel.sizeDelta = new Vector2(330f, 300f);
            panel.anchoredPosition = new Vector2(330f, 0f); // fully off-screen until opened

            var title = MilitaryPanel.NewText(panel, Loc.T("tracker.title"), 26, UIColors.Gold, TextAlignmentOptions.MidlineLeft);
            title.fontStyle = FontStyles.Bold;
            title.rectTransform.anchorMin = new Vector2(0.06f, 0.86f);
            title.rectTransform.anchorMax = new Vector2(0.94f, 0.98f);
            title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

            for (int i = 0; i < MaxCards; i++) cards.Add(Card.Create(panel, i));

            // Tab that stays visible on the screen edge.
            Image tab = MilitaryPanel.NewImage("Tab", transform, UIColors.WithAlpha(UIColors.Panel, 0.95f));
            tab.rectTransform.anchorMin = tab.rectTransform.anchorMax = tab.rectTransform.pivot = new Vector2(1f, 0.5f);
            tab.rectTransform.sizeDelta = new Vector2(80f, 160f); // matches the 80 dp touch-target floor in AspectRatioLayoutPlayModeTests
            tab.rectTransform.anchoredPosition = new Vector2(0f, 0f);
            tab.gameObject.AddComponent<Button>().onClick.AddListener(Toggle);

            tabLabel = MilitaryPanel.NewText(tab.transform, ">", 26, UIColors.Gold, TextAlignmentOptions.Center);
            tabLabel.raycastTarget = false;
            tabLabel.rectTransform.anchorMin = Vector2.zero;
            tabLabel.rectTransform.anchorMax = Vector2.one;
            tabLabel.rectTransform.offsetMin = tabLabel.rectTransform.offsetMax = Vector2.zero;
        }

        public void Toggle()
        {
            open = !open;
            if (tabLabel != null) tabLabel.text = open ? "<" : ">";
            if (open) Refresh();
        }

        private void Update()
        {
            float target = open ? 0f : panel.sizeDelta.x;
            if (AccessibilitySettings.ReduceMotion)
                panel.anchoredPosition = new Vector2(target, panel.anchoredPosition.y);
            else
            {
                Vector2 position = panel.anchoredPosition;
                position.x = Mathf.Lerp(position.x, target, Time.unscaledDeltaTime * SlideSpeed);
                panel.anchoredPosition = position;
            }

            tick -= Time.unscaledDeltaTime;
            if (tick > 0f) return;
            tick = 1f;
            if (open) Refresh();
        }

        /// <summary>Fills the cards with the three quests closest to completion (claimable first).</summary>
        private void Refresh()
        {
            QuestService service = Game.IsInitialized ? Game.Quests : null;
            var active = new List<QuestView>();
            if (service != null)
            {
                foreach (QuestDefinition definition in QuestCatalog.All)
                {
                    QuestView view = service.View(definition);
                    if (view.claimed || view.locked) continue;
                    active.Add(view);
                }
            }
            active.Sort((a, b) =>
            {
                if (a.Claimable != b.Claimable) return a.Claimable ? -1 : 1;
                float aRatio = a.definition.target <= 0 ? 1f : a.progress / (float)a.definition.target;
                float bRatio = b.definition.target <= 0 ? 1f : b.progress / (float)b.definition.target;
                return bRatio.CompareTo(aRatio);
            });

            for (int i = 0; i < MaxCards; i++)
            {
                if (i < active.Count) cards[i].Show(active[i]);
                else cards[i].Hide();
            }
        }

        private sealed class Card
        {
            private GameObject root;
            private TMP_Text name;
            private TMP_Text progress;

            public static Card Create(Transform parent, int index)
            {
                var card = new Card();
                Image background = MilitaryPanel.NewImage("Quest" + index, parent, UIColors.WithAlpha(UIColors.Silver, 0.10f));
                card.root = background.gameObject;
                var rect = background.rectTransform;
                rect.anchorMin = new Vector2(0.04f, 0.78f - index * 0.26f);
                rect.anchorMax = new Vector2(0.96f, 0.78f - index * 0.26f + 0.22f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var button = card.root.AddComponent<Button>();
                button.targetGraphic = background;
                button.onClick.AddListener(() => FeatureRouter.Open(HudFeature.Missions));

                card.name = MilitaryPanel.NewText(card.root.transform, "", 22, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft);
                card.name.fontStyle = FontStyles.Bold;
                card.name.raycastTarget = false;
                card.name.rectTransform.anchorMin = new Vector2(0.06f, 0.44f);
                card.name.rectTransform.anchorMax = new Vector2(0.94f, 0.96f);
                card.name.rectTransform.offsetMin = card.name.rectTransform.offsetMax = Vector2.zero;

                card.progress = MilitaryPanel.NewText(card.root.transform, "", 20, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft);
                card.progress.raycastTarget = false;
                card.progress.rectTransform.anchorMin = new Vector2(0.06f, 0.06f);
                card.progress.rectTransform.anchorMax = new Vector2(0.94f, 0.44f);
                card.progress.rectTransform.offsetMin = card.progress.rectTransform.offsetMax = Vector2.zero;

                card.root.SetActive(false);
                return card;
            }

            public void Show(QuestView view)
            {
                if (root == null) return;
                if (!root.activeSelf) root.SetActive(true);
                string title = Loc.Has(view.definition.nameKey) ? Loc.T(view.definition.nameKey) : view.definition.id;
                name.text = title;
                name.color = view.Claimable ? UIColors.Gold : UIColors.TextPrimary;
                progress.text = view.Claimable
                    ? Loc.T("tracker.claim")
                    : string.Format(Loc.T("tracker.progress"), System.Math.Min(view.progress, view.definition.target), view.definition.target);
            }

            public void Hide()
            {
                if (root != null && root.activeSelf) root.SetActive(false);
            }
        }
    }
}

using System;
using Deadzone.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.EditorTools
{
    internal static partial class UIPrefabGenerator
    {
        internal static void AddHeroProgression()
        {
            GenerateHeroesUi(false);
            GameObject root = PrefabUtility.LoadPrefabContents(HeroesPanelPath);
            try
            {
                HeroesPanel panel = root.GetComponent<HeroesPanel>();
                if (panel.HasProgressionView) return;
                var window = (RectTransform)root.transform.Find("Window");
                panel.BindProgression(BuildHeroProgression(window, (RectTransform)window.Find("ListView"),
                    (RectTransform)window.Find("DetailView")));
                if (PrefabUtility.SaveAsPrefabAsset(root, HeroesPanelPath) == null)
                    throw new InvalidOperationException("Could not save the hero progression view.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static HeroesPanel.ProgressionWidgets BuildHeroProgression(RectTransform window, RectTransform list, RectTransform detail)
        {
            var widgets = new HeroesPanel.ProgressionWidgets();
            widgets.recruitButton = UIFactory.CreateButton("RecruitButton", list, UIColors.MilitaryGreen, UIColors.Gold,
                "recruit.title", 36f, out _);
            Strip((RectTransform)widgets.recruitButton.transform, 0f, 0f, 0f, 72f);
            var heroViewport = (RectTransform)list.Find("Viewport");
            heroViewport.offsetMax = new Vector2(heroViewport.offsetMax.x, -90f);
            var emptyText = (RectTransform)list.Find("Empty");
            Strip(emptyText, 24f, 24f, 118f, 80f);

            widgets.progressionButton = UIFactory.CreateButton("ProgressionButton", detail, UIColors.MilitaryGreen,
                UIColors.Gold, "hero.progression", 32f, out _);
            Column((RectTransform)widgets.progressionButton.transform, 0.52f, 1f, 0f, 28f, 124f, 72f);

            RectTransform view = UIFactory.Rect("HeroProgression", window);
            UIFactory.Stretch(view);
            widgets.view = view.gameObject;
            widgets.backButton = UIFactory.CreateButton("BackButton", view, UIColors.Panel, UIColors.Silver, "heroes.back", 30f, out _);
            Column((RectTransform)widgets.backButton.transform, 0f, 0.24f, 24f, 12f, 124f, 72f);
            widgets.title = Body(view, "SectionTitle", 38f, 24f, TextAlignmentOptions.Left, UIColors.Gold, FontStyles.Bold);
            Column(widgets.title.rectTransform, 0.25f, 1f, 16f, 28f, 124f, 72f);
            widgets.summary = Body(view, "Summary", 34f, 23f, TextAlignmentOptions.Left, UIColors.TextPrimary, FontStyles.Bold);
            Strip(widgets.summary.rectTransform, 32f, 32f, 220f, 63f);
            GameObject progress = Instantiate(ProgressBarPath, view);
            widgets.progress = progress.GetComponent<ProgressBarView>();
            Strip((RectTransform)progress.transform, 32f, 32f, 294f, 40f);
            progress.SetActive(false);

            widgets.content = BuildScrollArea(view, "ProgressionScroll", true, out RectTransform scroll);
            UIFactory.Stretch(scroll);
            scroll.offsetMin = new Vector2(30f, 150f);
            scroll.offsetMax = new Vector2(-30f, -360f);
            widgets.scroll = scroll.GetComponent<ScrollRect>();
            widgets.scroll.movementType = ScrollRect.MovementType.Clamped;
            var layout = widgets.content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.spacing = 12f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            widgets.content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            widgets.textTemplate = Body(widgets.content, "ProgressionText", 32f, 22f, TextAlignmentOptions.MidlineLeft, UIColors.TextPrimary);
            widgets.textTemplate.margin = new Vector4(14f, 0f, 14f, 0f);
            widgets.textTemplate.gameObject.AddComponent<LayoutElement>();
            widgets.textTemplate.gameObject.SetActive(false);
            widgets.actionTemplate = UIFactory.CreateButton("ProgressionAction", widgets.content, UIColors.Panel, UIColors.Silver,
                "recruit.title", 32f, out _);
            StaticLabel(widgets.actionTemplate);
            widgets.actionTemplate.gameObject.AddComponent<LayoutElement>().preferredHeight = 80f;
            widgets.actionTemplate.gameObject.SetActive(false);
            widgets.view.SetActive(false);
            return widgets;
        }
    }
}

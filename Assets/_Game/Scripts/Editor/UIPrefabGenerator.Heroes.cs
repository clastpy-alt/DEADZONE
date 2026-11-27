using Deadzone.Core;
using Deadzone.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.EditorTools
{
    /// <summary>PHASE 03.1 hero window: list of heroes + detail view (stats, experience bar, abilities, level-up).</summary>
    internal static partial class UIPrefabGenerator
    {
        public const string HeroesPanelPath = EditorPaths.PrefabsUI + "/HeroesPanel.prefab";

        public static void GenerateHeroesUi(bool overwrite)
        {
            EditorPaths.EnsureFolder(EditorPaths.PrefabsUI);
            SavePrefab(HeroesPanelPath, overwrite, BuildHeroesPanel);
        }

        private static Image[] AddPips(Transform parent, float left, float top)
        {
            var pips = new Image[5];
            for (int i = 0; i < pips.Length; i++)
            {
                Image pip = UIFactory.Panel("Star" + i, parent, UIColors.Gold, false);
                UIFactory.Place(pip.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(left + i * 34f, -top), new Vector2(26f, 26f));
                pips[i] = pip;
            }
            return pips;
        }

        private static HeroRowView BuildHeroRow(Transform parent)
        {
            Image bg = UIFactory.Panel("HeroRow", parent, UIColors.Panel);
            UIFactory.AddOutline(bg, UIColors.WithAlpha(UIColors.Silver, 0.6f), 2f);
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            bg.gameObject.AddComponent<ButtonPressAnimator>();
            var element = bg.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 190f;
            element.minHeight = 190f;

            Image portrait = UIFactory.Panel("Portrait [PLACEHOLDER]", bg.transform, UIColors.MilitaryGreen, false);
            UIFactory.Place(portrait.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(150f, 150f));
            TextMeshProUGUI initials = UIFactory.Text("Initials", portrait.transform, "?", 84f, UIColors.WithAlpha(UIColors.TextPrimary, 0.85f), TextAlignmentOptions.Center, FontStyles.Bold);
            UIFactory.Stretch(initials.rectTransform);

            TextMeshProUGUI name = Body(bg.transform, "Name", 40f, 24f, TextAlignmentOptions.Left, UIColors.TextPrimary, FontStyles.Bold);
            Strip(name.rectTransform, 190f, 16f, 14f, 50f);
            TextMeshProUGUI heroClass = Body(bg.transform, "Class", 28f, 20f, TextAlignmentOptions.Left, UIColors.TextSecondary);
            Strip(heroClass.rectTransform, 190f, 16f, 66f, 40f);
            TextMeshProUGUI level = Body(bg.transform, "LevelPower", 28f, 18f, TextAlignmentOptions.Left, UIColors.TextPrimary);
            Strip(level.rectTransform, 190f, 16f, 108f, 40f);
            Image[] pips = AddPips(bg.transform, 190f, 152f);

            var row = bg.gameObject.AddComponent<HeroRowView>();
            row.Bind(button, portrait, initials, name, heroClass, level, pips);
            return row;
        }

        private static GameObject BuildHeroesPanel()
        {
            GameObject root = BuildPopupRoot("HeroesPanel", new Vector2(960f, 1500f), out UIPanel panel, out RectTransform window, out Button dim);
            var w = new HeroesPanel.Widgets { panel = panel, dimButton = dim };

            TextMeshProUGUI title = AddTitle(window, Loc.T("heroes.title"));
            title.gameObject.AddComponent<LocalizedText>().SetKey("heroes.title");
            w.closeButton = AddBottomButton(window, "CloseButton", "popup.close", UIColors.Panel, UIColors.Silver, 0.5f, 0.6f);

            // ---- list view
            RectTransform list = UIFactory.Rect("ListView", window);
            UIFactory.Stretch(list);
            list.offsetMin = new Vector2(24f, 150f);
            list.offsetMax = new Vector2(-24f, -124f);
            w.listView = list.gameObject;

            Image viewport = UIFactory.Panel("Viewport", list, new Color(0f, 0f, 0f, 0.01f), true);
            UIFactory.Stretch(viewport.rectTransform);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UIFactory.Rect("Content", viewport.transform);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 16f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = list.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;

            w.rowContainer = content;
            w.rowTemplate = BuildHeroRow(content);
            w.rowTemplate.gameObject.SetActive(false);
            w.emptyText = Body(list, "Empty", 32f, 20f, TextAlignmentOptions.Center, UIColors.TextSecondary);
            w.emptyText.text = Loc.T("heroes.empty");
            w.emptyText.gameObject.AddComponent<LocalizedText>().SetKey("heroes.empty");
            Strip(w.emptyText.rectTransform, 24f, 24f, 40f, 80f);
            w.emptyText.gameObject.SetActive(false);

            // ---- detail view
            RectTransform detail = UIFactory.Rect("DetailView", window);
            UIFactory.Stretch(detail);
            w.detailView = detail.gameObject;

            w.backButton = UIFactory.CreateButton("BackButton", detail, UIColors.Panel, UIColors.Silver, "heroes.back", 30f, out _);
            UIFactory.Place((RectTransform)w.backButton.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -124f), new Vector2(200f, 72f));

            w.portrait = UIFactory.Panel("Portrait [PLACEHOLDER]", detail, UIColors.MilitaryGreen, false);
            UIFactory.AddOutline(w.portrait, UIColors.Gold, 3f);
            UIFactory.Place(w.portrait.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -210f), new Vector2(200f, 200f));
            w.initials = UIFactory.Text("Initials", w.portrait.transform, "?", 120f, UIColors.WithAlpha(UIColors.TextPrimary, 0.85f), TextAlignmentOptions.Center, FontStyles.Bold);
            UIFactory.Stretch(w.initials.rectTransform);

            w.nameText = Body(detail, "Name", 46f, 26f, TextAlignmentOptions.Left, UIColors.TextPrimary, FontStyles.Bold);
            Strip(w.nameText.rectTransform, 250f, 28f, 206f, 58f);
            w.classText = Body(detail, "Class", 30f, 20f, TextAlignmentOptions.Left, UIColors.TextSecondary);
            Strip(w.classText.rectTransform, 250f, 28f, 266f, 42f);
            w.starPips = AddPips(detail, 250f, 318f);
            w.levelText = Body(detail, "LevelPower", 30f, 18f, TextAlignmentOptions.Left, UIColors.TextPrimary, FontStyles.Bold);
            Strip(w.levelText.rectTransform, 250f, 28f, 356f, 46f);

            w.descriptionText = Body(detail, "Description", 26f, 18f, TextAlignmentOptions.TopLeft, UIColors.TextSecondary);
            Strip(w.descriptionText.rectTransform, 28f, 28f, 420f, 76f);

            GameObject bar = Instantiate(ProgressBarPath, detail);
            var barRect = (RectTransform)bar.transform;
            barRect.anchorMin = new Vector2(0f, 1f);
            barRect.anchorMax = new Vector2(1f, 1f);
            barRect.pivot = new Vector2(0.5f, 1f);
            barRect.offsetMin = new Vector2(28f, -552f);
            barRect.offsetMax = new Vector2(-28f, -508f);
            w.xpBar = bar.GetComponent<ProgressBarView>();

            w.statsText = Body(detail, "Stats", 30f, 20f, TextAlignmentOptions.TopLeft, UIColors.TextPrimary);
            Strip(w.statsText.rectTransform, 28f, 28f, 568f, 170f);
            BuildEquipmentSlots(detail, w);
            w.abilitiesText = Body(detail, "Abilities", 24f, 16f, TextAlignmentOptions.TopLeft, UIColors.TextPrimary);
            Strip(w.abilitiesText.rectTransform, 28f, 28f, 898f, 220f);
            w.costText = Body(detail, "Cost", 26f, 16f, TextAlignmentOptions.TopLeft, UIColors.TextPrimary);
            Strip(w.costText.rectTransform, 28f, 28f, 1122f, 72f);
            w.reasonText = Body(detail, "Reason", 26f, 16f, TextAlignmentOptions.Center, UIColors.Danger, FontStyles.Bold);
            Strip(w.reasonText.rectTransform, 28f, 28f, 1196f, 38f);

            w.trainButton = UIFactory.CreateButton("TrainButton", detail, UIColors.Panel, UIColors.Silver, "heroes.xpbook", 34f, out TextMeshProUGUI trainLabel);
            w.trainLabel = trainLabel;
            Column((RectTransform)w.trainButton.transform, 0f, 0.4f, 28f, 8f, 1240f, 90f);
            StaticLabel(w.trainButton);
            w.levelUpButton = UIFactory.CreateButton("LevelUpButton", detail, UIColors.MilitaryGreen, UIColors.Gold, "heroes.levelup", 34f, out TextMeshProUGUI levelUpLabel);
            w.levelUpLabel = levelUpLabel;
            Column((RectTransform)w.levelUpButton.transform, 0.4f, 1f, 8f, 28f, 1240f, 90f);
            StaticLabel(w.levelUpButton);
            w.detailView.SetActive(false);

            BuildEquipmentView(window, w.equip);
            w.equip.view.SetActive(false);

            var view = root.AddComponent<HeroesPanel>();
            view.Bind(w);
            view.BindProgression(BuildHeroProgression(window, list, detail));
            return root;
        }
    }
}

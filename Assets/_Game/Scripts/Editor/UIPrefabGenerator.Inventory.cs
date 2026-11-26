using Deadzone.Core;
using Deadzone.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.EditorTools
{
    /// <summary>PHASE 03.2 inventory window: category filter + item grid, and the item detail view (target, quantity, Use).</summary>
    internal static partial class UIPrefabGenerator
    {
        public const string InventoryPanelPath = EditorPaths.PrefabsUI + "/InventoryPanel.prefab";

        public static void GenerateInventoryUi(bool overwrite)
        {
            EditorPaths.EnsureFolder(EditorPaths.PrefabsUI);
            SavePrefab(InventoryPanelPath, overwrite, BuildInventoryPanel);
        }

        /// <summary>A masked scroll area; returns the content rectangle. Vertical content stretches in width, horizontal content in height.</summary>
        private static RectTransform BuildScrollArea(Transform parent, string name, bool vertical, out RectTransform root)
        {
            root = UIFactory.Rect(name, parent);
            Image viewport = UIFactory.Panel("Viewport", root, new Color(0f, 0f, 0f, 0.01f), true);
            UIFactory.Stretch(viewport.rectTransform);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UIFactory.Rect("Content", viewport.transform);
            if (vertical)
            {
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
            }
            else
            {
                content.anchorMin = new Vector2(0f, 0f);
                content.anchorMax = new Vector2(0f, 1f);
                content.pivot = new Vector2(0f, 0.5f);
            }
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            var scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            scroll.horizontal = !vertical;
            scroll.vertical = vertical;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            return content;
        }

        private static InventoryCardView BuildItemCard(Transform parent)
        {
            Image bg = UIFactory.Panel("ItemCard", parent, UIColors.Panel);
            UIFactory.AddOutline(bg, UIColors.Silver, 2f);
            Outline frame = bg.GetComponent<Outline>();
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            bg.gameObject.AddComponent<ButtonPressAnimator>();
            var group = bg.gameObject.AddComponent<CanvasGroup>();

            Image icon = UIFactory.Panel("Icon", bg.transform, Color.white, false);
            UIFactory.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(120f, 120f));
            TextMeshProUGUI letter = UIFactory.Text("Letter", bg.transform, "?", 90f, UIColors.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            UIFactory.Place(letter.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(120f, 120f));

            TextMeshProUGUI name = Body(bg.transform, "Name", 26f, 16f, TextAlignmentOptions.Top, UIColors.TextPrimary, FontStyles.Bold);
            Strip(name.rectTransform, 10f, 10f, 146f, 84f);
            TextMeshProUGUI amount = Body(bg.transform, "Amount", 34f, 20f, TextAlignmentOptions.Center, UIColors.Gold, FontStyles.Bold);
            Strip(amount.rectTransform, 10f, 10f, 232f, 46f);

            Image stripe = UIFactory.Panel("RarityStripe", bg.transform, UIColors.Silver, false);
            stripe.rectTransform.anchorMin = new Vector2(0f, 0f);
            stripe.rectTransform.anchorMax = new Vector2(1f, 0f);
            stripe.rectTransform.pivot = new Vector2(0.5f, 0f);
            stripe.rectTransform.offsetMin = new Vector2(0f, 0f);
            stripe.rectTransform.offsetMax = new Vector2(0f, 10f);

            var view = bg.gameObject.AddComponent<InventoryCardView>();
            view.Bind(button, bg, frame, icon, letter, name, amount, stripe, group);
            return view;
        }

        private static Button BuildChip(Transform parent, string name, float width, float height, float fontSize)
        {
            Button chip = UIFactory.CreateButton(name, parent, UIColors.Panel, UIColors.Silver, "inventory.all", fontSize, out _);
            StaticLabel(chip);
            var element = chip.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.minWidth = width;
            element.preferredHeight = height;
            element.minHeight = height;
            return chip;
        }

        private static GameObject BuildInventoryPanel()
        {
            GameObject root = BuildPopupRoot("InventoryPanel", new Vector2(960f, 1500f), out UIPanel panel, out RectTransform window, out Button dim);
            var w = new InventoryPanel.Widgets { panel = panel, dimButton = dim };

            TextMeshProUGUI title = AddTitle(window, Loc.T("inventory.title"));
            title.gameObject.AddComponent<LocalizedText>().SetKey("inventory.title");
            w.closeButton = AddBottomButton(window, "CloseButton", "popup.close", UIColors.Panel, UIColors.Silver, 0.5f, 0.6f);

            // ---- list view: filter strip + grid
            RectTransform list = UIFactory.Rect("ListView", window);
            UIFactory.Stretch(list);
            list.offsetMin = new Vector2(24f, 150f);
            list.offsetMax = new Vector2(-24f, -124f);
            w.listView = list.gameObject;

            RectTransform filterContent = BuildScrollArea(list, "FilterScroll", false, out RectTransform filterRoot);
            Strip(filterRoot, 0f, 0f, 0f, 72f);
            var filterLayout = filterContent.gameObject.AddComponent<HorizontalLayoutGroup>();
            filterLayout.spacing = 12f;
            filterLayout.childControlWidth = true;
            filterLayout.childControlHeight = true;
            filterLayout.childForceExpandWidth = false;
            filterLayout.childForceExpandHeight = true;
            filterContent.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            w.filterContainer = filterContent;
            w.filterTemplate = BuildChip(filterContent, "FilterChip", 230f, 64f, 26f);
            w.filterTemplate.gameObject.SetActive(false);

            RectTransform gridContent = BuildScrollArea(list, "GridScroll", true, out RectTransform gridRoot);
            gridRoot.anchorMin = Vector2.zero;
            gridRoot.anchorMax = Vector2.one;
            gridRoot.offsetMin = Vector2.zero;
            gridRoot.offsetMax = new Vector2(0f, -88f);
            var grid = gridContent.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(288f, 300f);
            grid.spacing = new Vector2(16f, 16f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            gridContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            w.gridContainer = gridContent;
            w.cardTemplate = BuildItemCard(gridContent);
            w.cardTemplate.gameObject.SetActive(false);
            w.emptyText = Body(list, "Empty", 32f, 20f, TextAlignmentOptions.Center, UIColors.TextSecondary);
            w.emptyText.text = Loc.T("inventory.empty");
            w.emptyText.gameObject.AddComponent<LocalizedText>().SetKey("inventory.empty");
            Strip(w.emptyText.rectTransform, 24f, 24f, 200f, 80f);
            w.emptyText.gameObject.SetActive(false);

            // ---- detail view
            RectTransform detail = UIFactory.Rect("DetailView", window);
            UIFactory.Stretch(detail);
            w.detailView = detail.gameObject;

            w.backButton = UIFactory.CreateButton("BackButton", detail, UIColors.Panel, UIColors.Silver, "inventory.back", 30f, out _);
            UIFactory.Place((RectTransform)w.backButton.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -124f), new Vector2(200f, 72f));

            w.icon = UIFactory.Panel("Icon", detail, Color.white, false);
            UIFactory.Place(w.icon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -210f), new Vector2(200f, 200f));
            w.iconLetter = UIFactory.Text("Letter", detail, "?", 130f, UIColors.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            UIFactory.Place(w.iconLetter.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -210f), new Vector2(200f, 200f));

            w.nameText = Body(detail, "Name", 44f, 24f, TextAlignmentOptions.Left, UIColors.TextPrimary, FontStyles.Bold);
            Strip(w.nameText.rectTransform, 250f, 28f, 206f, 96f);
            w.metaText = Body(detail, "Meta", 28f, 18f, TextAlignmentOptions.Left, UIColors.TextSecondary);
            Strip(w.metaText.rectTransform, 250f, 28f, 308f, 44f);
            w.ownedText = Body(detail, "Owned", 32f, 20f, TextAlignmentOptions.Left, UIColors.Gold, FontStyles.Bold);
            Strip(w.ownedText.rectTransform, 250f, 28f, 358f, 52f);
            w.descriptionText = Body(detail, "Description", 28f, 18f, TextAlignmentOptions.TopLeft, UIColors.TextSecondary);
            Strip(w.descriptionText.rectTransform, 28f, 28f, 430f, 100f);

            w.targetLabel = Body(detail, "TargetLabel", 28f, 18f, TextAlignmentOptions.Left, UIColors.TextPrimary, FontStyles.Bold);
            Strip(w.targetLabel.rectTransform, 28f, 28f, 540f, 40f);
            RectTransform targetContent = BuildScrollArea(detail, "TargetScroll", true, out RectTransform targetRoot);
            Strip(targetRoot, 28f, 28f, 586f, 340f);
            var targetLayout = targetContent.gameObject.AddComponent<VerticalLayoutGroup>();
            targetLayout.spacing = 10f;
            targetLayout.childControlWidth = true;
            targetLayout.childControlHeight = true;
            targetLayout.childForceExpandWidth = true;
            targetLayout.childForceExpandHeight = false;
            targetContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            w.targetContainer = targetContent;
            w.targetArea = targetRoot.gameObject;
            w.targetTemplate = UIFactory.CreateButton("TargetButton", targetContent, UIColors.Panel, UIColors.Silver, "inventory.target", 28f, out _);
            StaticLabel(w.targetTemplate);
            var targetElement = w.targetTemplate.gameObject.AddComponent<LayoutElement>();
            targetElement.preferredHeight = 64f;
            targetElement.minHeight = 64f;
            w.targetTemplate.gameObject.SetActive(false);

            // Quantity row: [-]  n  [+]  [MAX]
            RectTransform row = UIFactory.Rect("QuantityRow", detail);
            Strip(row, 28f, 28f, 950f, 90f);
            w.minusButton = UIFactory.CreateButton("MinusButton", row, UIColors.Panel, UIColors.Silver, "inventory.max", 44f, out TextMeshProUGUI minusLabel);
            minusLabel.text = "−";
            Column((RectTransform)w.minusButton.transform, 0.06f, 0.20f, 0f, 0f, 0f, 90f);
            StaticLabel(w.minusButton);
            w.quantityText = Body(row, "Quantity", 48f, 24f, TextAlignmentOptions.Center, UIColors.TextPrimary, FontStyles.Bold);
            Column(w.quantityText.rectTransform, 0.22f, 0.44f, 0f, 0f, 0f, 90f);
            w.plusButton = UIFactory.CreateButton("PlusButton", row, UIColors.Panel, UIColors.Silver, "inventory.max", 44f, out TextMeshProUGUI plusLabel);
            plusLabel.text = "+";
            Column((RectTransform)w.plusButton.transform, 0.46f, 0.60f, 0f, 0f, 0f, 90f);
            StaticLabel(w.plusButton);
            w.maxButton = UIFactory.CreateButton("MaxButton", row, UIColors.Panel, UIColors.Gold, "inventory.max", 32f, out _);
            Column((RectTransform)w.maxButton.transform, 0.64f, 0.94f, 0f, 0f, 0f, 90f);

            w.reasonText = Body(detail, "Reason", 28f, 18f, TextAlignmentOptions.Center, UIColors.Danger, FontStyles.Bold);
            Strip(w.reasonText.rectTransform, 28f, 28f, 1058f, 56f);

            w.useButton = UIFactory.CreateButton("UseButton", detail, UIColors.MilitaryGreen, UIColors.Gold, "inventory.use", 38f, out TextMeshProUGUI useLabel);
            w.useLabel = useLabel;
            Strip((RectTransform)w.useButton.transform, 28f, 28f, 1130f, 110f);
            StaticLabel(w.useButton);
            w.detailView.SetActive(false);

            var view = root.AddComponent<InventoryPanel>();
            view.Bind(w);
            return root;
        }
    }
}

using Deadzone.Core;
using Deadzone.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.EditorTools
{
    /// <summary>PHASE 03.3 parts of the hero window: the six equipment slots on the detail screen and the equipment view.</summary>
    internal static partial class UIPrefabGenerator
    {
        private const float SlotSize = 142f;
        private const float SlotGap = 10f;

        private static void BuildEquipmentSlots(RectTransform detail, HeroesPanel.Widgets w)
        {
            w.slotsHeader = Body(detail, "EquipmentHeader", 24f, 16f, TextAlignmentOptions.Left, UIColors.Gold, FontStyles.Bold);
            w.slotsHeader.text = Loc.T("equip.header");
            Strip(w.slotsHeader.rectTransform, 28f, 28f, 742f, 28f);

            w.slotViews = new EquipmentSlotView[6];
            for (int i = 0; i < 6; i++)
            {
                Image bg = UIFactory.Panel("Slot" + i, detail, UIColors.Panel);
                UIFactory.Place(bg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(28f + i * (SlotSize + SlotGap), -772f), new Vector2(SlotSize, 120f));
                UIFactory.AddOutline(bg, UIColors.WithAlpha(UIColors.Silver, 0.5f), 2f);
                Outline frame = bg.GetComponent<Outline>();
                var button = bg.gameObject.AddComponent<Button>();
                button.targetGraphic = bg;
                bg.gameObject.AddComponent<ButtonPressAnimator>();

                TextMeshProUGUI name = Body(bg.transform, "SlotName", 20f, 12f, TextAlignmentOptions.Center, UIColors.TextSecondary);
                Strip(name.rectTransform, 4f, 4f, 4f, 26f);
                Image icon = UIFactory.Panel("Icon", bg.transform, Color.white, false);
                UIFactory.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(58f, 58f));
                icon.enabled = false;
                TextMeshProUGUI letter = UIFactory.Text("Letter [PLACEHOLDER]", bg.transform, "+", 52f, UIColors.TextSecondary, TextAlignmentOptions.Center, FontStyles.Bold);
                UIFactory.Place(letter.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(SlotSize - 8f, 60f));
                TextMeshProUGUI level = Body(bg.transform, "Level", 20f, 12f, TextAlignmentOptions.Center, UIColors.TextPrimary);
                Strip(level.rectTransform, 4f, 4f, 92f, 24f);

                var view = bg.gameObject.AddComponent<EquipmentSlotView>();
                view.Bind(button, frame, icon, letter, name, level);
                w.slotViews[i] = view;
            }
        }

        private static void BuildEquipmentView(RectTransform window, HeroesPanel.EquipmentWidgets e)
        {
            RectTransform view = UIFactory.Rect("EquipmentView", window);
            UIFactory.Stretch(view);
            e.view = view.gameObject;

            e.backButton = UIFactory.CreateButton("EquipBackButton", view, UIColors.Panel, UIColors.Silver, "equip.back", 30f, out _);
            UIFactory.Place((RectTransform)e.backButton.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -124f), new Vector2(200f, 72f));
            e.titleText = Body(view, "EquipTitle", 38f, 22f, TextAlignmentOptions.Left, UIColors.TextPrimary, FontStyles.Bold);
            Strip(e.titleText.rectTransform, 250f, 28f, 132f, 60f);

            // candidate list
            RectTransform list = UIFactory.Rect("EquipList", view);
            list.anchorMin = new Vector2(0f, 1f);
            list.anchorMax = new Vector2(1f, 1f);
            list.pivot = new Vector2(0.5f, 1f);
            list.offsetMin = new Vector2(24f, -740f);
            list.offsetMax = new Vector2(-24f, -214f);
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
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = list.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            e.rowContainer = content;
            e.rowTemplate = BuildEquipmentRow(content);
            e.rowTemplate.gameObject.SetActive(false);
            e.emptyText = Body(list, "Empty", 30f, 18f, TextAlignmentOptions.Center, UIColors.TextSecondary);
            Strip(e.emptyText.rectTransform, 24f, 24f, 40f, 80f);
            e.emptyText.gameObject.SetActive(false);

            // comparison, cost, reason, buttons
            e.compareText = Body(view, "Compare", 28f, 18f, TextAlignmentOptions.TopLeft, UIColors.TextPrimary);
            Strip(e.compareText.rectTransform, 28f, 28f, 752f, 300f);
            e.costText = Body(view, "Cost", 26f, 16f, TextAlignmentOptions.TopLeft, UIColors.TextPrimary);
            Strip(e.costText.rectTransform, 28f, 28f, 1060f, 76f);
            e.reasonText = Body(view, "Reason", 26f, 16f, TextAlignmentOptions.Center, UIColors.Danger, FontStyles.Bold);
            Strip(e.reasonText.rectTransform, 28f, 28f, 1140f, 60f);

            e.equipButton = UIFactory.CreateButton("EquipButton", view, UIColors.MilitaryGreen, UIColors.Gold, "equip.equip", 32f, out TextMeshProUGUI equipLabel);
            e.equipLabel = equipLabel;
            Column((RectTransform)e.equipButton.transform, 0f, 0.34f, 28f, 6f, 1210f, 100f);
            StaticLabel(e.equipButton);
            e.unequipButton = UIFactory.CreateButton("UnequipButton", view, UIColors.Panel, UIColors.Silver, "equip.unequip", 32f, out TextMeshProUGUI unequipLabel);
            e.unequipLabel = unequipLabel;
            Column((RectTransform)e.unequipButton.transform, 0.34f, 0.67f, 6f, 6f, 1210f, 100f);
            StaticLabel(e.unequipButton);
            e.upgradeButton = UIFactory.CreateButton("UpgradeButton", view, UIColors.MilitaryGreen, UIColors.Gold, "equip.upgrade", 32f, out TextMeshProUGUI upgradeLabel);
            e.upgradeLabel = upgradeLabel;
            Column((RectTransform)e.upgradeButton.transform, 0.67f, 1f, 6f, 28f, 1210f, 100f);
            StaticLabel(e.upgradeButton);
        }

        private static EquipmentRowView BuildEquipmentRow(Transform parent)
        {
            Image bg = UIFactory.Panel("EquipRow", parent, UIColors.Panel);
            UIFactory.AddOutline(bg, UIColors.WithAlpha(UIColors.Silver, 0.6f), 2f);
            Outline frame = bg.GetComponent<Outline>();
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            bg.gameObject.AddComponent<ButtonPressAnimator>();
            var element = bg.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 140f;
            element.minHeight = 140f;

            Image iconBg = UIFactory.Panel("IconBox", bg.transform, UIColors.Background, false);
            UIFactory.Place(iconBg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(110f, 110f));
            Image icon = UIFactory.Panel("Icon", iconBg.transform, Color.white, false);
            UIFactory.Stretch(icon.rectTransform);
            icon.enabled = false;
            TextMeshProUGUI letter = UIFactory.Text("Letter [PLACEHOLDER]", iconBg.transform, "?", 70f, UIColors.TextSecondary, TextAlignmentOptions.Center, FontStyles.Bold);
            UIFactory.Stretch(letter.rectTransform);

            TextMeshProUGUI name = Body(bg.transform, "Name", 32f, 20f, TextAlignmentOptions.Left, UIColors.TextPrimary, FontStyles.Bold);
            Strip(name.rectTransform, 142f, 12f, 10f, 42f);
            TextMeshProUGUI info = Body(bg.transform, "Info", 22f, 14f, TextAlignmentOptions.Left, UIColors.TextSecondary);
            Strip(info.rectTransform, 142f, 12f, 56f, 32f);
            TextMeshProUGUI bonus = Body(bg.transform, "Bonus", 22f, 14f, TextAlignmentOptions.Left, UIColors.TextPrimary);
            Strip(bonus.rectTransform, 142f, 12f, 92f, 38f);

            var row = bg.gameObject.AddComponent<EquipmentRowView>();
            row.Bind(button, bg, frame, icon, letter, name, info, bonus);
            return row;
        }
    }
}

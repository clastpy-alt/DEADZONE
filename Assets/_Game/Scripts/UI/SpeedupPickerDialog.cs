using System.Collections.Generic;
using Deadzone.Core;
using Deadzone.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// UI-007: picks a speed-up item from the inventory for a running queue (construction, research,
    /// training or any queue with the general speed-ups). Code-only overlay; all rules stay in InventoryService.
    /// </summary>
    public static class SpeedupPickerDialog
    {
        private static GameObject root;

        /// <summary>Opens the picker. targetId follows InventoryService: a building id, "research", or a training job id.</summary>
        public static void Open(ItemTargetKind kind, string targetId)
        {
            if (!Game.IsInitialized || Game.Inventory == null) return;
            Close();

            var canvasGo = new GameObject("[SpeedupPicker]", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 590; // above panels, below the summary sheet
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            root = canvasGo;

            var dim = NewImage(canvasGo.transform, new Color(0f, 0f, 0f, 0.6f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            dim.gameObject.AddComponent<Button>().onClick.AddListener(Close);

            RectTransform card = NewRect(canvasGo.transform);
            card.anchorMin = new Vector2(0.05f, 0.18f);
            card.anchorMax = new Vector2(0.95f, 0.82f);
            card.offsetMin = card.offsetMax = Vector2.zero;
            var bg = card.gameObject.AddComponent<Image>();
            bg.color = new Color(0.09f, 0.10f, 0.11f, 0.98f);

            NewLabel(card, Loc.T("speedup.picker.title"), 34, new Color(0.86f, 0.70f, 0.36f, 1f), FontStyles.Bold,
                new Vector2(0.04f, 0.88f), new Vector2(0.80f, 0.98f));

            var close = NewButton(card, Loc.T("popup.close"), new Vector2(0.78f, 0.88f), new Vector2(0.96f, 0.98f));
            close.onClick.AddListener(Close);

            List<ItemDefinition> items = PickableItems(kind);
            if (items.Count == 0)
            {
                NewLabel(card, Loc.T("speedup.picker.empty"), 28, Color.white, FontStyles.Normal,
                    new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.82f));
                return;
            }

            float top = 0.83f;
            float height = 0.11f;
            for (int i = 0; i < items.Count && i < 6; i++)
            {
                ItemDefinition item = items[i];
                float y1 = top - i * (height + 0.015f);
                float y0 = y1 - height;
                string useTarget = TargetFor(item, kind, targetId);

                var row = NewImage(card, new Color(1f, 1f, 1f, 0.05f));
                row.rectTransform.anchorMin = new Vector2(0.04f, y0);
                row.rectTransform.anchorMax = new Vector2(0.96f, y1);
                row.rectTransform.offsetMin = row.rectTransform.offsetMax = Vector2.zero;

                NewLabel((RectTransform)row.transform, item.GetName(), 26, Color.white, FontStyles.Bold,
                    new Vector2(0.04f, 0.42f), new Vector2(0.72f, 0.94f));
                NewLabel((RectTransform)row.transform, Loc.T("inventory.owned").Replace("{0}", Game.Inventory.Count(item.itemId).ToString()),
                    22, new Color(0.75f, 0.77f, 0.80f, 1f), FontStyles.Normal, new Vector2(0.04f, 0.06f), new Vector2(0.72f, 0.42f));

                var use = NewButton((RectTransform)row.transform, Loc.T("inventory.use"), new Vector2(0.74f, 0.16f), new Vector2(0.96f, 0.84f));
                ItemDefinition captured = item;
                string capturedTarget = useTarget;
                use.onClick.AddListener(() =>
                {
                    ItemUseOutcome outcome = Game.Inventory.TryUse(captured.itemId, 1, capturedTarget);
                    if (outcome.Success) { Deadzone.Audio.SoundService.PlayUi("ui.use"); ToastView.Show(string.Format(Loc.T("speedup.picker.used"), captured.GetName())); }
                    else ToastView.Warn(Loc.T("inventory.toast.failed"));
                    Close();
                });
            }
        }

        /// <summary>Owned items usable for the queue, smallest first: category items, then general ones.</summary>
        public static List<ItemDefinition> PickableItems(ItemTargetKind kind)
        {
            var list = new List<ItemDefinition>();
            if (Game.ItemDb == null || Game.Inventory == null) return list;
            ItemEffect wanted = kind == ItemTargetKind.Construction ? ItemEffect.ConstructionSpeedup
                : kind == ItemTargetKind.Research ? ItemEffect.ResearchSpeedup
                : kind == ItemTargetKind.Training ? ItemEffect.TrainingSpeedup
                : kind == ItemTargetKind.March ? ItemEffect.GeneralSpeedup
                : ItemEffect.GeneralSpeedup;
            foreach (ItemDefinition item in Game.ItemDb.definitions)
            {
                if (item == null || Game.Inventory.Count(item.itemId) <= 0) continue;
                if (item.effect != wanted && item.effect != ItemEffect.GeneralSpeedup) continue;
                list.Add(item);
            }
            list.Sort((a, b) =>
            {
                bool aGeneral = a.effect == ItemEffect.GeneralSpeedup;
                bool bGeneral = b.effect == ItemEffect.GeneralSpeedup;
                if (aGeneral != bGeneral) return aGeneral ? 1 : -1; // general speed-ups listed last: they fit every queue
                return a.effectValue.CompareTo(b.effectValue);
            });
            return list;
        }

        /// <summary>General speed-ups must say which queue they shorten; category items use the plain target (research is a singleton).</summary>
        public static string TargetFor(ItemDefinition item, ItemTargetKind kind, string targetId)
        {
            if (kind == ItemTargetKind.Research) return "research";
            if (kind == ItemTargetKind.March) return "march:" + targetId;
            if (item == null || item.effect != ItemEffect.GeneralSpeedup) return targetId;
            switch (kind)
            {
                case ItemTargetKind.Construction: return "construction:" + targetId;
                case ItemTargetKind.Research: return "research";
                case ItemTargetKind.Training: return string.IsNullOrEmpty(targetId) ? string.Empty : "training:" + targetId;
                default: return targetId;
            }
        }

        public static void Close()
        {
            if (root != null) Object.Destroy(root);
            root = null;
        }

        // ------------------------------------------------------------------ helpers

        private static RectTransform NewRect(Transform parent)
        {
            var go = new GameObject("Rect", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static Image NewImage(Transform parent, Color color)
        {
            var go = new GameObject("Image", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text NewLabel(RectTransform parent, string text, float size, Color color, FontStyles style,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.fontStyle = style;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * 0.6f;
            label.fontSizeMax = size;
            label.raycastTarget = false;
            return label;
        }

        private static Button NewButton(RectTransform parent, string text, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0.20f, 0.22f, 0.24f, 1f);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var labelRect = (RectTransform)labelGo.transform;
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            var label = labelGo.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = 24f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.raycastTarget = false;
            return go.GetComponent<Button>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}

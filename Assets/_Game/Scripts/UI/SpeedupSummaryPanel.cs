using System.Collections.Generic;
using Deadzone.Core;
using Deadzone.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// Envanterin sağ altında "HIZLANDIRMA" düğmesiyle açılan yarım ekran alt panel.
    /// Her hızlandırıcı kategorisinin toplam süresini, örneğin "2g 18s 5dk" biçiminde gösterir.
    /// Kod tabanlı (prefab yok). InventoryPanel.Open() çağrıldığında otomatik oluşturulur.
    /// </summary>
    public sealed class SpeedupSummaryPanel : MonoBehaviour
    {
        private static SpeedupSummaryPanel instance;
        private RectTransform root;
        private bool visible;

        // ---- row references to update when inventory changes
        private TMP_Text totalGeneral, totalConstruction, totalResearch, totalTraining;

        // ------------------------------------------------------------------ singleton

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { instance = null; }

        /// <summary>Ensures the panel exists in the scene (call from InventoryPanel.OnEnable).</summary>
        public static SpeedupSummaryPanel EnsureExists()
        {
            if (instance != null) return instance;
            var go = new GameObject("[SpeedupSummaryPanel]", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 580;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            instance = go.AddComponent<SpeedupSummaryPanel>();
            instance.Build();
            return instance;
        }

        public static void Toggle()
        {
            if (instance == null) return;
            if (instance.visible) instance.Hide();
            else instance.Show();
        }

        // ------------------------------------------------------------------ show / hide

        public void Show()
        {
            if (root == null) return;
            Refresh();
            root.gameObject.SetActive(true);
            visible = true;
        }

        public void Hide()
        {
            if (root != null) root.gameObject.SetActive(false);
            visible = false;
        }

        private void OnEnable()
        {
            GameEvents.InventoryChanged += OnInventoryChanged;
            GameEvents.LanguageChanged += OnLanguageChanged;
        }

        private void OnDisable()
        {
            GameEvents.InventoryChanged -= OnInventoryChanged;
            GameEvents.LanguageChanged -= OnLanguageChanged;
        }

        private void OnInventoryChanged() { if (visible) Refresh(); }
        private void OnLanguageChanged() { if (visible) Refresh(); }

        // ------------------------------------------------------------------ build

        private void Build()
        {
            // Dim background
            var dim = NewImage("Dim", transform, new Color(0, 0, 0, 0.55f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            dim.gameObject.AddComponent<Button>().onClick.AddListener(Hide);

            // Panel card: bottom-half of screen
            root = NewRect("Panel", transform);
            root.anchorMin = new Vector2(0f, 0f);
            root.anchorMax = new Vector2(1f, 0.56f);
            root.offsetMin = root.offsetMax = Vector2.zero;

            var bg = NewImage("Bg", root, new Color(0.08f, 0.09f, 0.10f, 0.98f));
            Stretch(bg.rectTransform);

            // Header accent line
            var accent = NewImage("Accent", root, new Color(0.86f, 0.70f, 0.36f, 1f));
            accent.rectTransform.anchorMin = new Vector2(0, 1);
            accent.rectTransform.anchorMax = new Vector2(1, 1);
            accent.rectTransform.offsetMin = new Vector2(0, -4);
            accent.rectTransform.offsetMax = Vector2.zero;

            // ---- Eşya / Items header
            NewLabel("HeaderLeft", root, Loc.T("inventory.title"), 32, new Color(0.86f, 0.70f, 0.36f, 1f), FontStyles.Bold,
                new Vector2(0.04f, 0.86f), new Vector2(0.60f, 0.98f));

            // Total time header (sum of all categories)
            totalGeneral = NewLabel("HeaderTime", root, "", 24, new Color(0.83f, 0.84f, 0.87f, 1f), FontStyles.Normal,
                new Vector2(0.60f, 0.86f), new Vector2(0.98f, 0.98f));

            // ---- Row definitions (icon color, label key)
            BuildRow(root, 0, 0.84f, 0.655f, out totalGeneral,     new Color(0.56f, 0.84f, 0.52f),  "speedup.cat.general");
            BuildRow(root, 1, 0.655f, 0.470f, out totalConstruction,new Color(0.86f, 0.70f, 0.36f), "speedup.cat.construction");
            BuildRow(root, 2, 0.470f, 0.285f, out totalResearch,    new Color(0.46f, 0.74f, 0.94f), "speedup.cat.research");
            BuildRow(root, 3, 0.285f, 0.100f, out totalTraining,    new Color(0.86f, 0.46f, 0.46f), "speedup.cat.training");

            root.gameObject.SetActive(false);
            Refresh();
        }

        private void BuildRow(RectTransform parent, int idx, float y0, float y1, out TMP_Text timeText, Color color, string labelKey)
        {
            float pad = 0.015f;
            // Separator line
            if (idx > 0)
            {
                var sep = NewImage("Sep" + idx, parent, new Color(1, 1, 1, 0.07f));
                sep.rectTransform.anchorMin = new Vector2(0.04f, y1);
                sep.rectTransform.anchorMax = new Vector2(0.96f, y1 + 0.003f);
                sep.rectTransform.offsetMin = sep.rectTransform.offsetMax = Vector2.zero;
            }

            // Color dot
            var dot = NewImage("Dot" + idx, parent, color);
            dot.rectTransform.anchorMin = new Vector2(0.04f, y0 + rowCenter(y0, y1) - 0.012f);
            dot.rectTransform.anchorMax = new Vector2(0.09f, y0 + rowCenter(y0, y1) + 0.015f);
            dot.rectTransform.offsetMin = dot.rectTransform.offsetMax = Vector2.zero;

            // Category name
            NewLabel("Cat" + idx, parent, Loc.T(labelKey), 28, Color.white, FontStyles.Bold,
                new Vector2(0.11f, y0 + 0.025f), new Vector2(0.65f, y1 - 0.015f));

            // Total time (right side)
            timeText = NewLabel("Time" + idx, parent, "--", 26, color, FontStyles.Normal,
                new Vector2(0.55f, y0 + 0.02f), new Vector2(0.98f, y1 - 0.01f));
            timeText.alignment = TextAlignmentOptions.MidlineRight;
        }

        private static float rowCenter(float y0, float y1) => (y1 - y0) / 2f;

        // ------------------------------------------------------------------ refresh

        private void Refresh()
        {
            if (!Game.IsInitialized || Game.Inventory == null) return;

            long general      = TotalSeconds(ItemCategory.GeneralSpeedup);
            long construction = TotalSeconds(ItemCategory.ConstructionSpeedup) + TotalSeconds(ItemCategory.GeneralSpeedup);
            long research     = TotalSeconds(ItemCategory.ResearchSpeedup)     + TotalSeconds(ItemCategory.GeneralSpeedup);
            long training     = TotalSeconds(ItemCategory.TrainingSpeedup)     + TotalSeconds(ItemCategory.GeneralSpeedup);

            if (totalGeneral     != null) totalGeneral.text     = FormatDuration(general);
            if (totalConstruction != null) totalConstruction.text = FormatDuration(TotalSeconds(ItemCategory.ConstructionSpeedup));
            if (totalResearch     != null) totalResearch.text     = FormatDuration(TotalSeconds(ItemCategory.ResearchSpeedup));
            if (totalTraining     != null) totalTraining.text     = FormatDuration(TotalSeconds(ItemCategory.TrainingSpeedup));
        }

        private static long TotalSeconds(ItemCategory cat)
        {
            long total = 0;
            foreach (InventoryItemData stack in Game.Inventory.Items)
            {
                ItemDefinition def = Game.Inventory.GetDefinition(stack.itemId);
                if (def == null || def.category != cat || stack.amount <= 0) continue;
                total += def.effectValue * stack.amount;
            }
            return total;
        }

        /// <summary>Returns "2g 18s 5dk", "45s", "30dk" etc.</summary>
        public static string FormatDuration(long seconds)
        {
            if (seconds <= 0) return "--";
            long days  = seconds / 86400;
            long hours = (seconds % 86400) / 3600;
            long mins  = (seconds % 3600)  / 60;
            var parts = new System.Text.StringBuilder();
            if (days  > 0) parts.Append(days).Append("g ");
            if (hours > 0) parts.Append(hours).Append("s ");
            if (mins  > 0 || (days == 0 && hours == 0)) parts.Append(System.Math.Max(1, mins)).Append("dk");
            return parts.ToString().Trim();
        }

        // ------------------------------------------------------------------ helpers

        private TMP_Text totalConstruction;
        private TMP_Text totalResearch;
        private TMP_Text totalTraining;

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        private static TMP_Text NewLabel(string name, Transform parent, string text, float size,
            Color color, FontStyles style, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.color = color; t.fontStyle = style;
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.enableAutoSizing = true; t.fontSizeMin = size * 0.6f; t.fontSizeMax = size;
            t.raycastTarget = false;
            return t;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}

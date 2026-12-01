using System;
using System.Collections.Generic;
using Deadzone.Core;
using Deadzone.World;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// World-mode extra (roadmap #2): while armies are away, up to three edge chips point toward their
    /// target with the arrival time. Tapping one opens the Marches list. Base scene only; overlay canvas.
    /// </summary>
    public sealed class MarchEdgeChips : MonoBehaviour
    {
        private const string BaseScene = "Base";
        private const int MaxChips = 3;

        private readonly List<Chip> chips = new List<Chip>(MaxChips);
        private TMP_Text overflow;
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
            if (scene.name != BaseScene || FindAnyObjectByType<MarchEdgeChips>() != null) return;
            var go = new GameObject("MarchEdgeChips", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(MarchEdgeChips));
            SceneManager.MoveGameObjectToScene(go, scene);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            go.GetComponent<MarchEdgeChips>().Build();
        }

        private void Build()
        {
            for (int i = 0; i < MaxChips; i++) chips.Add(Chip.Create(transform, i));
            overflow = MilitaryPanel.NewText(transform, "", 22, UIColors.TextSecondary, TextAlignmentOptions.Center);
            overflow.raycastTarget = false;
            overflow.rectTransform.anchorMin = overflow.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            overflow.rectTransform.sizeDelta = new Vector2(240f, 30f);
            overflow.rectTransform.anchoredPosition = new Vector2(0f, 130f);
            overflow.gameObject.SetActive(false);
        }

        private void Update()
        {
            tick -= Time.unscaledDeltaTime;
            if (tick > 0f) return;
            tick = 0.5f;

            IReadOnlyList<MarchData> marches = Game.IsInitialized && Game.Marches != null ? Game.Marches.Marches : null;
            int count = marches?.Count ?? 0;
            for (int i = 0; i < MaxChips; i++)
            {
                if (i < count) Place(chips[i], marches[i], Game.Marches.RemainingSeconds(marches[i]), i);
                else chips[i].Hide();
            }
            int hidden = Math.Max(0, count - MaxChips);
            overflow.gameObject.SetActive(hidden > 0);
            if (hidden > 0) overflow.text = string.Format(Loc.T("progress.more"), hidden);
        }

        /// <summary>Places the chip on the screen edge in the target's direction (grid direction, no camera needed).</summary>
        private void Place(Chip chip, MarchData march, long remaining, int index)
        {
            WorldNode node = WorldMap.Get(march.nodeId);
            if (node == null) { chip.Hide(); return; }
            float dx = node.x - WorldMap.BaseX;
            float dy = node.y - WorldMap.BaseY;
            if (Mathf.Abs(dx) < 0.01f && Mathf.Abs(dy) < 0.01f) dy = 1f;

            // Cardioid-ish edge placement: scale the direction until it leaves the safe rect.
            Vector2 dir = new Vector2(dx, dy).normalized;
            float x = dir.x * 430f;
            float y = dir.y * 660f;
            Vector2 offset = new Vector2(index % 2 == 0 ? -1f : 1f, -1f) * (index / 2) * 46f;
            string name = Loc.T("world.node." + node.kind.ToString().ToLowerInvariant());
            chip.Show(name + "  " + NumberFormatter.Duration(TimeSpan.FromSeconds(remaining)), new Vector2(x, y) + offset);
        }

        private sealed class Chip
        {
            private GameObject root;
            private TMP_Text label;

            public static Chip Create(Transform parent, int index)
            {
                var chip = new Chip();
                Image background = MilitaryPanel.NewImage("MarchChip" + index, parent, UIColors.WithAlpha(UIColors.Background, 0.9f));
                chip.root = background.gameObject;
                var rect = background.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(250f, 54f);
                var button = chip.root.AddComponent<Button>();
                button.targetGraphic = background;
                button.onClick.AddListener(() => MilitaryPanel.Open(MilitaryPanel.Tab.Marches));

                chip.label = MilitaryPanel.NewText(chip.root.transform, "", 22, UIColors.Gold, TextAlignmentOptions.Center);
                chip.label.raycastTarget = false;
                chip.label.rectTransform.anchorMin = Vector2.zero;
                chip.label.rectTransform.anchorMax = Vector2.one;
                chip.label.rectTransform.offsetMin = new Vector2(4f, 2f);
                chip.label.rectTransform.offsetMax = new Vector2(-4f, -2f);
                chip.root.SetActive(false);
                return chip;
            }

            public void Show(string text, Vector2 position)
            {
                if (root == null) return;
                if (!root.activeSelf) root.SetActive(true);
                root.GetComponent<RectTransform>().anchoredPosition = position;
                label.text = text;
            }

            public void Hide()
            {
                if (root != null && root.activeSelf) root.SetActive(false);
            }
        }
    }
}

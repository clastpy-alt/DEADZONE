using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// UI-005: up to three construction progress chips in the left HUD column ("+N more" beyond that).
    /// Overlay canvas created on Base scene load, so the generated HUD scene stays untouched.
    /// </summary>
    public sealed class BuildingProgressChip : MonoBehaviour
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
            if (scene.name != BaseScene || FindAnyObjectByType<BuildingProgressChip>() != null) return;
            var go = new GameObject("BuildingProgressChip", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(BuildingProgressChip));
            SceneManager.MoveGameObjectToScene(go, scene);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            go.GetComponent<BuildingProgressChip>().Build();
        }

        private void Build()
        {
            for (int i = 0; i < MaxChips; i++) chips.Add(Chip.Create(transform, i));
            overflow = MilitaryPanel.NewText(transform, "", 22, UIColors.TextSecondary, TextAlignmentOptions.MidlineLeft);
            overflow.raycastTarget = false;
            var rect = overflow.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(220f, 30f);
            rect.anchoredPosition = new Vector2(28f, -758f - MaxChips * 66f - 8f);
            overflow.gameObject.SetActive(false);
        }

        private void Update()
        {
            tick -= Time.unscaledDeltaTime;
            if (tick > 0f) return;
            tick = 0.5f;

            IReadOnlyList<ConstructionJobData> queue = Game.IsInitialized && Game.Upgrades != null ? Game.Upgrades.Queue : null;
            int count = queue?.Count ?? 0;
            for (int i = 0; i < MaxChips; i++)
            {
                if (i < count)
                {
                    ConstructionJobData job = queue[i];
                    long remaining = Game.Upgrades.RemainingSeconds(job);
                    long total = Math.Max(1, job.endUtc - job.startUtc);
                    chips[i].Show(NameOf(job.buildingId), remaining, Mathf.Clamp01(1f - remaining / (float)total));
                }
                else chips[i].Hide();
            }
            int hidden = Math.Max(0, count - MaxChips);
            overflow.gameObject.SetActive(hidden > 0);
            if (hidden > 0) overflow.text = string.Format(Loc.T("progress.more"), hidden);
        }

        private static string NameOf(string buildingId)
        {
            string key = "building." + buildingId;
            return Loc.Has(key) ? Loc.T(key) : buildingId;
        }

        private sealed class Chip
        {
            private GameObject root;
            private TMP_Text label;
            private RectTransform fill;

            public static Chip Create(Transform parent, int index)
            {
                var chip = new Chip();
                Image background = MilitaryPanel.NewImage("BuildChip" + index, parent, UIColors.WithAlpha(UIColors.Background, 0.88f));
                chip.root = background.gameObject;
                var rect = background.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
                rect.sizeDelta = new Vector2(190f, 58f);
                rect.anchoredPosition = new Vector2(28f, -758f - index * 66f);

                var button = chip.root.AddComponent<Button>();
                button.targetGraphic = background;
                button.onClick.AddListener(() => FeatureRouter.Open(HudFeature.ConstructionQueue));

                chip.label = MilitaryPanel.NewText(chip.root.transform, "", 22, UIColors.Gold, TextAlignmentOptions.Center);
                chip.label.fontStyle = FontStyles.Bold;
                chip.label.raycastTarget = false;
                var labelRect = chip.label.rectTransform;
                labelRect.anchorMin = new Vector2(0f, 0f);
                labelRect.anchorMax = new Vector2(1f, 1f);
                labelRect.offsetMin = new Vector2(4f, 12f);
                labelRect.offsetMax = new Vector2(-4f, -2f);

                Image barBg = MilitaryPanel.NewImage("Bar", chip.root.transform, UIColors.WithAlpha(UIColors.Silver, 0.25f));
                barBg.raycastTarget = false;
                var bar = barBg.rectTransform;
                bar.anchorMin = new Vector2(0f, 0f);
                bar.anchorMax = new Vector2(1f, 0f);
                bar.pivot = new Vector2(0.5f, 0f);
                bar.sizeDelta = new Vector2(-16f, 8f);
                bar.anchoredPosition = new Vector2(0f, 6f);
                Image f = MilitaryPanel.NewImage("Fill", barBg.transform, UIColors.Gold);
                f.raycastTarget = false;
                chip.fill = f.rectTransform;
                chip.fill.anchorMin = Vector2.zero;
                chip.fill.anchorMax = new Vector2(0f, 1f);
                chip.fill.offsetMin = chip.fill.offsetMax = Vector2.zero;

                chip.root.SetActive(false);
                return chip;
            }

            public void Show(string name, long remaining, float progress)
            {
                if (root == null) return;
                if (!root.activeSelf) root.SetActive(true);
                label.text = name + "  " + NumberFormatter.Duration(TimeSpan.FromSeconds(remaining));
                fill.anchorMax = new Vector2(progress, 1f);
            }

            public void Hide()
            {
                if (root != null && root.activeSelf) root.SetActive(false);
            }
        }
    }
}

using System;
using Deadzone.Core;
using Deadzone.World;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// Base-screen status chip under the left HUD column: shows the running research (timer + progress) at a glance and opens the technology
    /// screen on tap. Own overlay canvas, created when the Base scene loads, so the generated HUD scene is not touched.
    /// </summary>
    public sealed class HudQueueChip : MonoBehaviour
    {
        private const string BaseScene = "Base";

        private GameObject chip;
        private TMP_Text label;
        private RectTransform fill;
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
            if (scene.name != BaseScene || FindAnyObjectByType<HudQueueChip>() != null) return;
            var go = new GameObject("HudQueueChip", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(HudQueueChip));
            SceneManager.MoveGameObjectToScene(go, scene);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1; // below the full-screen panels
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            go.GetComponent<HudQueueChip>().Build();
        }

        private void Build()
        {
            Image background = MilitaryPanel.NewImage("Chip", transform, UIColors.WithAlpha(UIColors.Background, 0.88f));
            chip = background.gameObject;
            var rect = background.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(150, 62);
            rect.anchoredPosition = new Vector2(28, -758);
            var button = chip.AddComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(() => FeatureRouter.Open(HudFeature.ResearchQueue));

            label = MilitaryPanel.NewText(chip.transform, "", 26, UIColors.Gold, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            label.raycastTarget = false;
            label.rectTransform.anchorMin = new Vector2(0, 0); label.rectTransform.anchorMax = new Vector2(1, 1);
            label.rectTransform.offsetMin = new Vector2(4, 12); label.rectTransform.offsetMax = new Vector2(-4, -2);

            Image barBg = MilitaryPanel.NewImage("Bar", chip.transform, UIColors.WithAlpha(UIColors.Silver, 0.25f));
            barBg.raycastTarget = false;
            var bar = barBg.rectTransform;
            bar.anchorMin = new Vector2(0, 0); bar.anchorMax = new Vector2(1, 0); bar.pivot = new Vector2(0.5f, 0);
            bar.sizeDelta = new Vector2(-16, 8); bar.anchoredPosition = new Vector2(0, 6);
            Image f = MilitaryPanel.NewImage("Fill", barBg.transform, UIColors.Gold);
            f.raycastTarget = false;
            fill = f.rectTransform;
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0, 1);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            chip.SetActive(false);
        }

        private void Update()
        {
            tick -= Time.unscaledDeltaTime;
            if (tick > 0f || chip == null) return;
            tick = 0.5f;
            ResearchService research = Game.IsInitialized ? Game.Research : null;
            bool running = research != null && research.HasJob;
            if (chip.activeSelf != running) chip.SetActive(running);
            if (!running) return;
            long remaining = research.RemainingSeconds;
            long total = Math.Max(1, research.Job.endUtc - research.Job.startUtc);
            label.text = NumberFormatter.Duration(TimeSpan.FromSeconds(remaining));
            fill.anchorMax = new Vector2(Mathf.Clamp01(1f - remaining / (float)total), 1);
        }
    }
}

using System;
using System.Collections.Generic;
using Deadzone.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// "+N Power" celebration: when the commander's combat power rises (research finished, troops trained, building upgraded ...) a gold
    /// ring pulses, sparks fly out and a banner counts up and floats away. It sits on its own top-most overlay canvas, never blocks input
    /// and only watches the power value, so no game system needs to know about it.
    /// </summary>
    public sealed class PowerGainEffect : MonoBehaviour
    {
        private const float Duration = 2.6f;

        private sealed class Spark { public RectTransform rect; public Image image; public Vector2 velocity; public float life; }

        private static PowerGainEffect instance;

        private RectTransform root, ring, banner;
        private CanvasGroup bannerGroup;
        private TMP_Text numberText, titleText;
        private Image ringImage;
        private readonly List<Spark> sparks = new List<Spark>();
        private Sprite sparkSprite;

        private long baseline = -1, researchBaseline = -1;
        private bool pending;
        private bool researchPending;
        private long shownGain;
        private float time = Duration;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("PowerGainEffect", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(PowerGainEffect));
            DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400; // above every panel
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            instance = go.GetComponent<PowerGainEffect>();
            instance.Build();
        }

        private void OnEnable() => GameEvents.PowerChanged += OnPowerChanged;
        private void OnDisable() => GameEvents.PowerChanged -= OnPowerChanged;

        private void OnPowerChanged()
        {
            pending = true; // evaluated next frame, after every listener has updated the player's power
            researchPending = true;
        }

        /// <summary>Test/debug hook: plays the effect without a real power change.</summary>
        public static void Play(long amount, string title)
        {
            if (instance != null) instance.Show(amount, title);
        }

        private void Build()
        {
            root = (RectTransform)transform;

            Image ringObject = MilitaryPanel.NewImage("Ring", root, Color.white);
            ringImage = ringObject.GetComponent<Image>();
            ringImage.sprite = HexArt.Glow(); ringImage.raycastTarget = false;
            ring = ringImage.rectTransform;
            ring.anchorMin = ring.anchorMax = new Vector2(0.5f, 0.62f); ring.pivot = new Vector2(0.5f, 0.5f);
            ring.sizeDelta = new Vector2(360, 416);
            ring.gameObject.SetActive(false);

            Image bannerImage = MilitaryPanel.NewImage("Banner", root, UIColors.WithAlpha(UIColors.Background, 0.92f));
            bannerImage.raycastTarget = false;
            banner = bannerImage.rectTransform;
            banner.anchorMin = banner.anchorMax = new Vector2(0.5f, 0.62f); banner.pivot = new Vector2(0.5f, 0.5f);
            banner.sizeDelta = new Vector2(620, 190);
            bannerGroup = bannerImage.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.blocksRaycasts = false; bannerGroup.interactable = false;
            AddBorder(banner);

            titleText = MilitaryPanel.NewText(banner, "", 32, UIColors.TextSecondary, TextAlignmentOptions.Center);
            titleText.raycastTarget = false;
            titleText.rectTransform.anchorMin = new Vector2(0, 1); titleText.rectTransform.anchorMax = new Vector2(1, 1); titleText.rectTransform.pivot = new Vector2(0.5f, 1);
            titleText.rectTransform.sizeDelta = new Vector2(0, 50); titleText.rectTransform.anchoredPosition = new Vector2(0, -14);

            numberText = MilitaryPanel.NewText(banner, "", 96, UIColors.Gold, TextAlignmentOptions.Center);
            numberText.fontStyle = FontStyles.Bold; numberText.raycastTarget = false;
            numberText.rectTransform.anchorMin = Vector2.zero; numberText.rectTransform.anchorMax = Vector2.one;
            numberText.rectTransform.offsetMin = new Vector2(10, 8); numberText.rectTransform.offsetMax = new Vector2(-10, -50);

            banner.gameObject.SetActive(false);

            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false) { name = "Spark_PH", filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    float d = Mathf.Sqrt((x - 3.5f) * (x - 3.5f) + (y - 3.5f) * (y - 3.5f)) / 4f;
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1f - d)));
                }
            tex.Apply(false, true);
            sparkSprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void AddBorder(RectTransform parent)
        {
            Color gold = UIColors.Gold;
            AddEdge(parent, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 4), gold);
            AddEdge(parent, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 4), gold);
            AddEdge(parent, new Vector2(0, 0), new Vector2(0, 1), new Vector2(4, 0), gold);
            AddEdge(parent, new Vector2(1, 0), new Vector2(1, 1), new Vector2(4, 0), gold);
        }

        private static void AddEdge(RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Color color)
        {
            Image edge = MilitaryPanel.NewImage("Edge", parent, color);
            edge.raycastTarget = false;
            RectTransform r = edge.rectTransform;
            r.anchorMin = anchorMin; r.anchorMax = anchorMax; r.pivot = new Vector2(anchorMin.x == anchorMax.x ? anchorMin.x : 0.5f, anchorMin.y == anchorMax.y ? anchorMin.y : 0.5f);
            r.sizeDelta = size; r.anchoredPosition = Vector2.zero;
        }

        private void Update()
        {
            if (Game.IsInitialized && Game.Player != null)
            {
                long total = Game.Player.combatPower;
                long research = Game.Research != null ? Game.Research.GetPower() : 0;
                if (baseline < 0) { baseline = total; researchBaseline = research; pending = researchPending = false; }
                else if (pending)
                {
                    pending = false;
                    long gain = total - baseline;
                    bool fromResearch = research > researchBaseline;
                    researchPending = false;
                    baseline = total; researchBaseline = research;
                    if (gain > 0) Show(gain, Loc.T(fromResearch ? "power.gain.research" : "power.gain.generic"));
                }
            }
            Animate(Time.unscaledDeltaTime);
        }

        private void Show(long gain, string title)
        {
            bool running = time < Duration;
            shownGain = running && time < Duration * 0.7f ? shownGain + gain : gain; // gains in quick succession add up in one banner
            titleText.text = title;
            time = 0f;
            banner.gameObject.SetActive(true);
            ring.gameObject.SetActive(!AccessibilitySettings.ReduceMotion);
            if (!running && !AccessibilitySettings.ReduceMotion) SpawnSparks(26);
        }

        private void SpawnSparks(int count)
        {
            Vector2 centre = new Vector2(0, root.rect.height * (0.62f - 0.5f));
            for (int i = 0; i < count; i++)
            {
                Image image = MilitaryPanel.NewImage("Spark", root, Color.Lerp(UIColors.Gold, Color.white, UnityEngine.Random.value * 0.6f));
                image.sprite = sparkSprite; image.raycastTarget = false;
                RectTransform r = image.rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
                float size = UnityEngine.Random.Range(16f, 34f);
                r.sizeDelta = new Vector2(size, size);
                r.anchoredPosition = centre;
                float angle = UnityEngine.Random.value * Mathf.PI * 2f, speed = UnityEngine.Random.Range(260f, 720f);
                sparks.Add(new Spark { rect = r, image = image, velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, life = UnityEngine.Random.Range(0.8f, 1.5f) });
            }
        }

        private void Animate(float dt)
        {
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark s = sparks[i];
                s.life -= dt;
                if (s.life <= 0f) { Destroy(s.rect.gameObject); sparks.RemoveAt(i); continue; }
                s.velocity.y -= 900f * dt;
                s.velocity *= 1f - 1.4f * dt;
                s.rect.anchoredPosition += s.velocity * dt;
                Color c = s.image.color; c.a = Mathf.Clamp01(s.life / 0.6f); s.image.color = c;
            }

            if (time >= Duration) { if (banner.gameObject.activeSelf) { banner.gameObject.SetActive(false); ring.gameObject.SetActive(false); } return; }
            time += dt;
            float t = time / Duration;

            // Banner: pops in with an overshoot, holds, then rises and fades. The number counts up during the pop.
            float pop = Mathf.Clamp01(time / 0.35f);
            float overshoot = 1f + 0.28f * Mathf.Sin(pop * Mathf.PI) * (1f - pop * 0.3f);
            banner.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, pop) * overshoot;
            float rise = t > 0.7f ? (t - 0.7f) / 0.3f : 0f;
            banner.anchoredPosition = new Vector2(0, rise * 140f);
            bannerGroup.alpha = rise > 0f ? 1f - rise : Mathf.Clamp01(time / 0.15f);
            long shown = (long)Mathf.Round(Mathf.Lerp(0f, shownGain, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / 0.7f))));
            numberText.text = "+" + NumberFormatter.Compact(shown);

            // Ring: expands from the banner and fades out.
            float ringT = Mathf.Clamp01(time / 0.9f);
            ring.localScale = Vector3.one * Mathf.Lerp(0.6f, 2.4f, 1f - (1f - ringT) * (1f - ringT));
            ring.anchoredPosition = Vector2.zero;
            Color rc = UIColors.Gold; rc.a = (1f - ringT) * 0.85f;
            ringImage.color = rc;
        }
    }
}

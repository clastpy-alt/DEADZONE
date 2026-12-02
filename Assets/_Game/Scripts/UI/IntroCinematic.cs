using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    public sealed class IntroSceneDef
    {
        public readonly string TitleKey;
        public readonly string BodyKey;
        public readonly int ArtVariant;
        public IntroSceneDef(string titleKey, string bodyKey, int artVariant)
        {
            TitleKey = titleKey; BodyKey = bodyKey; ArtVariant = artVariant;
        }
    }

    /// <summary>
    /// 7.txt §31: a short painted prologue (five panels, ~11 s) opened from the login screen.
    /// It never blocks loading, any tap or the Skip button ends it immediately, reduced motion
    /// removes the zoom, and it destroys its own canvas when finished.
    /// </summary>
    public static class IntroCinematic
    {
        public const float SceneSeconds = 2.2f;
        public const float FadeSeconds = 0.32f;

        public static readonly IntroSceneDef[] Scenes =
        {
            new IntroSceneDef("intro.scene1.title", "intro.scene1.body", 2),
            new IntroSceneDef("intro.scene2.title", "intro.scene2.body", 0),
            new IntroSceneDef("intro.scene3.title", "intro.scene3.body", 1),
            new IntroSceneDef("intro.scene4.title", "intro.scene4.body", 0),
            new IntroSceneDef("intro.scene5.title", "intro.scene5.body", 2)
        };

        private static IntroPlayer player;

        public static bool IsOpen => player != null && player.IsOpen;
        public static int CurrentScene => player != null ? player.CurrentScene : -1;
        public static Canvas Canvas => player != null ? player.Canvas : null;

        public static void Show(Action onDone = null)
        {
            if (IsOpen) return;
            var go = new GameObject("[IntroCinematic]");
            player = go.AddComponent<IntroPlayer>();
            player.Begin(onDone);
        }

        public static void Skip() => player?.Skip();

        internal static bool Owns(IntroPlayer candidate) => player == candidate;

        internal static void ClearPlayer(IntroPlayer candidate)
        {
            if (player == candidate) player = null;
        }
    }

    public sealed class IntroPlayer : MonoBehaviour
    {
        public bool IsOpen { get; private set; }
        public int CurrentScene { get; private set; } = -1;
        public Canvas Canvas => root != null ? root.GetComponent<Canvas>() : null;

        private GameObject root;
        private CanvasGroup group;
        private RawImage art;
        private TMP_Text title, body;
        private Action onDone;
        private bool closing;

        public void Begin(Action done)
        {
            onDone = done;
            Build();
            IsOpen = true;
            StartCoroutine(Run());
        }

        private void Build()
        {
            root = new GameObject("IntroCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 760;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            var background = new GameObject("Background", typeof(RectTransform), typeof(RawImage), typeof(Button));
            background.transform.SetParent(root.transform, false);
            art = background.GetComponent<RawImage>();
            art.raycastTarget = true;
            var fit = background.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = LoadingIllustration.Width / (float)LoadingIllustration.Height;
            var rect = background.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            background.GetComponent<Button>().onClick.AddListener(Skip);

            Image bottomShade = NewImage("ShadeBottom", root.transform, new Color(0f, 0f, 0f, 0.55f));
            bottomShade.raycastTarget = false;
            Anchor(bottomShade.rectTransform, 0f, 0f, 1f, 0.45f);
            Image topShade = NewImage("ShadeTop", root.transform, new Color(0f, 0f, 0f, 0.35f));
            topShade.raycastTarget = false;
            Anchor(topShade.rectTransform, 0f, 0.8f, 1f, 1f);

            title = NewText("Title", root.transform, "", 64f, UIColors.Gold, FontStyles.Bold);
            Anchor(title.rectTransform, 0.08f, 0.58f, 0.92f, 0.70f);
            body = NewText("Body", root.transform, "", 34f, UIColors.TextPrimary, FontStyles.Normal);
            Anchor(body.rectTransform, 0.1f, 0.36f, 0.9f, 0.56f);

            Image skipImage = NewImage("Skip", root.transform, UIColors.WithAlpha(UIColors.Panel, 0.92f));
            Anchor(skipImage.rectTransform, 0.70f, 0.05f, 0.94f, 0.10f);
            var skip = skipImage.gameObject.AddComponent<Button>();
            skip.targetGraphic = skipImage;
            skip.onClick.AddListener(Skip);
            TMP_Text skipLabel = NewText("SkipLabel", skipImage.transform, Core.Loc.T("intro.skip"), 28f, UIColors.TextPrimary, FontStyles.Bold);
            Stretch(skipLabel.rectTransform, 4f);
        }

        private IEnumerator Run()
        {
            float fade = Core.AccessibilitySettings.ReduceMotion ? 0.1f : IntroCinematic.FadeSeconds;
            for (int i = 0; i < IntroCinematic.Scenes.Length; i++)
            {
                if (closing) yield break;
                CurrentScene = i;
                IntroSceneDef scene = IntroCinematic.Scenes[i];
                title.text = Core.Loc.T(scene.TitleKey);
                body.text = Core.Loc.T(scene.BodyKey);
                art.texture = LoadingIllustration.Create(scene.ArtVariant);
                art.rectTransform.localScale = Vector3.one;
                yield return Fade(0f, 1f, fade);
                float elapsed = 0f;
                while (elapsed < IntroCinematic.SceneSeconds && !closing)
                {
                    elapsed += Time.unscaledDeltaTime;
                    if (!Core.AccessibilitySettings.ReduceMotion)
                    {
                        float zoom = 1f + 0.04f * Mathf.Clamp01(elapsed / IntroCinematic.SceneSeconds);
                        art.rectTransform.localScale = Vector3.one * zoom;
                    }
                    yield return null;
                }
                yield return Fade(1f, 0.15f, fade);
            }
            Close();
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            float t = 0f;
            while (t < duration && !closing)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
                yield return null;
            }
        }

        public void Skip()
        {
            if (!IsOpen || closing) return;
            closing = true;
            StopAllCoroutines();
            StartCoroutine(CloseRoutine());
        }

        private IEnumerator CloseRoutine()
        {
            float duration = Core.AccessibilitySettings.ReduceMotion ? 0.08f : 0.25f;
            float t = 0f;
            float from = group != null ? group.alpha : 1f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                if (group != null) group.alpha = Mathf.Lerp(from, 0f, Mathf.Clamp01(t / duration));
                yield return null;
            }
            Close();
        }

        private void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            closing = true;
            Action callback = onDone;
            onDone = null;
            if (root != null) Destroy(root);
            IntroCinematic.ClearPlayer(this);
            Destroy(gameObject);
            callback?.Invoke();
        }

        private void OnDestroy()
        {
            IntroCinematic.ClearPlayer(this);
            IsOpen = false;
        }

        private static TMP_Text NewText(string name, Transform parent, string text, float size, Color color, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.fontStyle = style;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * 0.6f;
            label.fontSizeMax = size;
            label.raycastTarget = false;
            return label;
        }

        private static Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static void Anchor(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }
    }
}

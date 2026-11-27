using Deadzone.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    public enum LoadingOverlayState { Hidden, Loading, LongWait, Failed }

    /// <summary>
    /// 09.17: full-screen loading screen shown for every scene change (listens to SceneLoader). Logo wordmark, procedural base illustration (placeholder),
    /// readable TR/EN status, a real progress bar (the scene operation's progress), a "taking longer than usual" hint after <see cref="LongWaitSeconds"/>
    /// and a failure state with a retry button. Built from code; no prefab.
    /// </summary>
    public sealed class LoadingOverlay : MonoBehaviour
    {
        public static float LongWaitSeconds = 8f;
        private static readonly string[] TipKeys = { "loading.tip.1", "loading.tip.2", "loading.tip.3", "loading.tip.4" };

        public static LoadingOverlay Instance { get; private set; }
        public LoadingOverlayState State { get; private set; } = LoadingOverlayState.Hidden;
        public string StatusText => status != null ? status.text : "";
        public float ProgressValue => bar != null ? bar.fillAmount : 0f;
        public bool RetryVisible => retry != null && retry.gameObject.activeSelf;
        public bool LongHintVisible => longHint != null && longHint.gameObject.activeSelf;

        private GameObject root;
        private TMP_Text status, percent, tip, longHint, wordmark, subtitle;
        private Image bar;
        private Button retry;
        private float shownSeconds;
        private int tipIndex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Instance = null; LongWaitSeconds = 8f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (Instance != null) return;
            var go = new GameObject("[LoadingOverlay]", typeof(RectTransform));
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<LoadingOverlay>();
            Instance.Build();
            SceneLoader.Changed += Instance.OnLoadChanged;
        }

        private void OnDestroy()
        {
            SceneLoader.Changed -= OnLoadChanged;
            if (Instance == this) Instance = null;
        }

        private void OnEnable() => GameEvents.LanguageChanged += Relabel;
        private void OnDisable() => GameEvents.LanguageChanged -= Relabel;

        // ------------------------------------------------------------------ state

        private void OnLoadChanged(SceneLoadState state, string scene, float progress)
        {
            switch (state)
            {
                case SceneLoadState.Saving:
                    Show("loading.status.save", 0f);
                    break;
                case SceneLoadState.Loading:
                    if (State == LoadingOverlayState.Hidden || State == LoadingOverlayState.Failed) Show("loading.status.scene", progress);
                    SetStatus("loading.status.scene");
                    SetProgress(progress);
                    break;
                case SceneLoadState.Failed:
                    ShowFailure(SceneLoader.FailureReason);
                    break;
                default:
                    Hide();
                    break;
            }
        }

        public void Show(string statusKey, float progress)
        {
            Resubscribe();
            root.SetActive(true);
            State = LoadingOverlayState.Loading;
            shownSeconds = 0f;
            longHint.gameObject.SetActive(false);
            retry.gameObject.SetActive(false);
            tipIndex = Random.Range(0, TipKeys.Length);
            SetStatus(statusKey);
            SetProgress(progress);
            Relabel();
        }

        public void SetProgress(float progress01)
        {
            bar.fillAmount = Mathf.Clamp01(progress01);
            percent.text = Mathf.RoundToInt(bar.fillAmount * 100f) + "%";
        }

        public void ShowFailure(string reason)
        {
            Resubscribe();
            root.SetActive(true);
            State = LoadingOverlayState.Failed;
            longHint.gameObject.SetActive(false);
            SetStatus(reason == "save" ? "loading.failed.save" : "loading.failed");
            status.color = new Color(0.92f, 0.38f, 0.33f);
            retry.gameObject.SetActive(true);
        }

        public void Hide()
        {
            State = LoadingOverlayState.Hidden;
            root.SetActive(false);
        }

        /// <summary>GameEvents may be cleared by a game reset; make sure the language handler is attached while the overlay is on screen.</summary>
        private void Resubscribe()
        {
            GameEvents.LanguageChanged -= Relabel;
            GameEvents.LanguageChanged += Relabel;
        }

        private string statusKey;

        private void SetStatus(string key)
        {
            statusKey = key;
            status.text = Loc.T(key);
            status.color = new Color(0.9f, 0.92f, 0.95f);
        }

        private void Relabel()
        {
            if (status == null) return;
            if (!string.IsNullOrEmpty(statusKey)) status.text = Loc.T(statusKey);
            subtitle.text = Loc.T("loading.subtitle");
            tip.text = Loc.T(TipKeys[tipIndex]);
            longHint.text = Loc.T("loading.long");
            retry.GetComponentInChildren<TMP_Text>().text = Loc.T("loading.retry");
        }

        private void Update()
        {
            if (State != LoadingOverlayState.Loading && State != LoadingOverlayState.LongWait) return;
            shownSeconds += Time.unscaledDeltaTime;
            if (State == LoadingOverlayState.Loading && shownSeconds >= LongWaitSeconds)
            {
                State = LoadingOverlayState.LongWait;
                longHint.gameObject.SetActive(true);
            }
        }

        // ------------------------------------------------------------------ construction

        private void Build()
        {
            root = new GameObject("Overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 450; // above the game UI, below the version label
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            // illustration: fills the screen, keeps its aspect (cropped on very wide/tall screens)
            var artHolder = NewRect("Art", root.transform);
            Stretch(artHolder);
            var art = artHolder.gameObject.AddComponent<RawImage>();
            art.texture = LoadingIllustration.Create();
            art.raycastTarget = true; // swallows taps while loading
            var fitter = artHolder.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = LoadingIllustration.Width / (float)LoadingIllustration.Height;

            var shade = NewImage("Shade", root.transform, new Color(0f, 0f, 0f, 0.30f));
            shade.raycastTarget = false;
            Anchor(shade.rectTransform, 0f, 0f, 1f, 0.26f);
            var topShade = NewImage("TopShade", root.transform, new Color(0f, 0f, 0f, 0.18f));
            topShade.raycastTarget = false;
            Anchor(topShade.rectTransform, 0f, 0.72f, 1f, 1f);

            wordmark = NewText("Wordmark", root.transform, "DEADZONE", 150, new Color(0.83f, 0.69f, 0.39f), FontStyles.Bold);
            Anchor(wordmark.rectTransform, 0.04f, 0.80f, 0.96f, 0.93f);
            subtitle = NewText("Subtitle", root.transform, "", 46, new Color(0.9f, 0.92f, 0.95f), FontStyles.Normal);
            Anchor(subtitle.rectTransform, 0.04f, 0.745f, 0.96f, 0.80f);

            status = NewText("Status", root.transform, "", 40, new Color(0.9f, 0.92f, 0.95f), FontStyles.Normal);
            Anchor(status.rectTransform, 0.06f, 0.215f, 0.94f, 0.27f);

            var barBack = NewImage("BarBack", root.transform, new Color(0.05f, 0.06f, 0.08f, 0.9f));
            Anchor(barBack.rectTransform, 0.10f, 0.185f, 0.90f, 0.20f);
            bar = NewImage("BarFill", barBack.transform, new Color(0.83f, 0.69f, 0.39f));
            bar.type = Image.Type.Filled;
            bar.fillMethod = Image.FillMethod.Horizontal;
            bar.fillAmount = 0f;
            Stretch(bar.rectTransform, 3f);
            percent = NewText("Percent", root.transform, "0%", 30, new Color(0.7f, 0.74f, 0.8f), FontStyles.Normal);
            Anchor(percent.rectTransform, 0.10f, 0.155f, 0.90f, 0.185f);

            longHint = NewText("LongHint", root.transform, "", 32, new Color(0.95f, 0.78f, 0.35f), FontStyles.Italic);
            Anchor(longHint.rectTransform, 0.06f, 0.115f, 0.94f, 0.155f);
            longHint.gameObject.SetActive(false);

            tip = NewText("Tip", root.transform, "", 30, new Color(0.7f, 0.74f, 0.8f), FontStyles.Normal);
            Anchor(tip.rectTransform, 0.08f, 0.035f, 0.92f, 0.105f);

            var retryImage = NewImage("Retry", root.transform, new Color(0.30f, 0.55f, 0.35f));
            Anchor(retryImage.rectTransform, 0.28f, 0.105f, 0.72f, 0.165f);
            retry = retryImage.gameObject.AddComponent<Button>();
            retry.targetGraphic = retryImage;
            retry.onClick.AddListener(() => { if (SceneLoader.State == SceneLoadState.Failed) SceneLoader.Retry(); else Hide(); });
            TMP_Text retryLabel = NewText("Label", retryImage.transform, "", 40, Color.white, FontStyles.Bold);
            Stretch(retryLabel.rectTransform, 0f);
            retry.gameObject.SetActive(false);

            Relabel();
            root.SetActive(false);
        }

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
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text NewText(string name, Transform parent, string text, float size, Color color, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.fontStyle = style;
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true;
            t.fontSizeMin = size * 0.5f;
            t.fontSizeMax = size;
            t.raycastTarget = false;
            return t;
        }

        private static void Anchor(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            rt.anchorMin = new Vector2(x0, y0);
            rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }
    }
}

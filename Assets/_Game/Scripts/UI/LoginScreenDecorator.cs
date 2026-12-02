using System;
using System.Collections.Generic;
using Deadzone.Core;
using Deadzone.Net;
using Deadzone.Visuals;
using Deadzone.World;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// 7.txt §32: premium title/login layer for the MainMenu scene, built at runtime (no scene rebuild).
    /// Background art, logo presentation, account notice, guest entry, server selection, quick settings,
    /// language, version and support. Only real features are shown: account sign-in states clearly that the
    /// backend is not connected, and server selection is stored locally without pretending to join a server.
    /// </summary>
    public sealed class LoginScreenDecorator : MonoBehaviour
    {
        public static LoginScreenDecorator Instance { get; private set; }

        public bool IsBuilt => built;
        public bool SheetOpen => sheet != null;
        public int ButtonCount => buttons.Count;

        public Button FindButton(string name)
        {
            foreach (Button button in buttons)
                if (button != null && button.name == name) return button;
            return null;
        }

        private readonly List<Button> buttons = new List<Button>();
        private Canvas canvas;
        private RectTransform layer;
        private RawImage art;
        private GameObject sheet;
        private bool built;
        private float zoom = 1f;
        private int zoomDirection = 1;
        private float fade;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            if (Instance != null) return;
            var go = new GameObject("[LoginScreenDecorator]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<LoginScreenDecorator>();
            SceneManager.sceneLoaded -= OnStaticSceneLoaded;
            SceneManager.sceneLoaded += OnStaticSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            SceneManager.sceneLoaded -= OnStaticSceneLoaded;
        }

        private static void OnStaticSceneLoaded(Scene scene, LoadSceneMode mode) => Instance?.OnSceneLoaded(scene, mode);

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Teardown();
            if (scene.name == SceneNames.MainMenu) Build();
        }

        private void Teardown()
        {
            if (layer != null) Destroy(layer.gameObject);
            if (art != null) Destroy(art.gameObject);
            layer = null;
            art = null;
            sheet = null;
            buttons.Clear();
            built = false;
        }

        // ------------------------------------------------------------------ build

        private void Build()
        {
            canvas = FindMenuCanvas();
            if (canvas == null) return;
            Game.EnsureInitialized();

            art = NewRawImage("LoginArt", canvas.transform);
            art.texture = LoadingIllustration.Create(LoadingIllustration.VariantFor(Game.Clock.UtcNowSeconds, WorldWeather.Clear));
            Stretch(art.rectTransform);
            art.raycastTarget = true;
            var fit = art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = LoadingIllustration.Width / (float)LoadingIllustration.Height;
            art.transform.SetSiblingIndex(0);

            Image bottomShade = NewImage("LoginShadeBottom", canvas.transform, new Color(0f, 0f, 0f, 0.48f));
            Anchor(bottomShade.rectTransform, 0f, 0f, 1f, 0.42f);
            bottomShade.transform.SetSiblingIndex(1);
            Image topShade = NewImage("LoginShadeTop", canvas.transform, new Color(0f, 0f, 0f, 0.28f));
            Anchor(topShade.rectTransform, 0f, 0.78f, 1f, 1f);
            topShade.transform.SetSiblingIndex(2);

            var actions = new GameObject("LoginActions", typeof(RectTransform));
            actions.transform.SetParent(canvas.transform, false);
            layer = actions.GetComponent<RectTransform>();
            Stretch(layer);
            layer.SetAsLastSibling();
            actions.AddComponent<SafeAreaFitter>();
            var group = actions.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            fade = 0f;

            TMP_Text dev = NewText("LoginDevBadge", layer, Loc.T("login.dev"), 26, UIColors.Gold, FontStyles.Bold);
            dev.alignment = TextAlignmentOptions.Left;
            Anchor(dev.rectTransform, 0f, 0.94f, 0.6f, 1f);
            dev.rectTransform.offsetMin = new Vector2(28f, dev.rectTransform.offsetMin.y);
            dev.rectTransform.offsetMax = new Vector2(-8f, -20f);

            TMP_Text version = NewText("LoginVersion", layer, string.Format(Loc.T("login.version"), Application.version), 24, UIColors.Silver, FontStyles.Normal);
            version.alignment = TextAlignmentOptions.Right;
            Anchor(version.rectTransform, 0.4f, 0f, 1f, 0.06f);
            version.rectTransform.offsetMin = new Vector2(8f, 18f);
            version.rectTransform.offsetMax = new Vector2(-24f, -4f);

            MakeButton("AccountButton", layer, Loc.T("login.account"), 0f, -510f, 620f, 96f, UIColors.Panel, UIColors.TextPrimary,
                () => UIOverlay.ShowPopup(Loc.T("login.account.title"), Loc.T("login.account.body")));
            MakeButton("GuestButton", layer, Loc.T("login.guest"), 0f, -620f, 620f, 96f, UIColors.MilitaryGreen, UIColors.TextPrimary, OnPlayAsGuest);
            MakeButton("ServerButton", layer, Loc.T("login.server"), -215f, -748f, 190f, 88f, UIColors.Panel, UIColors.TextPrimary, OpenServerSheet, 24f);
            MakeButton("SettingsButton", layer, Loc.T("login.settings"), 0f, -748f, 190f, 88f, UIColors.Panel, UIColors.TextPrimary, OpenSettingsSheet, 24f);
            MakeButton("SupportButton", layer, Loc.T("login.support"), 215f, -748f, 190f, 88f, UIColors.Panel, UIColors.TextPrimary,
                () => Application.OpenURL("https://deadzonegame.com/support"), 24f);
            MakeAnchoredButton("IntroButton", layer, Loc.T("login.cinematic"), 0.64f, 0.905f, 0.96f, 0.955f,
                UIColors.WithAlpha(UIColors.Panel, 0.92f), UIColors.TextPrimary, () => IntroCinematic.Show(), 22f);

            built = true;
        }

        private void OnPlayAsGuest()
        {
            Game.EnsureInitialized();
            SceneLoader.Load(SceneNames.Base);
        }

        /// <summary>
        /// Finds the MainMenu canvas specifically. FindFirstObjectByType&lt;Canvas&gt; may return the persistent
        /// VersionOverlay canvas (sortingOrder 500, no scaler) depending on creation order; decorating that one
        /// covered the whole menu with the login art and hid the title in a real build (B-036).
        /// </summary>
        private static Canvas FindMenuCanvas()
        {
            foreach (Canvas candidate in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (candidate.name != "Canvas") continue;
                if (candidate.GetComponent<CanvasScaler>() == null) continue;
                if (candidate.GetComponent<GraphicRaycaster>() == null) continue;
                return candidate;
            }
            return null;
        }

        // ------------------------------------------------------------------ sheets

        private void OpenServerSheet()
        {
            OpenSheet("login.server.title", panel =>
            {
                var selection = new GameServerSelection(Game.Player, () => Game.Save(false));
                TMP_Text note = NewText("ServerNote", panel, Loc.T("login.server.note"), 24, UIColors.TextSecondary, FontStyles.Normal);
                Anchor(note.rectTransform, 0.06f, 0.82f, 0.94f, 0.88f);

                float y = 330f;
                foreach (GameServerInfo server in GameServerCatalog.All)
                {
                    GameServerInfo captured = server;
                    string label = Loc.T(server.nameKey) + " · " + Loc.T(server.regionKey) + " · " + StatusText(server);
                    Color background = server.id == selection.SelectedServerId ? UIColors.MilitaryGreen : UIColors.Panel;
                    Button row = MakeButton("Server_" + server.id, panel, label, 0f, y, 780f, 84f, background,
                        server.CanJoin ? UIColors.TextPrimary : UIColors.TextSecondary, () =>
                        {
                            if (!selection.Select(captured.id)) return;
                            OpenServerSheet();
                        });
                    row.interactable = server.CanJoin;
                    y -= 100f;
                }
                TMP_Text selected = NewText("ServerSelected", panel, string.Format(Loc.T("login.server.selected"),
                    selection.Selected != null ? Loc.T(selection.Selected.nameKey) : Loc.T("login.server.recommended")), 26, UIColors.Gold, FontStyles.Bold);
                Anchor(selected.rectTransform, 0.06f, 0.28f, 0.94f, 0.34f);
            });
        }

        private string StatusText(GameServerInfo server)
        {
            switch (server.status)
            {
                case ServerStatus.Recommended: return Loc.T("login.server.recommended");
                case ServerStatus.Full: return Loc.T("login.server.full");
                case ServerStatus.Maintenance: return Loc.T("login.server.maintenance");
                default: return Loc.T("login.server.open");
            }
        }

        private void OpenSettingsSheet()
        {
            OpenSheet("login.settings", panel =>
            {
                GraphicsQuality quality = GraphicsSettingsService.Current;
                float y = 300f;
                MakeButton("QualityButton", panel, Loc.T("gfx.title") + ": " + Loc.T("gfx." + quality.ToString().ToLowerInvariant()),
                    0f, y, 780f, 84f, UIColors.Panel, UIColors.TextPrimary, () =>
                    {
                        GraphicsQuality next = quality == GraphicsQuality.Low ? GraphicsQuality.Medium
                            : quality == GraphicsQuality.Medium ? GraphicsQuality.High : GraphicsQuality.Low;
                        GraphicsSettingsService.Set(next, true);
                        OpenSettingsSheet();
                    });
                y -= 100f;
                MakeButton("MotionButton", panel, Loc.T("access.motion") + ": " + Loc.T(AccessibilitySettings.ReduceMotion ? "access.motion.reduced" : "access.motion.normal"),
                    0f, y, 780f, 84f, AccessibilitySettings.ReduceMotion ? UIColors.MilitaryGreen : UIColors.Panel, UIColors.TextPrimary, () =>
                    {
                        AccessibilitySettings.ReduceMotion = !AccessibilitySettings.ReduceMotion;
                        OpenSettingsSheet();
                    });
                y -= 100f;
                MakeButton("MusicButton", panel, Loc.T("profile.music") + ": " + Loc.T(AudioDirector.MusicVolume > 0f ? "profile.on" : "profile.off"),
                    0f, y, 780f, 84f, UIColors.Panel, UIColors.TextPrimary, () =>
                    {
                        AudioDirector.MusicVolume = AudioDirector.MusicVolume > 0f ? 0f : AudioDirector.DefaultMusic;
                        OpenSettingsSheet();
                    });
                y -= 100f;
                MakeButton("SfxButton", panel, Loc.T("profile.sfx") + ": " + Loc.T(AudioDirector.SfxVolume > 0f ? "profile.on" : "profile.off"),
                    0f, y, 780f, 84f, UIColors.Panel, UIColors.TextPrimary, () =>
                    {
                        AudioDirector.SfxVolume = AudioDirector.SfxVolume > 0f ? 0f : AudioDirector.DefaultSfx;
                        OpenSettingsSheet();
                    });
                y -= 100f;
                MakeButton("LanguageButton2", panel, Loc.T("menu.language"), 0f, y, 780f, 84f, UIColors.Panel, UIColors.TextPrimary, () =>
                {
                    Game.SetLanguage(Loc.Current == Deadzone.Data.Language.Turkish ? Deadzone.Data.Language.English : Deadzone.Data.Language.Turkish);
                    OpenSettingsSheet();
                });
            });
        }

        private void OpenSheet(string titleKey, Action<RectTransform> fill)
        {
            CloseSheet();
            Image dim = NewImage("SheetDim", layer, new Color(0f, 0f, 0f, 0.76f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            sheet = dim.gameObject;

            Image panel = NewImage("SheetPanel", dim.transform, UIColors.Panel);
            AnchorMid(panel.rectTransform, 0f, 0f, 900f, 1280f);
            TMP_Text title = NewText("SheetTitle", panel.transform, Loc.T(titleKey), 46f, UIColors.Gold, FontStyles.Bold);
            Anchor(title.rectTransform, 0.06f, 0.86f, 0.94f, 0.96f);
            fill(panel.rectTransform);
            MakeButton("SheetClose", panel.transform, Loc.T("popup.close"), 0f, -470f, 420f, 96f, UIColors.MilitaryGreen, UIColors.TextPrimary, CloseSheet);
        }

        private void CloseSheet()
        {
            if (sheet == null) return;
            buttons.RemoveAll(button => button == null || button.transform.IsChildOf(sheet.transform));
            Destroy(sheet);
            sheet = null;
        }

        // ------------------------------------------------------------------ animation

        private void Update()
        {
            if (!built) return;
            if (layer != null)
            {
                CanvasGroup group = layer.GetComponent<CanvasGroup>();
                if (group != null && fade < 1f)
                {
                    fade = Mathf.Clamp01(fade + Time.unscaledDeltaTime * 1.4f);
                    group.alpha = fade;
                }
            }
            if (art != null && !AccessibilitySettings.ReduceMotion)
            {
                zoom += zoomDirection * Time.unscaledDeltaTime * 0.006f;
                if (zoom >= 1.05f) { zoom = 1.05f; zoomDirection = -1; }
                else if (zoom <= 1f) { zoom = 1f; zoomDirection = 1; }
                art.rectTransform.localScale = Vector3.one * zoom;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            SceneManager.sceneLoaded -= OnStaticSceneLoaded;
            Teardown();
        }

        // ------------------------------------------------------------------ helpers

        private Button MakeButton(string name, Transform parent, string label, float x, float y, float width, float height,
            Color background, Color foreground, Action onClick, float fontSize = 30f)
        {
            Image image = NewImage(name, parent, background);
            AnchorMid(image.rectTransform, x, y, width, height);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var text = NewText(name + "_Label", image.transform, label, fontSize, foreground, FontStyles.Bold);
            Stretch(text.rectTransform, 4f);
            if (onClick != null) button.onClick.AddListener(() => onClick());
            buttons.Add(button);
            return button;
        }

        private Button MakeAnchoredButton(string name, Transform parent, string label, float x0, float y0, float x1, float y1,
            Color background, Color foreground, Action onClick, float fontSize = 24f)
        {
            Image image = NewImage(name, parent, background);
            Anchor(image.rectTransform, x0, y0, x1, y1);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var text = NewText(name + "_Label", image.transform, label, fontSize, foreground, FontStyles.Bold);
            Stretch(text.rectTransform, 4f);
            if (onClick != null) button.onClick.AddListener(() => onClick());
            buttons.Add(button);
            return button;
        }

        private static RawImage NewRawImage(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RawImage>();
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

        private static void Anchor(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void AnchorMid(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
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

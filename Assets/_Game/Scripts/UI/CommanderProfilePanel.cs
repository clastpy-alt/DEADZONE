using System;
using System.Linq;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Heroes;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Deadzone.UI
{
    public sealed class CommanderProfilePanel : MonoBehaviour
    {
        private static readonly Color Surface = UIColors.Hex("#15252C");
        private static readonly Color Card = UIColors.Hex("#20343B");
        private static readonly Color Teal = UIColors.Hex("#83D8C4");
        private static CommanderProfilePanel instance;

        private readonly TMP_Text[] values = new TMP_Text[5];
        private readonly Image[] tabs = new Image[3];
        private readonly RectTransform[] pages = new RectTransform[3];
        private readonly Button[] officers = new Button[3];
        private readonly Image[] officerPortraits = new Image[3];
        private readonly TMP_Text[] officerNames = new TMP_Text[3];
        private readonly string[] officerIds = new string[3];
        private RectTransform safeArea;
        private Rect lastSafeArea;
        private Vector2Int lastResolution;
        private Image avatar, portrait;
        private RectTransform energyFill;
        private TMP_Text playerName, playerId, level, title, energy, alliance, focus, copyStatus;
        private string displayedHero;
        private float copyStatusUntil;

        public static void Open()
        {
            if (Game.Player == null || Game.Profile == null) return;
            Game.Profile.Refresh();
            if (instance == null)
            {
                var root = new GameObject(nameof(CommanderProfilePanel), typeof(RectTransform), typeof(Canvas),
                    typeof(CanvasScaler), typeof(GraphicRaycaster));
                root.SetActive(false);
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 75;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080, 1920);
                scaler.matchWidthOrHeight = 0.5f;
                instance = root.AddComponent<CommanderProfilePanel>();
                instance.Build();
            }

            instance.displayedHero = null;
            instance.gameObject.SetActive(true);
            instance.SelectPage(0);
            instance.Refresh();
        }

        private void OnEnable()
        {
            GameEvents.PlayerProfileChanged += Refresh;
            GameEvents.PowerChanged += Refresh;
            GameEvents.ResourceChanged += OnResourceChanged;
            GameEvents.LanguageChanged += OnLanguageChanged;
            ApplySafeArea();
        }

        private void OnDisable()
        {
            GameEvents.PlayerProfileChanged -= Refresh;
            GameEvents.PowerChanged -= Refresh;
            GameEvents.ResourceChanged -= OnResourceChanged;
            GameEvents.LanguageChanged -= OnLanguageChanged;
            copyStatusUntil = 0f;
            copyStatus.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Close();
            if (copyStatus.gameObject.activeSelf && Time.unscaledTime >= copyStatusUntil)
                copyStatus.gameObject.SetActive(false);
            ApplySafeArea();
        }

        private void OnResourceChanged(ResourceType resource, long _)
        {
            if (resource == ResourceType.Energy) RefreshEnergy();
        }

        private void OnLanguageChanged()
        {
            foreach (TMP_Text label in safeArea.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.gameObject.name.StartsWith("loc/", StringComparison.Ordinal))
                    label.text = Loc.T(label.gameObject.name.Substring(4));
            }
            Refresh();
        }

        private void Build()
        {
            Plate(transform, "Backdrop", UIColors.Background, 0, 0, 1, 1).raycastTarget = true;
            safeArea = Area(transform, "SafeArea", 0, 0, 1, 1);

            Plate(safeArea, "Identity", Surface, .045f, .881f, .955f, .976f);
            Plate(safeArea, "IdentityAccent", Teal, .045f, .881f, .051f, .976f);
            Plate(safeArea, "AvatarFrame", UIColors.Gold, .069f, .898f, .204f, .96f);
            avatar = Plate(safeArea, "Avatar", UIColors.TextPrimary, .073f, .9f, .2f, .958f);
            avatar.preserveAspect = true;
            playerId = Text(safeArea, "PlayerId", 21, UIColors.Silver, TextAlignmentOptions.MidlineLeft, .226f, .944f, .588f, .966f);
            ActionButton(safeArea, "profile.screen.copy", CopyId, .59f, .94f, .706f, .967f);
            copyStatus = Label(safeArea, "profile.screen.copied", 20, Teal, TextAlignmentOptions.MidlineRight, .488f, .856f, .948f, .877f);
            copyStatus.gameObject.SetActive(false);
            playerName = Text(safeArea, "PlayerName", 42, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft, .226f, .914f, .716f, .943f);
            var energyTrack = Plate(safeArea, "EnergyTrack", UIColors.Background, .226f, .891f, .706f, .911f).rectTransform;
            energyFill = Plate(energyTrack, "EnergyFill", UIColors.Hex("#2C6E66"), 0, 0, 1, 1).rectTransform;
            energy = Text(energyTrack, "Energy", 23, UIColors.TextPrimary, TextAlignmentOptions.Center, .025f, 0, .975f, 1);
            Plate(safeArea, "RankPanel", Card, .744f, .891f, .935f, .965f);
            level = Text(safeArea, "RankLevel", 28, UIColors.Gold, TextAlignmentOptions.Center, .755f, .930f, .924f, .959f);
            title = Text(safeArea, "RankTitle", 23, UIColors.TextPrimary, TextAlignmentOptions.Center, .755f, .897f, .924f, .929f);

            Plate(safeArea, "PortraitWell", UIColors.Hex("#171E22"), .045f, .366f, .955f, .85f);
            Plate(safeArea, "PortraitSide", Surface, .045f, .366f, .304f, .85f);
            portrait = Plate(safeArea, "CommanderPortrait", UIColors.TextPrimary, .24f, .366f, .953f, .85f);
            portrait.preserveAspect = true;
            Plate(safeArea, "PortraitAccent", Teal, .045f, .844f, .304f, .85f);
            focus = Text(safeArea, "OfficerName", 33, Teal, TextAlignmentOptions.MidlineLeft, .071f, .694f, .293f, .814f);
            var portraitButton = ActionButton(safeArea, "profile.screen.portrait", () => SelectPage(1), .069f, .442f, .286f, .482f);
            portraitButton.gameObject.name = "PortraitButton";
            ActionButton(safeArea, "profile.titles", OpenDetails, .069f, .391f, .286f, .431f);

            string[] tabKeys = { "profile.screen.overview", "profile.screen.officers", "profile.screen.posts" };
            for (int i = 0; i < tabKeys.Length; i++)
            {
                int page = i;
                float x = .045f + i * .307f;
                tabs[i] = ActionButton(safeArea, tabKeys[i], () => SelectPage(page), x, .311f, x + .296f, .357f).image;
                pages[i] = Area(safeArea, "Page" + i, .045f, .083f, .955f, .304f);
                Plate(pages[i], "PageBackground", Surface, 0, 0, 1, 1);
            }

            alliance = Text(pages[0], "Alliance", 23, UIColors.Silver, TextAlignmentOptions.MidlineLeft, .035f, .77f, .965f, .965f);
            string[] statKeys = { "hud.power", "profile.screen.base_level", "profile.screen.wins", "profile.screen.zombies", "profile.screen.marches" };
            for (int i = 0; i < statKeys.Length; i++)
            {
                float x = .03f + .19f * i;
                var card = Plate(pages[0], "StatCard" + i, Card, x, .28f, x + .174f, .755f).rectTransform;
                Plate(card, "StatAccent", Teal, .095f, .83f, .34f, .865f);
                values[i] = Text(card, "Value", 34, UIColors.TextPrimary, TextAlignmentOptions.MidlineLeft, .095f, .33f, .93f, .78f);
                Label(card, statKeys[i], 21, UIColors.Silver, TextAlignmentOptions.MidlineLeft, .095f, .085f, .93f, .33f);
            }
            ActionButton(pages[0], "profile.screen.details", OpenDetails, .71f, .065f, .968f, .228f);

            for (int i = 0; i < officers.Length; i++)
            {
                int slot = i;
                float x = .032f + .318f * i;
                var officer = Plate(pages[1], "Officer" + i, Card, x, .095f, x + .3f, .905f);
                officer.raycastTarget = true;
                officers[i] = officer.gameObject.AddComponent<Button>();
                officers[i].targetGraphic = officer;
                officers[i].onClick.AddListener(() => ShowOfficer(officerIds[slot]));
                officerPortraits[i] = Plate(officer.transform, "OfficerAvatar", Color.white, .095f, .29f, .905f, .94f);
                officerPortraits[i].preserveAspect = true;
                officerNames[i] = Text(officer.transform, "OfficerName", 25, UIColors.TextPrimary, TextAlignmentOptions.Center, .05f, .05f, .95f, .28f);
            }

            Label(pages[2], "profile.screen.posts_offline", 28, UIColors.Silver, TextAlignmentOptions.Center, .09f, .27f, .91f, .73f);
            ActionButton(safeArea, "profile.screen.back", Close, .045f, .016f, .337f, .067f, Teal);
            ActionButton(safeArea, "nav.inventory", () => { Close(); InventoryPanel.Open(); }, .353f, .016f, .641f, .067f);
            ActionButton(safeArea, "hud.settings", () => { Close(); SettingsPanel.Open(); }, .657f, .016f, .955f, .067f);
        }

        private void Refresh()
        {
            if (Game.Player == null || Game.Profile == null) return;
            var player = Game.Player;
            var profile = Game.Profile;
            string id = player.playerId ?? string.Empty;
            playerId.text = $"{Loc.T("profile.id")} · {id.Substring(0, Math.Min(8, id.Length))}";
            playerName.text = profile.Name;
            level.text = $"{Loc.T("hud.level")} {profile.Level} · {string.Format(Loc.T("profile.vip"), profile.Vip)}";
            title.text = Loc.T(string.IsNullOrEmpty(profile.Title) ? "profile.screen.commander" : "title." + profile.Title);
            avatar.sprite = Game.Heroes?.GetDefinition("marcus")?.avatar;
            avatar.enabled = avatar.sprite != null;
            RefreshEnergy();

            var stats = profile.GetStats();
            values[0].text = NumberFormatter.Compact(player.combatPower);
            values[1].text = (Game.Buildings?.GetLevel("headquarters") ?? 0).ToString();
            values[2].text = NumberFormatter.Compact(stats.battlesWon);
            values[3].text = NumberFormatter.Compact(stats.zombiesKilled);
            values[4].text = NumberFormatter.Compact(stats.marches);
            string affiliation = Game.Alliance != null && Game.Alliance.Joined
                ? $"[{Game.Alliance.State.tag}] {Game.Alliance.State.name}"
                : Loc.T("profile.none");
            alliance.text = $"{Loc.T("nav.alliance")} · {affiliation}";

            var roster = Game.Heroes?.Owned.Where(hero => hero != null && Game.Heroes.GetDefinition(hero.heroId) != null)
                .OrderByDescending(hero => Game.Heroes.GetPower(hero.heroId)).Take(officers.Length).ToArray();
            for (int i = 0; i < officers.Length; i++)
            {
                bool present = roster != null && i < roster.Length;
                officers[i].gameObject.SetActive(present);
                if (!present) continue;
                var entry = roster[i];
                var hero = Game.Heroes.GetDefinition(entry.heroId);
                officerIds[i] = entry.heroId;
                officerPortraits[i].sprite = hero.avatar != null ? hero.avatar : hero.portrait;
                officerPortraits[i].enabled = officerPortraits[i].sprite != null;
                officerNames[i].text = $"{Loc.T(hero.nameKey)} · {entry.level}";
            }

            ShowOfficer(displayedHero ?? (Game.Heroes?.Get("marcus") != null ? "marcus" : roster?.FirstOrDefault()?.heroId));
        }

        private void ShowOfficer(string heroId)
        {
            displayedHero = heroId;
            HeroDefinition selected = string.IsNullOrEmpty(heroId) ? null : Game.Heroes?.GetDefinition(heroId);
            portrait.sprite = selected?.portrait;
            portrait.enabled = portrait.sprite != null;
            focus.text = Loc.T(selected == null ? "profile.title" : selected.nameKey);
        }

        private void RefreshEnergy()
        {
            long current = Game.Wallet?.Get(ResourceType.Energy) ?? 0;
            long capacity = Game.Wallet?.GetCapacity(ResourceType.Energy) ?? 0;
            energy.text = $"{Loc.T("res.energy")}  {current:N0} / {capacity:N0}";
            energyFill.anchorMax = new Vector2(capacity > 0 ? Mathf.Clamp01((float)current / capacity) : 0, 1);
        }

        private void SelectPage(int page)
        {
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].gameObject.SetActive(i == page);
                tabs[i].color = i == page ? Teal : Card;
                tabs[i].GetComponentInChildren<TMP_Text>().color = i == page ? UIColors.Background : UIColors.TextPrimary;
            }
        }

        private void CopyId()
        {
            string id = Game.Player?.playerId;
            if (string.IsNullOrEmpty(id)) return;
            GUIUtility.systemCopyBuffer = id;
            copyStatusUntil = Time.unscaledTime + 2f;
            copyStatus.gameObject.SetActive(true);
        }

        private void OpenDetails()
        {
            Close();
            MilitaryPanel.Open(MilitaryPanel.Tab.Profile);
        }

        private void Close() => gameObject.SetActive(false);

        private void ApplySafeArea()
        {
            var resolution = new Vector2Int(Screen.width, Screen.height);
            Rect area = Screen.safeArea;
            if (area == lastSafeArea && resolution == lastResolution) return;
            if (resolution.x <= 0 || resolution.y <= 0 || area.width <= 0 || area.height <= 0) return;
            lastSafeArea = area;
            lastResolution = resolution;
            safeArea.anchorMin = new Vector2(area.xMin / resolution.x, area.yMin / resolution.y);
            safeArea.anchorMax = new Vector2(area.xMax / resolution.x, area.yMax / resolution.y);
        }

        private static RectTransform Area(Transform parent, string name, float left, float bottom, float right, float top)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Image Plate(Transform parent, string name, Color color, float left, float bottom, float right, float top)
        {
            var image = Area(parent, name, left, bottom, right, top).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Text(Transform parent, string name, float size, Color color, TextAlignmentOptions alignment,
            float left, float bottom, float right, float top)
        {
            var text = Area(parent, name, left, bottom, right, top).gameObject.AddComponent<TextMeshProUGUI>();
            text.alignment = alignment;
            text.fontSize = size;
            text.fontSizeMax = size;
            text.fontSizeMin = size * .64f;
            text.enableAutoSizing = true;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.richText = false;
            text.raycastTarget = false;
            text.color = color;
            return text;
        }

        private static TMP_Text Label(Transform parent, string key, float size, Color color, TextAlignmentOptions alignment,
            float left, float bottom, float right, float top)
        {
            var label = Text(parent, "loc/" + key, size, color, alignment, left, bottom, right, top);
            label.text = Loc.T(key);
            return label;
        }

        private static Button ActionButton(Transform parent, string key, Action action,
            float left, float bottom, float right, float top, Color? color = null)
        {
            var image = Plate(parent, key, color ?? Card, left, bottom, right, top);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => action());
            Label(image.transform, key, 26, color.HasValue ? UIColors.Background : UIColors.TextPrimary,
                TextAlignmentOptions.Center, .065f, .06f, .935f, .94f);
            return button;
        }
    }
}

using Deadzone.Core;
using Deadzone.Heroes;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// One card of the hero grid: frame in the hero's rank colour, portrait, class tag (top left), rank tag (top right), name, level, stars,
    /// a green arrow when a level-up is possible and a red dot when something can be done with the hero. A hero that is not owned yet is
    /// dimmed and shows its shard progress instead of a level. Portraits are placeholders until the final art arrives (object "Portrait_PH").
    /// </summary>
    public sealed class HeroCardTile : MonoBehaviour
    {
        public struct Info
        {
            public HeroDefinition definition;
            public HeroInstanceData hero;   // null = not owned yet
            public bool canLevelUp, hasBook;
            public int shards, unlockCost;
        }

        public Button Button { get; private set; }
        public string HeroId { get; private set; }

        /// <summary>Short military-style class tag; not translated on purpose (like the rank codes R / SR / SSR / UR).</summary>
        public static string ClassCode(HeroClass heroClass)
        {
            switch (heroClass)
            {
                case HeroClass.Sniper: return "SNP";
                case HeroClass.HeavyWeapons: return "HVY";
                case HeroClass.Medic: return "MED";
                case HeroClass.Engineer: return "ENG";
                case HeroClass.DroneOperator: return "DRN";
                default: return "INF";
            }
        }

        public static HeroCardTile Create(Transform parent, Info info)
        {
            HeroDefinition def = info.definition;
            bool owned = info.hero != null;
            string heroName = Loc.T(def.nameKey);
            Color rank = owned ? RarityStyle.ColorOf(def.rarity) : UIColors.TextSecondary;

            var root = new GameObject("HeroCard_" + def.heroId, typeof(RectTransform), typeof(Image), typeof(Button));
            root.transform.SetParent(parent, false);
            var frame = root.GetComponent<Image>();
            frame.color = Color.Lerp(rank, Color.black, owned ? 0.12f : 0.45f);
            var tile = root.AddComponent<HeroCardTile>();
            tile.Button = root.GetComponent<Button>();
            tile.Button.targetGraphic = frame;
            tile.HeroId = def.heroId;

            Image inner = MilitaryPanel.NewImage("Inner", root.transform, Color.Lerp(UIColors.Background, rank, owned ? 0.32f : 0.08f));
            MilitaryPanel.Stretch(inner.rectTransform, 3, 3, 3, 3);
            inner.raycastTarget = false;
            Image glow = MilitaryPanel.NewImage("Glow", inner.transform, UIColors.WithAlpha(Color.Lerp(rank, Color.white, 0.25f), owned ? 0.22f : 0.05f));
            Anchor(glow.rectTransform, 0f, 0.45f, 1f, 1f);
            glow.raycastTarget = false;

            // portrait (placeholder art)
            Image portrait = MilitaryPanel.NewImage("Portrait_PH", inner.transform, Color.white);
            Anchor(portrait.rectTransform, 0.04f, 0.26f, 0.96f, 0.97f);
            portrait.raycastTarget = false;
            TMP_Text initials = MilitaryPanel.NewText(portrait.transform, "?", 96, UIColors.WithAlpha(UIColors.TextPrimary, 0.85f), TextAlignmentOptions.Center);
            MilitaryPanel.Stretch(initials.rectTransform, 0, 0, 0, 0);
            initials.fontStyle = FontStyles.Bold;
            initials.raycastTarget = false;
            HeroPortrait.Apply(portrait, initials, def, heroName, useAvatar: true);
            if (!owned)
            {
                Color c = portrait.color;
                portrait.color = new Color(c.r * 0.5f, c.g * 0.5f, c.b * 0.5f, 1f);
            }

            // info strip
            Image shade = MilitaryPanel.NewImage("Shade", inner.transform, new Color(0f, 0f, 0f, 0.62f));
            Anchor(shade.rectTransform, 0f, 0f, 1f, 0.36f);
            shade.raycastTarget = false;
            TMP_Text nameText = Label(shade.transform, heroName, 26, UIColors.TextPrimary, 0f, 0.64f, 1f, 1f, 4f);
            nameText.fontStyle = FontStyles.Bold;
            string levelLine = owned
                ? string.Format(Loc.T("heroes.grid.cardlevel"), info.hero.level)
                : string.Format(Loc.T("recruit.shards"), info.shards, info.unlockCost);
            TMP_Text levelText = Label(shade.transform, levelLine, owned ? 28 : 22, owned ? UIColors.Gold : UIColors.TextSecondary, 0f, 0.32f, owned && info.canLevelUp ? 0.78f : 1f, 0.64f, 4f);

            var starRow = new GameObject("Stars", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            starRow.transform.SetParent(shade.transform, false);
            Anchor((RectTransform)starRow.transform, 0.06f, 0.03f, 0.94f, 0.32f);
            var layout = starRow.GetComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = true;
            layout.spacing = 2; layout.childAlignment = TextAnchor.MiddleCenter;
            var pips = new Image[5];
            for (int i = 0; i < pips.Length; i++)
            {
                Image pip = MilitaryPanel.NewImage("Star" + i, starRow.transform, UIColors.Gold);
                pip.sprite = HeroGridArt.Star;
                pip.preserveAspect = true;
                pip.raycastTarget = false;
                pips[i] = pip;
            }
            HeroPortrait.SetStars(pips, owned ? info.hero.stars : 0);

            // tags
            Image classTag = MilitaryPanel.NewImage("ClassTag", inner.transform, new Color(0f, 0f, 0f, 0.7f));
            Anchor(classTag.rectTransform, 0.04f, 0.855f, 0.38f, 0.97f);
            classTag.raycastTarget = false;
            Label(classTag.transform, ClassCode(def.heroClass), 22, UIColors.TextPrimary, 0f, 0f, 1f, 1f, 2f);
            Image rankTag = MilitaryPanel.NewImage("RankTag", inner.transform, new Color(0f, 0f, 0f, 0.7f));
            Anchor(rankTag.rectTransform, 0.60f, 0.855f, 0.96f, 0.97f);
            rankTag.raycastTarget = false;
            TMP_Text rankText = Label(rankTag.transform, RarityStyle.HeroCode(def.rarity), 22, rank, 0f, 0f, 1f, 1f, 2f);
            rankText.fontStyle = FontStyles.Bold;

            // "can level up" arrow and the red dot
            if (owned && info.canLevelUp)
            {
                Image arrow = MilitaryPanel.NewImage("LevelUpArrow", shade.transform, UIColors.Hex("#6BE08F"));
                arrow.sprite = HeroGridArt.ArrowUp;
                arrow.preserveAspect = true;
                arrow.raycastTarget = false;
                Anchor(arrow.rectTransform, 0.78f, 0.34f, 0.96f, 0.62f);
            }
            if (owned && (info.canLevelUp || (info.hasBook && info.hero.level < HeroRules.MaxLevel)))
            {
                Image dot = MilitaryPanel.NewImage("Dot", root.transform, UIColors.Hex("#FF5A2A"));
                dot.sprite = HeroGridArt.Circle;
                dot.raycastTarget = false;
                var rt = dot.rectTransform;
                rt.anchorMin = rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(30f, 30f);
                rt.anchoredPosition = new Vector2(-4f, -4f);
            }
            return tile;
        }

        private static TMP_Text Label(Transform parent, string text, float size, Color color, float x0, float y0, float x1, float y1, float inset)
        {
            TMP_Text t = MilitaryPanel.NewText(parent, text, size, color, TextAlignmentOptions.Center);
            Anchor(t.rectTransform, x0, y0, x1, y1);
            t.rectTransform.offsetMin = new Vector2(inset, 0f);
            t.rectTransform.offsetMax = new Vector2(-inset, 0f);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true;
            t.fontSizeMin = 12;
            t.fontSizeMax = size;
            t.raycastTarget = false;
            return t;
        }

        internal static void Anchor(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            rt.anchorMin = new Vector2(x0, y0);
            rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>Small generated sprites (the UI font has no symbols, so stars and arrows are drawn here). Created once, tinted by Image.color.</summary>
    public static class HeroGridArt
    {
        private const int Size = 64;
        private static Sprite star, circle, arrowUp, chevronDown;

        public static Sprite Star => star != null ? star : star = Make("HeroGrid_Star", InStar);
        public static Sprite Circle => circle != null ? circle : circle = Make("HeroGrid_Circle", (u, v) => (u - 32f) * (u - 32f) + (v - 32f) * (v - 32f) <= 30f * 30f);
        public static Sprite ArrowUp => arrowUp != null ? arrowUp : arrowUp = Make("HeroGrid_ArrowUp", InDoubleChevron);
        public static Sprite ChevronDown => chevronDown != null ? chevronDown : chevronDown = Make("HeroGrid_ChevronDown", (u, v) => v >= 16f && v <= 46f && Mathf.Abs(u - 32f) <= (v - 16f) / 30f * 22f);

        private static Sprite Make(string name, System.Func<float, float, bool> inside)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    int hits = 0; // 3x3 samples per pixel for smooth edges
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                            if (inside(x + (sx + 0.5f) / 3f, y + (sy + 0.5f) / 3f)) hits++;
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(255 * hits / 9));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private static bool InStar(float u, float v)
        {
            // five-point star: point-in-polygon on 10 vertices (outer 30, inner 12.5)
            const int n = 10;
            bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = StarVertex(i), b = StarVertex(j);
                if ((a.y > v) != (b.y > v) && u < (b.x - a.x) * (v - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        private static Vector2 StarVertex(int i)
        {
            float radius = i % 2 == 0 ? 30f : 12.5f;
            float angle = Mathf.PI / 2f + i * Mathf.PI / 5f;
            return new Vector2(32f + Mathf.Cos(angle) * radius, 33f + Mathf.Sin(angle) * radius);
        }

        private static bool InDoubleChevron(float u, float v)
        {
            float d = Mathf.Abs(u - 32f);
            if (d > 26f) return false;
            // two stacked up-chevrons, 8 px thick
            return Mathf.Abs(v - (50f - d)) <= 4.5f || Mathf.Abs(v - (31f - d)) <= 4.5f;
        }
    }

    /// <summary>Keeps the cards of a GridLayoutGroup square-ish: 4 columns, cell width from the width of the scroll content.</summary>
    public sealed class HeroGridCellFitter : UIBehaviour
    {
        public GridLayoutGroup grid;
        public float aspect = 1.4f;

        protected override void OnEnable() { base.OnEnable(); Fit(); }
        protected override void OnRectTransformDimensionsChange() { base.OnRectTransformDimensionsChange(); Fit(); }

        public void Fit()
        {
            if (grid == null) return;
            float width = ((RectTransform)transform).rect.width - grid.padding.horizontal - grid.spacing.x * (grid.constraintCount - 1);
            if (width <= 0f) return;
            float cell = Mathf.Floor(width / grid.constraintCount);
            grid.cellSize = new Vector2(cell, Mathf.Round(cell * aspect));
        }
    }
}

using Deadzone.Core;
using Deadzone.Heroes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>One entry of the hero list: avatar, name, class, rank, level, power and stars.</summary>
    public sealed class HeroRowView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text initials;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text classText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private Image[] starPips;

        public Button Button => button;

        public void Bind(Button rowButton, Image portraitImage, TMP_Text initialsText, TMP_Text name, TMP_Text heroClass, TMP_Text level, Image[] pips)
        {
            button = rowButton;
            portrait = portraitImage;
            initials = initialsText;
            nameText = name;
            classText = heroClass;
            levelText = level;
            starPips = pips;
        }

        public void Set(HeroDefinition definition, HeroInstanceData hero, long power)
        {
            string heroName = Loc.T(definition.nameKey);
            HeroPortrait.Apply(portrait, initials, definition, heroName, useAvatar: true);
            nameText.text = heroName;
            string code = RarityStyle.HeroCode(definition.rarity);
            Color rank = RarityStyle.ColorOf(definition.rarity);
            classText.text = $"<color=#{ColorUtility.ToHtmlStringRGB(rank)}><b>{code}</b></color>  {Loc.T(definition.ClassKey)}";
            levelText.text = hero != null
                ? string.Format(Loc.T("heroes.level"), hero.level, HeroRules.MaxLevel) + "   " + string.Format(Loc.T("heroes.power"), NumberFormatter.Compact(power))
                : Loc.T("common.locked") + "   " + string.Format(Loc.T("recruit.shards"), Game.HeroProgression.Shards(definition.heroId), Game.HeroProgression.UnlockCost(definition));
            HeroPortrait.SetStars(starPips, hero?.stars ?? 0);
        }
    }

    /// <summary>Shared portrait and star rendering for the hero list and detail screen.</summary>
    public static class HeroPortrait
    {
        public static void Apply(Image image, TMP_Text initials, HeroDefinition definition, string heroName, bool useAvatar = false)
        {
            Sprite sprite = useAvatar && definition.avatar != null ? definition.avatar : definition.portrait;
            if (sprite == null)
            {
                string packIcon = definition.heroClass switch
                {
                    HeroClass.InfantryCommander => "infantry",
                    HeroClass.Sniper => "sniper",
                    HeroClass.HeavyWeapons => "heavy",
                    _ => null
                };
                if (packIcon != null) sprite = UiIcons.GetFromPack("classes", packIcon);
            }

            image.sprite = sprite;
            image.preserveAspect = true;
            image.color = sprite != null ? Color.white : definition.portraitColor;
            if (initials != null)
            {
                initials.gameObject.SetActive(sprite == null);
                initials.text = string.IsNullOrEmpty(heroName) ? "?" : heroName.Substring(0, 1).ToUpperInvariant();
            }
        }

        public static void SetStars(Image[] pips, int stars)
        {
            if (pips == null) return;
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i].color = i < stars ? UIColors.Gold : UIColors.WithAlpha(UIColors.TextSecondary, 0.3f);
            }
        }
    }
}

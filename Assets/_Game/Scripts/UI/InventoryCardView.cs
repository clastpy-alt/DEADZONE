using Deadzone.Core;
using Deadzone.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>One card of the inventory grid: icon, name, amount and a rarity-coloured frame. Items that cannot be used yet look dimmed.</summary>
    public sealed class InventoryCardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Outline frame;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text letter;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private Image stripe;
        [SerializeField] private CanvasGroup group;

        public Button Button => button;

        public void Bind(Button cardButton, Image bg, Outline outline, Image iconImage, TMP_Text letterText, TMP_Text name, TMP_Text amount, Image rarityStripe, CanvasGroup canvasGroup)
        {
            button = cardButton;
            background = bg;
            frame = outline;
            icon = iconImage;
            letter = letterText;
            nameText = name;
            amountText = amount;
            stripe = rarityStripe;
            group = canvasGroup;
        }

        public void Set(ItemDefinition item, int amount)
        {
            Color rarity = RarityStyle.ColorOf(item.rarity);
            ItemIcon.Apply(icon, letter, item);
            bool resourcePack = item.category == ItemCategory.ResourcePack;
            string resource = resourcePack ? Loc.T("res." + item.effectResource.ToString().ToLowerInvariant()) : null;
            nameText.text = resourcePack ? string.Format(Loc.T("inventory.card.pack"), resource) : item.GetName();
            string stackCount = "×" + NumberFormatter.Compact(amount);
            amountText.text = resourcePack ? "+" + NumberFormatter.Compact(item.effectValue) + "   " + stackCount : stackCount;
            nameText.fontSizeMax = 30f;
            amountText.color = UIColors.TextPrimary;
            stripe.color = rarity;
            if (frame != null) frame.effectColor = UIColors.WithAlpha(UIColors.Silver, 0.20f);
            if (group != null) group.alpha = item.IsUsable || item.IsHeroProgressionCurrency ? 1f : 0.8f;
        }
    }

    /// <summary>Icon lookup shared by the item card and detail view.</summary>
    public static class ItemIcon
    {
        public static void Apply(Image image, TMP_Text letter, ItemDefinition item)
        {
            Sprite sprite = item.icon != null ? item.icon : GetDefaultSprite(item);
            image.sprite = sprite;
            image.enabled = sprite != null;
            image.preserveAspect = true;
            if (letter != null)
            {
                letter.gameObject.SetActive(sprite == null);
                string name = item.GetName();
                letter.text = string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpperInvariant();
                letter.color = UIColors.WithAlpha(RarityStyle.ColorOf(item.rarity), 0.9f);
            }
        }

        private static Sprite GetDefaultSprite(ItemDefinition item)
        {
            string packIcon = null;
            switch (item.category)
            {
                case ItemCategory.HeroXpBook: packIcon = "xp_book"; break;
                case ItemCategory.ConstructionSpeedup:
                case ItemCategory.ResearchSpeedup:
                case ItemCategory.TrainingSpeedup: packIcon = "speedup"; break;
                case ItemCategory.Equipment: packIcon = "equipment"; break;
                case ItemCategory.HeroShard: packIcon = "hero_fragment"; break;
                case ItemCategory.Special: packIcon = "special_chest"; break;
                case ItemCategory.RecruitmentTicket:
                    Sprite ticket = UiIcons.GetFromPack("system", "battle_pass");
                    if (ticket != null) return ticket;
                    break;
            }

            if (packIcon != null)
            {
                Sprite sprite = UiIcons.GetFromPack("items", packIcon);
                if (sprite != null) return sprite;
            }

            Sprite hudIcon = UiIcons.Get(item.UiIconName);
            return hudIcon == null && item.category == ItemCategory.ResourcePack
                ? UiIcons.GetFromPack("items", "resource_pack")
                : hudIcon;
        }
    }
}

using Deadzone.Core;
using Deadzone.Data;
using UnityEngine;

namespace Deadzone.Inventory
{
    /// <summary>
    /// One kind of item (data only). The effect is described by data (effect + resource + value), the rules live in InventoryService.
    /// Items whose system does not exist yet keep ItemEffect.None and can therefore not be used.
    /// </summary>
    [CreateAssetMenu(menuName = "DEADZONE/Item", fileName = "Item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        public const int DefaultMaxStack = 999999;

        public string itemId;
        /// <summary>Loc key. Templates ("item.name.pack") get their arguments from the effect value, see GetName.</summary>
        public string nameKey;
        public ItemCategory category;
        public Rarity rarity;
        /// <summary>Optional own icon. Empty = the HUD icon set is used (UiIconName) or a letter.</summary>
        public Sprite icon;
        public int maxStack = DefaultMaxStack;
        public ItemEffect effect;
        public ResourceType effectResource;
        /// <summary>Resource units, experience points or seconds - depending on the effect/category.</summary>
        public long effectValue;
        public int starterAmount;
        /// <summary>Development placeholder (asset name ends with _PH and the shown name says so).</summary>
        public bool placeholder;

        public bool IsUsable => effect != ItemEffect.None;
        public bool IsHeroProgressionCurrency => !placeholder &&
            (category == ItemCategory.HeroShard || category == ItemCategory.RecruitmentTicket || category == ItemCategory.AbilityBook);

        public ItemTargetKind TargetKind
        {
            get
            {
                switch (effect)
                {
                    case ItemEffect.HeroExperience: return ItemTargetKind.Hero;
                    case ItemEffect.ConstructionSpeedup: return ItemTargetKind.Construction;
                    case ItemEffect.ResearchSpeedup: return ItemTargetKind.Research;
                    case ItemEffect.TrainingSpeedup: return ItemTargetKind.Training;
                    case ItemEffect.GeneralSpeedup:  return ItemTargetKind.AnyQueue;
                    default: return ItemTargetKind.None;
                }
            }
        }

        public string CategoryKey
        {
            get
            {
                switch (category)
                {
                    case ItemCategory.ResourcePack: return "item.cat.resource";
                    case ItemCategory.HeroXpBook: return "item.cat.xp";
                    case ItemCategory.ConstructionSpeedup: return "item.cat.construction";
                    case ItemCategory.ResearchSpeedup: return "item.cat.research";
                    case ItemCategory.TrainingSpeedup: return "item.cat.training";
                    case ItemCategory.Equipment: return "item.cat.equipment";
                    case ItemCategory.HeroShard: return "item.cat.shard";
                    case ItemCategory.RecruitmentTicket: return "recruit.ticket";
                    case ItemCategory.AbilityBook: return "item.cat.ability";
                    case ItemCategory.VipPoints: return "item.cat.vippoints";
                    case ItemCategory.OfficerXp: return "item.cat.officerxp";
                    case ItemCategory.CommanderToken: return "item.cat.token";
                    case ItemCategory.GatherBoost: return "item.cat.gatherboost";
                    case ItemCategory.ShardChest: return "item.cat.chest";
                    case ItemCategory.Scrap: return "item.cat.scrap";
                    default: return "item.cat.special";
                }
            }
        }

        public string RarityKey => "item.rarity." + rarity.ToString().ToLowerInvariant();

        /// <summary>Name for the current language. Templates receive the numbers of the item.</summary>
        public string GetName()
        {
            string template = Loc.T(nameKey);
            switch (category)
            {
                case ItemCategory.ResourcePack:
                    if (effect == ItemEffect.AddRandomResource)
                        return string.Format(template, effectValue.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.'));
                    return string.Format(template, Loc.T("res." + effectResource.ToString().ToLowerInvariant()), effectValue.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.'));
                case ItemCategory.HeroXpBook:
                    return string.Format(template, effectValue);
                case ItemCategory.ConstructionSpeedup:
                case ItemCategory.ResearchSpeedup:
                case ItemCategory.TrainingSpeedup:
                case ItemCategory.GeneralSpeedup:
                    return string.Format(template, FormatMinutes(effectValue));
                case ItemCategory.VipPoints:
                case ItemCategory.OfficerXp:
                case ItemCategory.GatherBoost:
                case ItemCategory.ShardChest:
                case ItemCategory.CommanderToken:
                    return string.Format(template, effectValue.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.'));
                case ItemCategory.Scrap:
                    return template;
                default:
                    return template;
            }
        }

        public string GetDescription()
        {
            if (category == ItemCategory.HeroShard && !placeholder) return Loc.T("recruit.shard.help");
            if (category == ItemCategory.RecruitmentTicket) return Loc.T("recruit.ticket.help");
            if (category == ItemCategory.AbilityBook) return Loc.T("item.desc.ability_book");
            switch (effect)
            {
                case ItemEffect.GrantResource:
                    return string.Format(Loc.T("item.desc.grant"), effectValue, Loc.T("res." + effectResource.ToString().ToLowerInvariant()));
                case ItemEffect.HeroExperience:
                    return string.Format(Loc.T("item.desc.xp"), effectValue);
                case ItemEffect.ConstructionSpeedup:
                    return string.Format(Loc.T("item.desc.construction"), FormatMinutes(effectValue));
                case ItemEffect.ResearchSpeedup:
                    return string.Format(Loc.T("item.desc.research"), FormatMinutes(effectValue));
                case ItemEffect.TrainingSpeedup:
                    return string.Format(Loc.T("item.desc.training"), FormatMinutes(effectValue));
                case ItemEffect.GeneralSpeedup:
                    return string.Format(Loc.T("item.desc.general"), FormatMinutes(effectValue));
                case ItemEffect.AddVipPoints:
                    return string.Format(Loc.T("item.desc.vippoints"), effectValue);
                case ItemEffect.AddRandomResource:
                    return string.Format(Loc.T("item.desc.randompack"), effectValue);
                default:
                    return Loc.T("item.desc.locked");
            }
        }

        private static string FormatMinutes(long seconds) =>
            seconds >= 3600 ? $"{seconds / 3600}s" : $"{seconds / 60}dk";

        /// <summary>Name of an existing HUD icon (Resources/Icons) or null; no new artwork is needed for the first items.</summary>
        public string UiIconName
        {
            get
            {
                switch (category)
                {
                    case ItemCategory.ResourcePack: return UI.UiIcons.ForResource(effectResource);
                    case ItemCategory.HeroXpBook: return "nav_heroes";
                    case ItemCategory.ConstructionSpeedup: return "side_construction";
                    case ItemCategory.ResearchSpeedup:     return "side_research";
                    case ItemCategory.TrainingSpeedup:     return "nav_troops";
                    case ItemCategory.GeneralSpeedup:      return "hud_speed";
                    case ItemCategory.VipPoints:           return "hud_vip";
                    case ItemCategory.OfficerXp:           return "nav_heroes";
                    case ItemCategory.CommanderToken:      return "nav_heroes";
                    case ItemCategory.GatherBoost:         return "res_wood";
                    case ItemCategory.ShardChest:          return "nav_heroes";
                    case ItemCategory.Scrap:               return "res_steel";
                    default: return null;
                }
            }
        }
    }
}

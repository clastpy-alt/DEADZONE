using System.Collections.Generic;
using Deadzone.Data;
using UnityEngine;

namespace Deadzone.UI
{
    /// <summary>
    /// Looks up imported UI sprites and falls back to the generated HUD set for existing icon names.
    /// </summary>
    public static class UiIcons
    {
        public const string ResourceFolder = "Icons/";
        private const string PackFolder = "DeadzoneIconPack/";

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static Sprite white;

        public static Sprite Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return GetHudPackIcon(name) ?? Load(ResourceFolder + name);
        }

        internal static Sprite GetFromPack(string category, string name) =>
            Load($"{PackFolder}{category}/{category}_{name}");

        private static Sprite Load(string path)
        {
            if (Cache.TryGetValue(path, out Sprite cached) && cached != null) return cached;

            Sprite sprite = Resources.Load<Sprite>(path);
            if (sprite != null) Cache[path] = sprite;
            return sprite;
        }

        private static Sprite GetHudPackIcon(string name)
        {
            switch (name)
            {
                case "nav_base": return GetFromPack("navigation", "base");
                case "nav_heroes": return GetFromPack("navigation", "heroes");
                case "nav_troops": return GetFromPack("navigation", "troops");
                case "nav_inventory": return GetFromPack("navigation", "inventory");
                case "nav_world": return GetFromPack("navigation", "world");
                case "nav_alliance": return GetFromPack("navigation", "alliance");
                case "nav_shop": return GetFromPack("navigation", "shop");
                case "res_food": return GetFromPack("resources", "food");
                case "res_steel": return GetFromPack("resources", "steel");
                case "res_fuel": return GetFromPack("resources", "fuel");
                case "res_gold": return GetFromPack("resources", "gold");
                case "res_diamond": return GetFromPack("resources", "diamonds");
                case "side_missions": return GetFromPack("system", "quests");
                case "side_events": return GetFromPack("system", "events");
                case "side_daily": return GetFromPack("system", "daily_reward");
                case "side_battlepass": return GetFromPack("system", "battle_pass");
                case "hud_gear": return GetFromPack("system", "settings");
                case "hud_vip": return GetFromPack("system", "vip");
                case "hud_lock": return GetFromPack("status", "locked");
                default: return null;
            }
        }

        /// <summary>1x1 world unit white sprite (pivot left-centre) for bars drawn in world space.</summary>
        public static Sprite WhiteBar
        {
            get
            {
                if (white == null)
                {
                    white = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0f, 0.5f), 4f);
                    white.name = "WhiteBar";
                }
                return white;
            }
        }

        public static string ForResource(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Food: return "res_food";
                case ResourceType.Wood: return "res_wood";
                case ResourceType.Steel: return "res_steel";
                case ResourceType.Fuel: return "res_fuel";
                case ResourceType.Gold: return "res_gold";
                case ResourceType.Diamonds: return "res_diamond";
                default: return null;
            }
        }

        public static string ForFeature(HudFeature feature)
        {
            switch (feature)
            {
                case HudFeature.Base: return "nav_base";
                case HudFeature.Heroes: return "nav_heroes";
                case HudFeature.Troops: return "nav_troops";
                case HudFeature.TroopTraining: return "nav_troops";
                case HudFeature.Inventory: return "nav_inventory";
                case HudFeature.World: return "nav_world";
                case HudFeature.Alliance: return "nav_alliance";
                case HudFeature.Shop: return "nav_shop";
                case HudFeature.ConstructionQueue: return "side_construction";
                case HudFeature.ResearchQueue: return "side_research";
                case HudFeature.Missions: return "side_missions";
                case HudFeature.Vip: return "hud_vip";
                case HudFeature.Events: return "side_events";
                case HudFeature.EventCalendar: return "side_calendar";
                case HudFeature.DailyRewards: return "side_daily";
                case HudFeature.BattlePass: return "side_battlepass";
                case HudFeature.SpecialOffers: return "side_offers";
                default: return null;
            }
        }
    }
}

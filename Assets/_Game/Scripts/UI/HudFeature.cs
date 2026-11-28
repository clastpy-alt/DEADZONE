using Deadzone.Core;

namespace Deadzone.UI
{
    public enum HudFeature
    {
        Base, Heroes, Troops, Inventory, World, Alliance, Shop,
        ConstructionQueue, ResearchQueue, TroopTraining, Missions, Vip,
        Events, EventCalendar, DailyRewards, BattlePass, SpecialOffers
    }

    /// <summary>
    /// Single source of truth for which HUD buttons work. Unlock a feature here when its
    /// system exists (and add its case to Open). Everything else shows as locked.
    /// </summary>
    public static class FeatureRouter
    {
        public static bool IsAvailable(HudFeature feature)
        {
            return feature == HudFeature.Base || feature == HudFeature.ConstructionQueue || feature == HudFeature.Heroes || feature == HudFeature.Inventory
                || feature == HudFeature.Troops || feature == HudFeature.TroopTraining
                || feature == HudFeature.World || feature == HudFeature.ResearchQueue
                || feature == HudFeature.Missions || feature == HudFeature.Events || feature == HudFeature.EventCalendar || feature == HudFeature.DailyRewards
                || feature == HudFeature.Shop || feature == HudFeature.Vip || feature == HudFeature.BattlePass || feature == HudFeature.SpecialOffers
                || feature == HudFeature.Alliance;
        }

        public static string NameKey(HudFeature feature)
        {
            switch (feature)
            {
                case HudFeature.Base: return "nav.base";
                case HudFeature.Heroes: return "nav.heroes";
                case HudFeature.Troops: return "nav.troops";
                case HudFeature.Inventory: return "nav.inventory";
                case HudFeature.World: return "nav.world";
                case HudFeature.Alliance: return "nav.alliance";
                case HudFeature.Shop: return "nav.shop";
                case HudFeature.ConstructionQueue: return "side.construction";
                case HudFeature.ResearchQueue: return "side.research";
                case HudFeature.TroopTraining: return "side.training";
                case HudFeature.Missions: return "side.missions";
                case HudFeature.Vip: return "side.vip";
                case HudFeature.Events: return "side.events";
                case HudFeature.EventCalendar: return "side.calendar";
                case HudFeature.DailyRewards: return "side.daily";
                case HudFeature.BattlePass: return "side.battlepass";
                case HudFeature.SpecialOffers: return "side.offers";
                default: return string.Empty;
            }
        }

        public static void Open(HudFeature feature)
        {
            if (!IsAvailable(feature))
            {
                ToastView.Warn(Loc.T(NameKey(feature)) + ": " + Loc.T("feature.locked"));
                return;
            }

            switch (feature)
            {
                case HudFeature.Base:
                    var camera = UnityEngine.Object.FindAnyObjectByType<IsometricCameraController>();
                    if (camera != null) camera.ResetView();
                    break;
                case HudFeature.ConstructionQueue:
                    ConstructionQueuePanel.Open();
                    break;
                case HudFeature.Heroes:
                    HeroesPanel.Open();
                    break;
                case HudFeature.Inventory:
                    InventoryPanel.Open();
                    break;
                case HudFeature.Troops:
                    MilitaryPanel.Open(MilitaryPanel.Tab.Battle);
                    break;
                case HudFeature.World:
                    MilitaryPanel.Open(MilitaryPanel.Tab.Map);
                    break;
                case HudFeature.ResearchQueue:
                    MilitaryPanel.Open(MilitaryPanel.Tab.Research);
                    break;
                case HudFeature.Missions:
                    MilitaryPanel.Open(MilitaryPanel.Tab.Quests);
                    break;
                case HudFeature.Events:
                    MilitaryPanel.Open(MilitaryPanel.Tab.Events);
                    break;
                case HudFeature.EventCalendar:
                    MilitaryPanel.Open(MilitaryPanel.Tab.Calendar);
                    break;
                case HudFeature.DailyRewards:
                    MilitaryPanel.Open(MilitaryPanel.Tab.Daily);
                    break;
                case HudFeature.Shop:
                case HudFeature.SpecialOffers:
                    MilitaryPanel.Open(MilitaryPanel.Tab.Shop);
                    break;
                case HudFeature.Alliance:
                    MilitaryPanel.Open(MilitaryPanel.Tab.Alliance);
                    break;
                case HudFeature.Vip:
                    MilitaryPanel.Open(MilitaryPanel.Tab.Vip);
                    break;
                case HudFeature.BattlePass:
                    MilitaryPanel.Open(MilitaryPanel.Tab.Pass);
                    break;
                case HudFeature.TroopTraining:
                    MilitaryPanel.Open(MilitaryPanel.Tab.Troops);
                    break;
            }
        }
    }
}

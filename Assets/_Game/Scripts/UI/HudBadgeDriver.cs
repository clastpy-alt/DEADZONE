using Deadzone.Core;
using UnityEngine;

namespace Deadzone.UI
{
    /// <summary>
    /// Keeps <see cref="HudBadges"/> fresh: cheap 1 s poll plus immediate refresh on the events that can
    /// change a claimable count. Lives on a single DontDestroyOnLoad object created by HudBadges.
    /// </summary>
    public sealed class HudBadgeDriver : MonoBehaviour
    {
        private float nextPoll;

        private void OnEnable()
        {
            GameEvents.InventoryChanged += Refresh;
            GameEvents.HeroChanged += OnHeroChanged;
            GameEvents.ConstructionChanged += Refresh;
            GameEvents.GameStateChanged += OnGameStateChanged;
            HudBadges.Refresh();
        }

        private void OnDisable()
        {
            GameEvents.InventoryChanged -= Refresh;
            GameEvents.HeroChanged -= OnHeroChanged;
            GameEvents.ConstructionChanged -= Refresh;
            GameEvents.GameStateChanged -= OnGameStateChanged;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextPoll) return;
            nextPoll = Time.unscaledTime + 1f;
            HudBadges.Refresh();
        }

        private void OnHeroChanged(string heroId) => Refresh();
        private void OnGameStateChanged(GameState oldState, GameState newState) => Refresh();
        private void Refresh() => HudBadges.Refresh();
    }
}

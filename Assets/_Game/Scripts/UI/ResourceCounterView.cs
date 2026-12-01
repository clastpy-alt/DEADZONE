using Deadzone.Core;
using Deadzone.Data;
using TMPro;
using UnityEngine;

namespace Deadzone.UI
{
    public sealed class ResourceCounterView : MonoBehaviour
    {
        [SerializeField] private ResourceType type;
        [SerializeField] private TMP_Text valueText;
        private AnimatedCounter counter;

        public void Configure(ResourceType resourceType, TMP_Text text)
        {
            type = resourceType;
            valueText = text;
        }

        public void SetType(ResourceType resourceType)
        {
            type = resourceType;
        }

        private void OnEnable()
        {
            Game.EnsureInitialized();
            GameEvents.ResourceChanged += OnResourceChanged;

            TooltipTrigger tooltip = GetComponent<TooltipTrigger>();
            if (tooltip != null) tooltip.SetProvider(BuildTooltip);

            Refresh();
        }

        private void OnDisable()
        {
            GameEvents.ResourceChanged -= OnResourceChanged;
        }

        private void OnResourceChanged(ResourceType changed, long amount)
        {
            if (changed == type) Refresh(true);
        }

        private string BuildTooltip()
        {
            string name = Loc.T("res." + type.ToString().ToLowerInvariant());
            return $"{name}: {Game.Wallet.Get(type):N0} / {Game.Wallet.GetCapacity(type):N0}";
        }

        /// <summary>On enable the number snaps; later wallet changes roll (AnimatedCounter, added here when the prefab has none).</summary>
        private void Refresh(bool animate = false)
        {
            if (valueText == null || Game.Wallet == null) return;
            if (counter == null && !TryGetComponent(out counter)) counter = gameObject.AddComponent<AnimatedCounter>();
            counter.Bind(valueText);
            counter.SetValue(Game.Wallet.Get(type), animate);
        }
    }
}

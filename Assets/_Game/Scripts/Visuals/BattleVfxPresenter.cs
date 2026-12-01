using Deadzone.Audio;
using Deadzone.UI;
using Deadzone.VFX;
using UnityEngine;

namespace Deadzone.Visuals
{
    /// <summary>
    /// VFX-001 integration: puts the pooled battle effects on the presentation stage. Effect-only;
    /// no simulation, rewards or walker counts change. Reduced motion keeps the sounds but skips the particles.
    /// </summary>
    public sealed class BattleVfxPresenter : MonoBehaviour
    {
        public const float VolleyInterval = 1.1f;

        private BattleVfxPool pool;
        private WorldMapZombieCrowd crowd;
        private int walkerCount;
        private int volleys;
        private float nextVolley;
        private int seed = 4177;

        public static BattleVfxPresenter Attach(Transform stageRoot, int walkers, WorldMapZombieCrowd crowd = null)
        {
            var go = new GameObject("BattleVfxPresenter");
            go.transform.SetParent(stageRoot, false);
            var presenter = go.AddComponent<BattleVfxPresenter>();
            presenter.pool = new BattleVfxPool(go.transform);
            presenter.walkerCount = Mathf.Max(1, walkers);
            presenter.crowd = crowd;
            presenter.nextVolley = Time.time + 0.6f;
            return presenter;
        }

        private void Update()
        {
            if (pool == null || Time.time < nextVolley) return;
            nextVolley = Time.time + VolleyInterval;

            var slots = BattlePresentationStage.LineSlots(walkerCount);
            if (slots.Count == 0) return;
            seed = seed * 1103515245 + 12345;
            int slotIndex = Mathf.Abs(seed % slots.Count);
            Vector3 slot = slots[slotIndex];
            volleys++;

            // ANIM-001: the shared humanoid controller already has Idle/Walk/Attack/Death; the stage drives them.
            crowd?.SetTrigger(slotIndex, "Attack");
            if (volleys % 4 == 0) crowd?.SetTrigger(slotIndex + 1, "Death");
            Vector3 hit = transform.position + slot + Vector3.up * 1f;

            if (!Core.AccessibilitySettings.ReduceMotion)
            {
                pool.PlayExplosion(hit);
                pool.PlayTracer(hit + Vector3.up * 0.4f);
            }
            SoundService.PlayUi("battle.hit"); // placeholder tone until a licensed clip is added
        }

        private void OnDestroy()
        {
            if (pool != null) pool.Clear();
            pool = null;
        }
    }
}

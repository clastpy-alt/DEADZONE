using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.VFX
{
    /// <summary>
    /// Fixed-size pool for the battle effects (VFX-001). Instances are created once, reused at new
    /// positions, and never exceed their per-kind cap; the oldest is taken when the pool is full.
    /// </summary>
    public sealed class BattleVfxPool
    {
        public const int ExplosionCap = 24;
        public const int TracerCap = 32;
        public const int DustCap = 16;

        private readonly Dictionary<BattleVfxKind, List<ParticleSystem>> pools = new Dictionary<BattleVfxKind, List<ParticleSystem>>();
        private readonly Dictionary<BattleVfxKind, int> cursors = new Dictionary<BattleVfxKind, int>();
        private readonly Transform root;

        public BattleVfxPool(Transform parent = null)
        {
            root = new GameObject("[BattleVfxPool]").transform;
            if (parent != null) root.SetParent(parent, false);
            foreach (BattleVfxKind kind in new[] { BattleVfxKind.Explosion, BattleVfxKind.Tracer, BattleVfxKind.DeathDust })
            {
                pools[kind] = new List<ParticleSystem>(CapFor(kind));
                cursors[kind] = 0;
            }
        }

        public static int CapFor(BattleVfxKind kind)
        {
            switch (kind)
            {
                case BattleVfxKind.Explosion: return ExplosionCap;
                case BattleVfxKind.Tracer: return TracerCap;
                default: return DustCap;
            }
        }

        public int Count(BattleVfxKind kind) => pools.TryGetValue(kind, out List<ParticleSystem> list) ? list.Count : 0;

        /// <summary>Plays the effect at a world position. Never throws and never exceeds the cap.</summary>
        public ParticleSystem Spawn(BattleVfxKind kind, Vector3 position)
        {
            if (!pools.TryGetValue(kind, out List<ParticleSystem> list)) return null;
            ParticleSystem system;
            if (list.Count < CapFor(kind))
            {
                GameObject go = BattleVfxPresets.Create(kind);
                go.transform.SetParent(root, false);
                system = go.GetComponent<ParticleSystem>();
                list.Add(system);
            }
            else
            {
                int index = cursors[kind] % list.Count;
                cursors[kind] = index + 1;
                system = list[index];
            }

            if (system == null) return null;
            system.transform.position = position;
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (Application.isPlaying) system.Play();
            return system;
        }

        public void PlayExplosion(Vector3 position) => Spawn(BattleVfxKind.Explosion, position);
        public void PlayTracer(Vector3 position) => Spawn(BattleVfxKind.Tracer, position);
        public void PlayDeathDust(Vector3 position) => Spawn(BattleVfxKind.DeathDust, position);

        /// <summary>Destroys every pooled instance (scene teardown / tests).</summary>
        public void Clear()
        {
            if (root != null)
            {
                if (Application.isPlaying) Object.Destroy(root.gameObject);
                else Object.DestroyImmediate(root.gameObject);
            }
            foreach (List<ParticleSystem> list in pools.Values) list.Clear();
        }
    }
}

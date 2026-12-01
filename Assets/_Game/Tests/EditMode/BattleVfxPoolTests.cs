using Deadzone.VFX;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    public sealed class BattleVfxPoolTests
    {
        private BattleVfxPool pool;

        [SetUp]
        public void SetUp() => pool = new BattleVfxPool();

        [TearDown]
        public void TearDown() => pool.Clear();

        [Test]
        public void Spawn_StopsAtThePerKindCap()
        {
            for (int i = 0; i < BattleVfxPool.ExplosionCap + 10; i++) pool.PlayExplosion(Vector3.one * i);
            Assert.AreEqual(BattleVfxPool.ExplosionCap, pool.Count(BattleVfxKind.Explosion));
            Assert.AreEqual(BattleVfxPool.ExplosionCap, BattleVfxPool.CapFor(BattleVfxKind.Explosion));
        }

        [Test]
        public void FullPool_ReusesExistingInstances()
        {
            ParticleSystem first = null;
            for (int i = 0; i < BattleVfxPool.TracerCap; i++)
            {
                ParticleSystem spawned = pool.Spawn(BattleVfxKind.Tracer, Vector3.zero);
                if (first == null) first = spawned;
            }
            Assert.AreEqual(BattleVfxPool.TracerCap, pool.Count(BattleVfxKind.Tracer));

            ParticleSystem reused = pool.Spawn(BattleVfxKind.Tracer, Vector3.up * 5f);
            Assert.IsNotNull(reused);
            Assert.AreEqual(BattleVfxPool.TracerCap, pool.Count(BattleVfxKind.Tracer), "no extra instance is created");
            Assert.AreEqual(new Vector3(0f, 5f, 0f), reused.transform.position, "the reused effect moves to the new position");
        }

        [Test]
        public void Kinds_AreSeparate_AndUnknownKindIsSafe()
        {
            pool.PlayExplosion(Vector3.zero);
            pool.PlayDeathDust(Vector3.zero);
            Assert.AreEqual(1, pool.Count(BattleVfxKind.Explosion));
            Assert.AreEqual(0, pool.Count(BattleVfxKind.Tracer));
            Assert.AreEqual(1, pool.Count(BattleVfxKind.DeathDust));
            Assert.IsNull(pool.Spawn((BattleVfxKind)99, Vector3.zero), "unknown kind returns null instead of throwing");
        }

        [Test]
        public void Presets_UseAUrpCompatibleParticleMaterial()
        {
            foreach (BattleVfxKind kind in new[] { BattleVfxKind.Explosion, BattleVfxKind.Tracer, BattleVfxKind.DeathDust })
            {
                GameObject go = BattleVfxPresets.Create(kind);
                try
                {
                    var renderer = go.GetComponent<ParticleSystemRenderer>();
                    Assert.IsNotNull(renderer, kind + " has no particle renderer");
                    Assert.IsNotNull(renderer.sharedMaterial, kind + " has no material; URP draws the built-in default as magenta");
                    StringAssert.Contains("Universal Render Pipeline", renderer.sharedMaterial.shader.name,
                        kind + " must use a URP particle shader");
                }
                finally
                {
                    Object.DestroyImmediate(go);
                }
            }
        }
    }
}

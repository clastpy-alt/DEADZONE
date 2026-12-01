using UnityEngine;

namespace Deadzone.VFX
{
    public enum BattleVfxKind
    {
        Explosion,
        Tracer,
        DeathDust
    }

    /// <summary>
    /// Builds the three core battle effects in code (VFX-001). No prefab or texture assets are needed;
    /// names carry the _PH marker until licensed art replaces them. Tuned for Android (small overdraw,
    /// short lifetimes, hard particle caps).
    /// </summary>
    public static class BattleVfxPresets
    {
        private const string MaterialResourcePath = "Effects/Fx_Additive_PH";
        private static Material particleMaterial;

        /// <summary>
        /// URP-compatible particle material. Creating a ParticleSystem from code leaves the renderer with Unity's
        /// built-in default particle material, which URP does not support and draws as magenta squares
        /// (seen in Docs/Screenshots/graphics_overhaul_v20/13_battle_zombie_line.png).
        /// </summary>
        public static Material ParticleMaterial
        {
            get
            {
                if (particleMaterial != null) return particleMaterial;
                particleMaterial = Resources.Load<Material>(MaterialResourcePath);
                if (particleMaterial != null) return particleMaterial;

                // Fallback keeps the effect visible (soft white particles) even if the resource is stripped.
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                if (shader == null) return null;
                particleMaterial = new Material(shader) { name = "BattleParticle_PH" };
                particleMaterial.SetFloat("_Surface", 1f);
                particleMaterial.SetFloat("_Blend", 2f);
                particleMaterial.SetFloat("_ZWrite", 0f);
                particleMaterial.SetOverrideTag("RenderType", "Transparent");
                particleMaterial.renderQueue = 3000;
                return particleMaterial;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => particleMaterial = null;

        public static GameObject Create(BattleVfxKind kind)
        {
            var go = new GameObject(PresetName(kind));
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = ParticleMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;

            ParticleSystem.EmissionModule emission = system.emission;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;

            switch (kind)
            {
                case BattleVfxKind.Explosion:
                    main.duration = 0.6f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.62f, 0.2f), new Color(0.9f, 0.25f, 0.1f));
                    main.maxParticles = 64;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)32) });
                    break;
                case BattleVfxKind.Tracer:
                    main.duration = 0.15f;
                    main.startLifetime = 0.12f;
                    main.startSpeed = 0f;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.6f));
                    main.maxParticles = 32;
                    shape.shapeType = ParticleSystemShapeType.Cone;
                    shape.angle = 4f;
                    emission.rateOverTime = 0f;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)16) });
                    break;
                default: // DeathDust
                    main.duration = 0.8f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.55f, 0.55f, 0.6f));
                    main.maxParticles = 48;
                    shape.shapeType = ParticleSystemShapeType.Hemisphere;
                    shape.radius = 0.4f;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)20) });
                    break;
            }

            // URP material is assigned above; the built-in default particle material is magenta in URP.
            return go;
        }

        public static string PresetName(BattleVfxKind kind) => kind + "_PH";
    }
}

using System.IO;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Mobile particle effect prefabs (placeholders, "_PH"): few particles, one shared unlit material, no collision, lights or trails.
    /// Budget enforced by <see cref="Validate"/> and an EditMode test. Idempotent: existing prefabs are kept.
    /// </summary>
    public static class MobileEffectsTools
    {
        public const int MaxParticlesPerEffect = 32;
        private const string Folder = EditorPaths.Root + "/Prefabs/Effects";
        private const string ArtFolder = EditorPaths.Root + "/Art/Effects";
        private const string TexturePath = ArtFolder + "/SoftDot_PH.png";
        private const string ResourcesEffectsFolder = EditorPaths.Resources + "/Effects";
        // The material lives in Resources so runtime-created battle particles can use it too (the built-in
        // default particle material is unsupported in URP and renders magenta).
        private const string MaterialPath = ResourcesEffectsFolder + "/Fx_Additive_PH.mat";

        private struct Fx { public string Name; public Color Color; public float Life, Speed, Size; public int Count; public bool Burst; }

        private static readonly Fx[] Effects =
        {
            new Fx { Name = "Fx_MuzzleFlash_PH", Color = new Color(1f, 0.8f, 0.4f, 1f), Life = 0.12f, Speed = 2f, Size = 0.35f, Count = 4, Burst = true },
            new Fx { Name = "Fx_HitSpark_PH", Color = new Color(1f, 0.55f, 0.2f, 1f), Life = 0.3f, Speed = 4f, Size = 0.12f, Count = 10, Burst = true },
            new Fx { Name = "Fx_Dust_PH", Color = new Color(0.6f, 0.55f, 0.45f, 0.5f), Life = 0.9f, Speed = 0.8f, Size = 0.6f, Count = 8, Burst = true },
            new Fx { Name = "Fx_Smoke_PH", Color = new Color(0.35f, 0.35f, 0.35f, 0.45f), Life = 2f, Speed = 0.6f, Size = 0.9f, Count = 16, Burst = false },
            new Fx { Name = "Fx_HealPulse_PH", Color = new Color(0.3f, 1f, 0.5f, 0.8f), Life = 0.8f, Speed = 1.2f, Size = 0.25f, Count = 12, Burst = true }
        };

        [MenuItem("Tools/DEADZONE/Generate Mobile Effects", priority = 61)]
        public static void Generate()
        {
            EditorPaths.EnsureFolder(Folder);
            EditorPaths.EnsureFolder(ArtFolder);
            EditorPaths.EnsureFolder(ResourcesEffectsFolder);
            Material material = EnsureMaterial();
            int created = 0;
            foreach (Fx fx in Effects)
            {
                string path = Folder + "/" + fx.Name + ".prefab";
                if (File.Exists(path)) continue;
                var go = new GameObject(fx.Name);
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.duration = Mathf.Max(fx.Life, 1f);
                main.loop = !fx.Burst;
                main.startLifetime = fx.Life;
                main.startSpeed = fx.Speed;
                main.startSize = fx.Size;
                main.startColor = fx.Color;
                main.maxParticles = Mathf.Min(MaxParticlesPerEffect, fx.Count * (fx.Burst ? 1 : 2));
                main.playOnAwake = !fx.Burst;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = ps.emission;
                emission.rateOverTime = fx.Burst ? 0f : fx.Count / fx.Life;
                if (fx.Burst) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)fx.Count) });
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 25f;
                shape.radius = 0.05f;
                var fade = ps.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                                 new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
                fade.color = gradient;
                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                PrefabUtility.SaveAsPrefabAsset(go, path);
                Object.DestroyImmediate(go);
                created++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[DEADZONE] Mobile effects: " + created + " created.");
        }

        private static Material EnsureMaterial()
        {
            if (!File.Exists(TexturePath))
            {
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                        float a = Mathf.Clamp01(1f - d);
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                File.WriteAllBytes(TexturePath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(TexturePath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
                importer.maxTextureSize = 64;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            var existing = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (existing != null) return existing;
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var material = new Material(shader) { name = "Fx_Additive_PH" };
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f); // additive
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = 3000;
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }

        /// <summary>Problems with any effect prefab: too many particles, collision, lights, trails or sub-emitters.</summary>
        public static System.Collections.Generic.List<string> Validate()
        {
            var problems = new System.Collections.Generic.List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (ParticleSystem ps in prefab.GetComponentsInChildren<ParticleSystem>(true))
                {
                    if (ps.main.maxParticles > MaxParticlesPerEffect) problems.Add($"{path}: {ps.main.maxParticles} particles > {MaxParticlesPerEffect}");
                    if (ps.collision.enabled) problems.Add(path + ": collision enabled");
                    if (ps.lights.enabled) problems.Add(path + ": particle lights enabled");
                    if (ps.trails.enabled) problems.Add(path + ": trails enabled");
                    if (ps.subEmitters.enabled) problems.Add(path + ": sub emitters enabled");
                }
            }
            return problems;
        }
    }
}

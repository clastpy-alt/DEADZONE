using System.IO;
using Deadzone.Visuals;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// GFX-006: builds the TITAN HUNT visual prototype from the Stone Golem (Fab, git-ignored). The vendor prefab and materials stay
    /// untouched: a copied material is re-tinted to DEADZONE's look (dark grey mutated armour, controlled red-orange infection glow)
    /// and a separate prefab gets the procedural idle. Kept OUT of Resources so it never ships in a build. Re-running overwrites the
    /// same two assets (no duplicates). Visual only: no boss stats, rewards or mechanics.
    /// </summary>
    public static class TitanPrototypeTools
    {
        public const string Root = "Assets/_Game/Art/Fab/StoneGolem/";
        public const string SourcePrefab = Root + "prefab/SKM_Golem (2).prefab";      // vendor lava variant
        public const string SourceMaterial = Root + "materials/M_Stone_Golem.mat";
        public const string Folder = Root + "Titan";
        public const string MaterialPath = Folder + "/M_Titan_Infected.mat";
        public const string PrefabPath = Folder + "/Titan_StoneGolem_Infected.prefab";

        public static readonly Color ArmourBase = new Color(0.15f, 0.155f, 0.165f);
        public static readonly Color InfectionGlow = new Color(1f, 0.2f, 0.05f);
        public static readonly Color EyeGlow = new Color(1f, 0.1f, 0.04f);

        [MenuItem("Tools/DEADZONE/Fab/Build Titan Prototype (Stone Golem)")]
        public static void Build()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefab);
            var sourceMaterial = AssetDatabase.LoadAssetAtPath<Material>(SourceMaterial);
            if (source == null || sourceMaterial == null)
            {
                Debug.LogWarning("[DEADZONE] Stone Golem not installed under " + Root + " — nothing to build.");
                return;
            }
            Directory.CreateDirectory(Folder);

            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(sourceMaterial) { name = "M_Titan_Infected" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else material.CopyPropertiesFromMaterial(sourceMaterial);
            Tint(material);
            EditorUtility.SetDirty(material);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = "Titan_StoneGolem_Infected";
                foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = material;
                    r.sharedMaterials = mats;
                }
                if (instance.GetComponent<TitanIdleMotion>() == null) instance.AddComponent<TitanIdleMotion>();
                PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            }
            finally { Object.DestroyImmediate(instance); }
            AssetDatabase.SaveAssets();
            Debug.Log("[DEADZONE] Titan prototype -> " + PrefabPath);
        }

        /// <summary>DEADZONE virus-mutation look on the vendor Shader Graph properties (lava cracks become infection glow).</summary>
        public static void Tint(Material m)
        {
            Set(m, "_Base", ArmourBase);
            Set(m, "_Color_emisive", InfectionGlow);
            Set(m, "_eye_C", EyeGlow);
            SetF(m, "_lava", 0.7f);    // controlled glow, not molten lava
            SetF(m, "_eye", 28f);
            SetF(m, "_dirt", 0.22f);
            SetF(m, "_Snow", 0f);
        }

        private static void Set(Material m, string p, Color c) { if (m.HasProperty(p)) m.SetColor(p, c); }
        private static void SetF(Material m, string p, float v) { if (m.HasProperty(p)) m.SetFloat(p, v); }
    }
}

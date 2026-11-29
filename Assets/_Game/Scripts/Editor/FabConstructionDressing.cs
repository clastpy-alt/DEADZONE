using System.Collections.Generic;
using System.IO;
using Deadzone.Buildings;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Builds (or updates in place) the ConstructionDressingSet from the installed Dekogon Construction Vol. 1 props.
    /// Re-running never duplicates: the same asset is reused and its lists are rewritten. Missing prefabs are reported
    /// and skipped. The set lives in the git-ignored Fab folder, so a clean clone simply shows no dressing.
    /// </summary>
    public static class FabConstructionDressing
    {
        public const string PrefabFolder = FabConstructionImportRules.Root + "Construction_Vol01/Prefabs";
        public const string SetPath = FabConstructionImportRules.Root + "Resources/" + ConstructionSiteDressing.ResourcePath + ".asset";

        public static readonly string[] PerimeterNames =
        {
            "SM_construction_fence_01a", "SM_Roadblock_01a", "SM_Trafficbarrier_01a", "SM_ConstructionPylons_01a",
        };

        public static readonly string[] MaterialNames =
        {
            "SM_woodenpalette_01a", "SM_BrickPaletteStack_01a", "SM_CinderStack_Pallete_01a", "SM_ConcreteBag_01a",
            "SM_Rebar_01a", "SM_Crate_01a", "SM_Spool_01a", "SM_ConcretePipe_01a", "SM_OilBarrel_01a", "SM_LightGenerator_01a",
        };

        [MenuItem("Tools/DEADZONE/Fab/Build Construction Dressing Set")]
        public static void Build()
        {
            var missing = new List<string>();
            GameObject[] perimeter = Load(PerimeterNames, missing);
            GameObject[] material = Load(MaterialNames, missing);
            if (perimeter.Length == 0 && material.Length == 0)
            {
                Debug.LogWarning("[DEADZONE] Construction props not installed under " + PrefabFolder + " — nothing to build.");
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(SetPath));
            var set = AssetDatabase.LoadAssetAtPath<ConstructionDressingSet>(SetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<ConstructionDressingSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }
            set.perimeterProps = perimeter;
            set.materialProps = material;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[DEADZONE] Construction dressing set: {perimeter.Length} perimeter + {material.Length} material props" +
                      (missing.Count > 0 ? " · missing: " + string.Join(", ", missing) : string.Empty));
        }

        /// <summary>Re-applies FabConstructionImportRules to the installed Fab folders only (after rule changes or a reinstall).</summary>
        [MenuItem("Tools/DEADZONE/Fab/Reimport Construction + Golem Art")]
        public static void ReimportFabArt()
        {
            int count = 0;
            foreach (string root in new[] { FabConstructionImportRules.Root.TrimEnd('/'), FabConstructionImportRules.GolemRoot.TrimEnd('/') })
            {
                if (!AssetDatabase.IsValidFolder(root)) continue;
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D t:Model", new[] { root }))
                {
                    AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
                    count++;
                }
            }
            Debug.Log($"[DEADZONE] Reimported {count} Fab textures/models with the current import rules.");
        }

        private static GameObject[] Load(string[] names, List<string> missing)
        {
            var result = new List<GameObject>();
            foreach (string name in names)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "/" + name + ".prefab");
                if (prefab != null) result.Add(prefab);
                else missing.Add(name);
            }
            return result.ToArray();
        }
    }
}

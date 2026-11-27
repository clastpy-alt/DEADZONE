using System;
using System.Linq;
using Deadzone.Buildings;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Deadzone.EditorTools
{
    internal static class BlenderBuildingModels
    {
        internal const string ModelInstanceName = "BlenderModel";
        private const string ModelFolder = EditorPaths.Root + "/Art/Models/BlenderBuildings";

        [MenuItem("Tools/DEADZONE/Apply Blender Building Models")]
        internal static void Apply()
        {
            foreach (var spec in BuildingPrefabGenerator.Specs)
            {
                string modelPath = $"{ModelFolder}/{spec.FileName}.fbx";
                var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (importer == null || model == null) { Debug.Log($"[DEADZONE] No Blender model yet for {spec.FileName}: placeholder kept."); continue; }

                foreach (Material material in model.GetComponentsInChildren<MeshRenderer>(true)
                             .SelectMany(renderer => renderer.sharedMaterials).Distinct())
                {
                    if (material == null || !material.name.StartsWith("Mil_", StringComparison.Ordinal))
                        throw new InvalidOperationException($"Unexpected Blender material in {modelPath}");
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), material.name),
                        MilitaryMaterials.Get(material.name));
                }
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.isReadable = false;
                importer.SaveAndReimport();
                model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                ApplyToPrefab(spec, model);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[DEADZONE] Applied seven Blender building models with shared URP materials and seven visual tiers.");
        }

        private static void ApplyToPrefab(BuildingPrefabGenerator.Spec spec, GameObject model)
        {
            string prefabPath = BuildingPrefabGenerator.PrefabPath(spec);
            GameObject prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Transform visual = prefab.transform.Find(MilitaryModelGenerator.VisualName);
                var tiers = prefab.GetComponent<BuildingVisualTiers>();
                if (visual == null || tiers == null)
                    throw new InvalidOperationException($"Missing visual tier setup: {prefabPath}");
                Transform current = visual.Find(ModelInstanceName);
                var instance = current != null && PrefabUtility.GetCorrespondingObjectFromSource(current.gameObject) == model
                    ? current.gameObject
                    : (GameObject)PrefabUtility.InstantiatePrefab(model, visual);
                if (instance == null) throw new InvalidOperationException($"Could not instantiate {model.name}");
                // Point the authored entrance toward the Base camera's south-west starting view.
                instance.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                if (instance.transform.Find("Core")?.GetComponent<MeshRenderer>() == null)
                    throw new InvalidOperationException($"{model.name}: Core mesh missing.");

                var groups = new GameObject[BuildingVisualTiers.TierCount];
                for (int i = 0; i < groups.Length; i++)
                {
                    Transform group = instance.transform.Find($"Tier{i + 1}");
                    if (group == null || !group.TryGetComponent(out MeshRenderer renderer))
                        throw new InvalidOperationException($"{model.name}: Tier{i + 1} mesh missing.");
                    if (i == 0 && (renderer.bounds.size.x > spec.Width + 1.2f ||
                                   renderer.bounds.size.x < spec.Width - 0.5f ||
                                   renderer.bounds.size.z > spec.Depth + 1.2f ||
                                   Mathf.Abs(renderer.bounds.min.y) > 0.02f))
                        throw new InvalidOperationException($"{model.name}: invalid footprint {renderer.bounds}.");
                    groups[i] = group.gameObject;
                    group.gameObject.SetActive(i == 0);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(group.gameObject);
                }

                for (int i = visual.childCount - 1; i >= 0; i--)
                {
                    Transform child = visual.GetChild(i);
                    if (child != instance.transform) Object.DestroyImmediate(child.gameObject);
                }
                instance.name = ModelInstanceName;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                Transform oldFoundation = prefab.transform.Find("Foundation");
                if (oldFoundation != null) oldFoundation.gameObject.SetActive(false);
                tiers.Configure(groups);
                if (PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath) == null)
                    throw new InvalidOperationException($"Could not save {prefabPath}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }
    }
}

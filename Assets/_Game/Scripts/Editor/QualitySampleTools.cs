using System.IO;
using Deadzone.Buildings;
using Deadzone.Visuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// PHASE 09.5 quality sample: turns the Blender showcase assets (Headquarters_Q, Marcus_Q, Tile_Q) into materials, prefabs and the QualitySample scene.
    /// Idempotent and side by side: the game's current prefabs/scenes are NOT modified (switching the game over is a separate, approved step).
    /// </summary>
    public static class QualitySampleTools
    {
        public const string ShowcaseRoot = EditorPaths.Root + "/Art/Showcase";
        public const string HqModel = ShowcaseRoot + "/HQ/Headquarters_Q.fbx";
        public const string TileModel = ShowcaseRoot + "/Tile/Tile_Q.fbx";
        public const string MarcusModel = EditorPaths.Root + "/Art/Characters/Marcus_Q/Marcus_Q.fbx";
        public const string MaterialFolder = ShowcaseRoot + "/Materials";
        public const string PrefabFolder = EditorPaths.Root + "/Prefabs/Showcase";
        public const string HqPrefab = PrefabFolder + "/Headquarters_Q.prefab";
        public const string TilePrefab = PrefabFolder + "/Tile_Q.prefab";
        public const string MarcusPrefab = EditorPaths.Root + "/Prefabs/Characters/Marcus_Q.prefab";
        public const string ScenePath = EditorPaths.Scenes + "/QualitySample.unity";

        [MenuItem("Tools/DEADZONE/Build Quality Sample (PHASE 09.5)", priority = 63)]
        public static void BuildAll()
        {
            AssetDatabase.Refresh();
            ConfigureImports();
            EditorPaths.EnsureFolder(MaterialFolder);
            EditorPaths.EnsureFolder(PrefabFolder);
            CharacterPipelineTools.BuildSharedController();
            Debug.Log("[DEADZONE] HQ_Q prefab: " + BuildHeadquarters());
            Debug.Log("[DEADZONE] Marcus_Q prefab: " + BuildMarcus());
            Debug.Log("[DEADZONE] Tile_Q prefab: " + BuildTile());
            Debug.Log("[DEADZONE] QualitySample scene: " + BuildScene());
        }

        /// <summary>The import postprocessor only acts on a first import; this makes the sample's settings explicit and repeatable.</summary>
        public static void ConfigureImports()
        {
            foreach (string path in new[] { HqModel, TileModel, MarcusModel })
            {
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;
                bool character = path == MarcusModel;
                bool changed = importer.importCameras || importer.importLights || importer.isReadable || importer.materialImportMode != ModelImporterMaterialImportMode.None
                               || importer.meshCompression != ModelImporterMeshCompression.Medium || (!character && importer.importAnimation)
                               || (character && importer.animationType != ModelImporterAnimationType.Human);
                if (!changed) continue;
                importer.importCameras = false;
                importer.importLights = false;
                importer.isReadable = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.meshCompression = ModelImporterMeshCompression.Medium;
                if (!character) importer.importAnimation = false;
                else { importer.animationType = ModelImporterAnimationType.Human; importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; }
                importer.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------ materials
        public static Material EnsureMaterial(string name, string baseMap, string emissionMap, float smoothness)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(baseMap));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            if (!string.IsNullOrEmpty(emissionMap))
            {
                material.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(emissionMap));
                material.SetColor("_EmissionColor", Color.white * 1.8f);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void Assign(GameObject root, Material material)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var shared = new Material[Mathf.Max(1, renderer.sharedMaterials.Length)];
                for (int i = 0; i < shared.Length; i++) shared[i] = material;
                renderer.sharedMaterials = shared;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
        }

        // ------------------------------------------------------------------ headquarters (same visual contract as the game's building prefabs)
        public static string BuildHeadquarters()
        {
            if (File.Exists(HqPrefab)) return "exists";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(HqModel);
            if (model == null) return "model missing: " + HqModel;
            string source = EditorPaths.PrefabsBuildings + "/Headquarters.prefab";
            if (!AssetDatabase.CopyAsset(source, HqPrefab)) return "could not copy " + source;
            Material material = EnsureMaterial("DZ_Headquarters_Q", ShowcaseRoot + "/HQ/Headquarters_Q_BaseMap.png", ShowcaseRoot + "/HQ/Headquarters_Q_Emission.png", 0.18f);

            GameObject prefab = PrefabUtility.LoadPrefabContents(HqPrefab);
            try
            {
                Transform visual = prefab.transform.Find(MilitaryModelGenerator.VisualName);
                var tiers = prefab.GetComponent<BuildingVisualTiers>();
                if (visual == null || tiers == null) return "source prefab has no visual/tier setup";
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, visual);
                instance.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // same entrance direction as the Blender buildings
                Assign(instance, material);
                var groups = new GameObject[BuildingVisualTiers.TierCount];
                for (int i = 0; i < groups.Length; i++)
                {
                    Transform group = instance.transform.Find("Tier" + (i + 1));
                    if (group == null) return "Tier" + (i + 1) + " missing in the model";
                    groups[i] = group.gameObject;
                    group.gameObject.SetActive(i == 0);
                }
                for (int i = visual.childCount - 1; i >= 0; i--)
                    if (visual.GetChild(i) != instance.transform) Object.DestroyImmediate(visual.GetChild(i).gameObject);
                instance.name = BlenderBuildingModels.ModelInstanceName;
                Transform oldFoundation = prefab.transform.Find("Foundation");
                if (oldFoundation != null) oldFoundation.gameObject.SetActive(false);
                tiers.Configure(groups);
                PrefabUtility.SaveAsPrefabAsset(prefab, HqPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            return "created";
        }

        public static string BuildMarcus()
        {
            if (File.Exists(MarcusPrefab)) return "exists";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MarcusModel);
            if (model == null) return "model missing: " + MarcusModel;
            Material material = EnsureMaterial("DZ_Marcus_Q", EditorPaths.Root + "/Art/Characters/Marcus_Q/Marcus_Q_BaseMap.png", null, 0.2f);
            EditorPaths.EnsureFolder(EditorPaths.Root + "/Prefabs/Characters");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = "Marcus_Q";
            Assign(instance, material);
            Animator animator = instance.GetComponent<Animator>() ?? instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CharacterPipelineTools.ControllerPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            PrefabUtility.SaveAsPrefabAsset(instance, MarcusPrefab);
            Object.DestroyImmediate(instance);
            return "created";
        }

        public static string BuildTile()
        {
            if (File.Exists(TilePrefab)) return "exists";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(TileModel);
            if (model == null) return "model missing: " + TileModel;
            Material material = EnsureMaterial("DZ_Tile_Q", ShowcaseRoot + "/Tile/Tile_Q_BaseMap.png", ShowcaseRoot + "/Tile/Tile_Q_Emission.png", 0.1f);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = "Tile_Q";
            Assign(instance, material);
            foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            PrefabUtility.SaveAsPrefabAsset(instance, TilePrefab);
            Object.DestroyImmediate(instance);
            return "created";
        }

        // ------------------------------------------------------------------ scene
        /// <summary>The Base scene's light rig (sun colour/angle, tri-light ambient, fog, background) so the sample is judged under game lighting.</summary>
        public static void ApplyGameLighting(Camera camera)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.486f, 0.576f);
            RenderSettings.ambientEquatorColor = new Color(0.282f, 0.329f, 0.373f);
            RenderSettings.ambientGroundColor = new Color(0.165f, 0.184f, 0.208f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.106f, 0.133f, 0.169f);
            RenderSettings.fogDensity = 0.0022f;
            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.867f, 0.69f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f, 325f, 0f);
            RenderSettings.sun = sun;

            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.071f, 0.09f, 0.114f);
            camera.orthographic = true;
            camera.orthographicSize = 15.5f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 400f;
            camera.transform.rotation = Quaternion.Euler(35.264f, 45f, 0f);
            camera.transform.position = -camera.transform.forward * 80f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(EditorPaths.Root + "/Settings/Graphics/Volume_High.asset");
            if (profile != null)
            {
                var volume = new GameObject("Global Volume").AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = profile;
            }
        }

        public static string BuildScene()
        {
            if (File.Exists(ScenePath)) return "exists";
            var tile = AssetDatabase.LoadAssetAtPath<GameObject>(TilePrefab);
            var hq = AssetDatabase.LoadAssetAtPath<GameObject>(HqPrefab);
            var marcus = AssetDatabase.LoadAssetAtPath<GameObject>(MarcusPrefab);
            if (tile == null || hq == null || marcus == null) return "prefabs missing";

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            ApplyGameLighting(camera);

            var tileInstance = (GameObject)PrefabUtility.InstantiatePrefab(tile);
            var controller = new GameObject("QualitySampleController").AddComponent<QualitySampleController>();
            controller.view = camera;
            var hqInstance = (GameObject)PrefabUtility.InstantiatePrefab(hq);
            hqInstance.transform.position = controller.hqFocus - Vector3.up * 2f;
            controller.headquarters = hqInstance.GetComponent<BuildingVisualTiers>();
            var marcusInstance = (GameObject)PrefabUtility.InstantiatePrefab(marcus);
            marcusInstance.transform.position = new Vector3(0.5f, 0f, -8f);
            controller.marcus = marcusInstance.transform;
            controller.marcusAnimator = marcusInstance.GetComponent<Animator>();
            tileInstance.transform.position = Vector3.zero;

            // a plain ground disc under the headquarters so it does not float in the void
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pad.name = "HQ ground_PH";
            pad.transform.position = hqInstance.transform.position + new Vector3(0f, -0.06f, 0f);
            pad.transform.localScale = new Vector3(13f, 0.05f, 13f);
            Object.DestroyImmediate(pad.GetComponent<Collider>());
            var padMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.17f, 0.18f, 0.2f) };
            AssetDatabase.CreateAsset(padMaterial, MaterialFolder + "/HQ_Ground_PH.mat");
            pad.GetComponent<Renderer>().sharedMaterial = padMaterial;

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterInBuild();
            return "created";
        }

        public static void RegisterInBuild()
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath) && File.Exists(ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}

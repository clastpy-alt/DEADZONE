using System.Collections.Generic;
using System.IO;
using Deadzone.Visuals;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Builds the Humanoid prototype chain for Marcus: shared Animator Controller (works with any Humanoid, incl. Mixamo clips),
    /// a prefab and the CharacterPreview scene. Idempotent: existing assets are kept, nothing is deleted.
    /// </summary>
    public static class CharacterPipelineTools
    {
        public const string CharactersRoot = EditorPaths.Root + "/Art/Characters";
        public const string ModelPath = CharactersRoot + "/Marcus/Marcus_Proto.fbx";
        public const string ControllerPath = CharactersRoot + "/Shared/Humanoid_Shared.controller";
        public const string PrefabPath = EditorPaths.Root + "/Prefabs/Characters/Marcus_Proto.prefab";
        public const string ScenePath = EditorPaths.Scenes + "/CharacterPreview.unity";
        private static readonly string[] States = { "Idle", "Walk", "Run", "Attack", "Hit", "Death" };

        [MenuItem("Tools/DEADZONE/Build Marcus Humanoid Prototype", priority = 60)]
        public static void Build()
        {
            Debug.Log("[DEADZONE] Controller: " + BuildSharedController());
            Debug.Log("[DEADZONE] Prefab: " + BuildPrefab());
            Debug.Log("[DEADZONE] Preview scene: " + BuildPreviewScene());
        }

        /// <summary>Finds a clip in the model by its short name (e.g. "Idle" in "Marcus|Marcus|Idle").</summary>
        private static AnimationClip FindClip(string state)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview") && (clip.name == state || clip.name.EndsWith("|" + state))) return clip;
            return null;
        }

        public static string BuildSharedController()
        {
            if (File.Exists(ControllerPath)) return "exists";
            EditorPaths.EnsureFolder(CharactersRoot + "/Shared");
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            var states = new Dictionary<string, AnimatorState>();
            foreach (string name in States)
            {
                AnimatorState state = machine.AddState(name);
                state.motion = FindClip(name);
                states[name] = state;
            }
            machine.defaultState = states["Idle"];
            Link(states["Idle"], states["Walk"], AnimatorConditionMode.Greater, 0.1f);
            Link(states["Walk"], states["Idle"], AnimatorConditionMode.Less, 0.1f);
            Link(states["Walk"], states["Run"], AnimatorConditionMode.Greater, 3f);
            Link(states["Run"], states["Walk"], AnimatorConditionMode.Less, 3f);
            foreach (string oneShot in new[] { "Attack", "Hit" })
            {
                AnimatorStateTransition back = states[oneShot].AddTransition(states["Idle"]);
                back.hasExitTime = true;
                back.exitTime = 0.95f;
                back.duration = 0.1f;
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return "created";
        }

        private static void Link(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = 0.15f;
            t.AddCondition(mode, threshold, "Speed");
        }

        public static string BuildPrefab()
        {
            if (File.Exists(PrefabPath)) return "exists";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null) return "model missing: " + ModelPath;
            EditorPaths.EnsureFolder(EditorPaths.Root + "/Prefabs/Characters");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = "Marcus_Proto";
            Animator animator = instance.GetComponent<Animator>() ?? instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            Object.DestroyImmediate(instance);
            return "created";
        }

        public static string BuildPreviewScene()
        {
            if (File.Exists(ScenePath)) return "exists";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) return "prefab missing";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ground.name = "Ground_PH";
            ground.transform.localScale = new Vector3(3f, 0.05f, 3f);
            var light = new GameObject("Key Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.transform.rotation = Quaternion.Euler(45f, 35f, 0f);
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.12f, 0.14f, 0.16f);
            cameraObject.transform.position = new Vector3(0f, 1.4f, -3.6f);
            cameraObject.transform.LookAt(new Vector3(0f, 0.95f, 0f));

            var character = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var preview = character.AddComponent<CharacterPreview>();
            preview.animator = character.GetComponent<Animator>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            return "created";
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Deadzone.EditorTools
{
    internal static class CommanderPackTools
    {
        private const string ArtFolder = EditorPaths.Root + "/Art/Commanders";
        private const string PrefabFolder = EditorPaths.Root + "/Prefabs/Commanders";
        private const string ControllerFolder = ArtFolder + "/Animations";
        private static readonly string[] HeroIds = { "marcus", "raven", "viktor", "nyx", "engineer", "mira" };
        private static readonly string[] Locomotion = { "Idle", "Walk", "Run", "Aim" };
        private static readonly string[] Actions = { "Attack", "Reload", "Hit", "Death" };

        [MenuItem("Tools/DEADZONE/Import Commander Pack", priority = 60)]
        internal static void Import()
        {
            EditorPaths.EnsureFolder(PrefabFolder);
            EditorPaths.EnsureFolder(ControllerFolder);

            foreach (string id in HeroIds)
            {
                ConfigurePortrait($"{ArtFolder}/Portraits/{id}_avatar.png", 256);
                ConfigurePortrait($"{ArtFolder}/Portraits/{id}_portrait.png", 1024);
                string modelPath = $"{ArtFolder}/Models/{id}.fbx";
                ConfigureModel(modelPath, true);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                var clips = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>()
                    .Where(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                    .ToDictionary(clip => clip.name);
                if (model == null || clips.Count != 8 || !Locomotion.Concat(Actions).All(clips.ContainsKey))
                    throw new InvalidOperationException($"{id}: expected a rig and eight clips. Found {string.Join(", ", clips.Keys)}");

                string controllerPath = $"{ControllerFolder}/{id}.controller";
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) controller = CreateController(controllerPath, clips);
                SavePrefab(model, $"{PrefabFolder}/{id}.prefab", controller);
            }

            foreach (string prop in new[] { "fictional_rocket", "recon_drone" })
            {
                string propPath = $"{ArtFolder}/Props/{prop}.fbx";
                ConfigureModel(propPath, false);
                SavePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(propPath), $"{PrefabFolder}/{prop}.prefab", null);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[DEADZONE] Commander pack: {HeroIds.Length} rigs, 48 animation clips, 12 UI sprites and 2 props. {HeroDataGenerator.Generate()}");
        }

        private static void ConfigurePortrait(string path, int maxSize)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException($"Missing portrait: {path}");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = maxSize;
            importer.textureCompression = TextureImporterCompression.Compressed;
            var android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.format = TextureImporterFormat.ASTC_4x4;
            android.maxTextureSize = maxSize;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
        }

        private static void ConfigureModel(string path, bool rigged)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new InvalidOperationException($"Missing FBX: {path}");
            importer.importAnimation = rigged;
            importer.animationType = rigged ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            if (rigged) importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.importCameras = false;
            importer.importLights = false;
            importer.isReadable = false;
            if (rigged)
            {
                var takes = importer.defaultClipAnimations;
                foreach (ModelImporterClipAnimation take in takes)
                {
                    string name = take.takeName.Substring(take.takeName.LastIndexOf('|') + 1);
                    take.name = name;
                    take.loopTime = Locomotion.Contains(name);
                    take.lockRootRotation = true;
                    take.lockRootHeightY = true;
                    take.lockRootPositionXZ = true;
                }
                importer.clipAnimations = takes;
            }
            importer.SaveAndReimport();
        }

        private static AnimatorController CreateController(string path, Dictionary<string, AnimationClip> clips)
        {
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            controller.AddParameter("Motion", AnimatorControllerParameterType.Int);
            var states = new Dictionary<string, AnimatorState>();
            foreach (string name in Locomotion.Concat(Actions))
            {
                int index = states.Count;
                var state = machine.AddState(name, new Vector3(260 + index % 4 * 220, 90 + index / 4 * 185));
                state.motion = clips[name];
                states.Add(name, state);
            }
            machine.defaultState = states["Idle"];

            foreach (string name in Locomotion.Concat(Actions.Take(3)))
            {
                var state = states[name];
                bool oneShot = Array.IndexOf(Actions, name) >= 0;
                for (int i = 0; i < Locomotion.Length; i++)
                {
                    var target = states[Locomotion[i]];
                    if (target == state) continue;
                    var transition = state.AddTransition(target);
                    ConfigureTransition(transition, oneShot);
                    transition.AddCondition(AnimatorConditionMode.Equals, i, "Motion");
                }
            }

            foreach (string action in Actions)
            {
                controller.AddParameter(action, AnimatorControllerParameterType.Trigger);
                if (action == "Death")
                {
                    var death = machine.AddAnyStateTransition(states[action]);
                    death.canTransitionToSelf = false;
                    ConfigureTransition(death, false);
                    death.AddCondition(AnimatorConditionMode.If, 0, action);
                    continue;
                }
                foreach (string movement in Locomotion)
                {
                    var transition = states[movement].AddTransition(states[action]);
                    ConfigureTransition(transition, false);
                    transition.AddCondition(AnimatorConditionMode.If, 0, action);
                }
            }
            return controller;
        }

        private static void ConfigureTransition(AnimatorStateTransition transition, bool exit)
        {
            transition.hasExitTime = exit;
            transition.exitTime = 1f;
            transition.hasFixedDuration = true;
            transition.duration = 0.08f;
        }

        private static void SavePrefab(GameObject model, string path, AnimatorController controller)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
            if (model == null) throw new InvalidOperationException($"Missing model for {path}");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                if (controller != null)
                {
                    if (!instance.TryGetComponent(out Animator animator) || animator.avatar == null || !animator.avatar.isValid)
                        throw new InvalidOperationException($"{model.name}: expected a valid Generic avatar");
                    animator.runtimeAnimatorController = controller;
                    animator.applyRootMotion = false;
                }
                if (PrefabUtility.SaveAsPrefabAsset(instance, path) == null)
                    throw new InvalidOperationException($"Failed to save prefab: {path}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }
    }
}

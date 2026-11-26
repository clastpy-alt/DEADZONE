using System.IO;
using System.Text;
using Deadzone.Core;
using Deadzone.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Deadzone.EditorTools
{
    /// <summary>PHASE 03.1 editor tools: hero data, hero window prefab and its instance in the Base scene HUD (all idempotent).</summary>
    internal static class HeroTools
    {
        public static string Setup()
        {
            var report = new StringBuilder();
            report.AppendLine(HeroDataGenerator.Generate());
            UIPrefabGenerator.GenerateHeroesUi(false);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string path = EditorPaths.ScenePath(SceneNames.Base);
            if (!File.Exists(path))
            {
                report.AppendLine("Base scene not found - run Setup Phase 02 first.");
                return report.ToString().Trim();
            }

            Scene previousActive = SceneManager.GetActiveScene();
            Scene existing = SceneManager.GetSceneByPath(path);
            bool wasLoaded = existing.IsValid() && existing.isLoaded;
            Scene scene = wasLoaded ? existing : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                report.AppendLine(PatchScene(scene));
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (previousActive.IsValid() && previousActive.isLoaded) SceneManager.SetActiveScene(previousActive);
                if (!wasLoaded) EditorSceneManager.CloseScene(scene, true);
            }
            return report.ToString().Trim();
        }

        private static string PatchScene(Scene scene)
        {
            Transform canvas = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "HUD Canvas") canvas = root.transform;
            }
            if (canvas == null) return "HUD Canvas not found.";

            string result = "Heroes panel already in the HUD.";
            if (canvas.GetComponentInChildren<HeroesPanel>(true) == null)
            {
                GameObject panel = UIPrefabGenerator.Instantiate(UIPrefabGenerator.HeroesPanelPath, canvas);
                // Above the HUD, same layer as the settings window.
                Transform settings = canvas.GetComponentInChildren<SettingsPanel>(true)?.transform;
                if (settings != null) panel.transform.SetSiblingIndex(settings.GetSiblingIndex());
                result = "Heroes panel added to the HUD canvas.";
            }

            // The nav button reads FeatureRouter at runtime; nothing else to wire. Report what the Heroes button looks like.
            int navHeroes = 0;
            foreach (NavButton nav in canvas.GetComponentsInChildren<NavButton>(true))
            {
                if (nav.name == "Nav_Heroes") navHeroes++;
            }
            return result + $" Nav_Heroes buttons found: {navHeroes}.";
        }

        [MenuItem("Tools/DEADZONE/Setup Phase 03.1 (Heroes)", priority = 3)]
        private static void SetupMenu()
        {
            if (!ProjectSetup.CheckTextMeshPro()) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log("[DEADZONE] Setup Phase 03.1:\n" + Setup());
        }

        [MenuItem("Tools/DEADZONE/Generate Hero Data", priority = 58)]
        private static void GenerateDataMenu() => Debug.Log("[DEADZONE] " + HeroDataGenerator.Generate());

        [MenuItem("Tools/DEADZONE/Validate Heroes", priority = 26)]
        private static void ValidateMenu()
        {
            string message = HeroDataGenerator.Validate(out bool ok);
            if (ok) Debug.Log("[DEADZONE] " + message);
            else Debug.LogError("[DEADZONE] " + message);
        }
    }
}

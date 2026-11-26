using System.IO;
using System.Text;
using Deadzone.Core;
using Deadzone.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// PHASE 03.3 editor tools: equipment data, the hero window prefab (regenerated, it gained the equipment slots) and its instance
    /// in the Base scene HUD. Safe to re-run: data assets are never overwritten; the hero panel is only replaced while it still
    /// has no equipment view.
    /// </summary>
    internal static class EquipmentTools
    {
        public static string Setup()
        {
            var report = new StringBuilder();
            report.AppendLine(EquipmentDataGenerator.Generate());
            // The hero window prefab is only regenerated while it still lacks the equipment view (hand edits of a finished one survive).
            var heroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(UIPrefabGenerator.HeroesPanelPath);
            HeroesPanel heroPanel = heroPrefab != null ? heroPrefab.GetComponent<HeroesPanel>() : null;
            bool needsRegeneration = heroPanel == null || !heroPanel.HasEquipmentView;
            UIPrefabGenerator.GenerateHeroesUi(needsRegeneration);
            report.AppendLine(needsRegeneration ? "Heroes prefab regenerated with the equipment view." : "Heroes prefab already has the equipment view.");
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

            HeroesPanel old = canvas.GetComponentInChildren<HeroesPanel>(true);
            int siblingIndex = -1;
            if (old != null)
            {
                if (old.HasEquipmentView) return "Heroes panel already has the equipment view.";
                siblingIndex = old.transform.GetSiblingIndex();
                Object.DestroyImmediate(old.gameObject);
            }

            GameObject panel = UIPrefabGenerator.Instantiate(UIPrefabGenerator.HeroesPanelPath, canvas);
            if (siblingIndex >= 0) panel.transform.SetSiblingIndex(siblingIndex);
            return "Heroes panel replaced by the version with the equipment view.";
        }

        [MenuItem("Tools/DEADZONE/Setup Phase 03.3 (Equipment)", priority = 5)]
        private static void SetupMenu()
        {
            if (!ProjectSetup.CheckTextMeshPro()) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log("[DEADZONE] Setup Phase 03.3:\n" + Setup());
        }

        [MenuItem("Tools/DEADZONE/Generate Equipment Data", priority = 60)]
        private static void GenerateDataMenu() => Debug.Log("[DEADZONE] " + EquipmentDataGenerator.Generate());

        [MenuItem("Tools/DEADZONE/Validate Equipment", priority = 28)]
        private static void ValidateMenu()
        {
            string message = EquipmentDataGenerator.Validate(out bool ok);
            if (ok) Debug.Log("[DEADZONE] " + message);
            else Debug.LogError("[DEADZONE] " + message);
        }
    }
}

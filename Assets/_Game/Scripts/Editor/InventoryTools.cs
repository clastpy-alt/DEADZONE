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
    /// <summary>PHASE 03.2 editor tools: item data, inventory window prefab and its instance in the Base scene HUD (all idempotent).</summary>
    internal static class InventoryTools
    {
        public static string Setup()
        {
            var report = new StringBuilder();
            report.AppendLine(ItemDataGenerator.Generate());
            UIPrefabGenerator.GenerateInventoryUi(false);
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
            if (canvas.GetComponentInChildren<InventoryPanel>(true) != null) return "Inventory panel already in the HUD.";

            GameObject panel = UIPrefabGenerator.Instantiate(UIPrefabGenerator.InventoryPanelPath, canvas);
            Transform heroes = canvas.GetComponentInChildren<HeroesPanel>(true)?.transform;
            if (heroes != null) panel.transform.SetSiblingIndex(heroes.GetSiblingIndex());
            return "Inventory panel added to the HUD canvas.";
        }

        [MenuItem("Tools/DEADZONE/Setup Phase 03.2 (Inventory)", priority = 4)]
        private static void SetupMenu()
        {
            if (!ProjectSetup.CheckTextMeshPro()) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log("[DEADZONE] Setup Phase 03.2:\n" + Setup());
        }

        [MenuItem("Tools/DEADZONE/Generate Item Data", priority = 59)]
        private static void GenerateDataMenu() => Debug.Log("[DEADZONE] " + ItemDataGenerator.Generate());

        [MenuItem("Tools/DEADZONE/Validate Items", priority = 27)]
        private static void ValidateMenu()
        {
            string message = ItemDataGenerator.Validate(out bool ok);
            if (ok) Debug.Log("[DEADZONE] " + message);
            else Debug.LogError("[DEADZONE] " + message);
        }
    }
}

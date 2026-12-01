using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Activates the eight formerly "Planned" buildings (wood/fuel/gold producers, radar, tank factory, air base, turret, wall).
    /// Idempotent: only changes what is still planned/missing, never moves or deletes existing scene objects.
    /// </summary>
    internal static class Phase026Setup
    {
        internal static readonly (string id, string file, Vector3 position)[] Placements =
        {
            ("lumber_mill", "LumberMill", new Vector3(14f, 0f, 17f)),
            ("oil_refinery", "OilRefinery", new Vector3(19f, 0f, 4f)),
            ("gold_mine", "GoldMine", new Vector3(19f, 0f, -4.5f)),
            ("radar_station", "RadarStation", new Vector3(6.5f, 0f, -4f)),
            ("tank_factory", "TankFactory", new Vector3(-20f, 0f, -12f)),
            ("air_base", "AirBase", new Vector3(20f, 0f, -12f)),
            ("defense_turret", "DefenseTurret", new Vector3(-6f, 0f, -5f)),
            ("defensive_wall", "DefensiveWall", new Vector3(-5.5f, 0f, -9f)),
            ("convoy_garage", "ConvoyGarage", new Vector3(-21f, 0f, 7f)),
            ("power_plant", "PowerPlant", new Vector3(22f, 0f, 12f)),
            ("watchtower", "Watchtower", new Vector3(-5f, 0f, 11f)),
            ("drone_base", "DroneBase", new Vector3(-15f, 0f, -3f))
        };

        [MenuItem("Tools/DEADZONE/Activate Functional Buildings", priority = 3)]
        public static void Run()
        {
            Debug.Log("[DEADZONE] Functional buildings data: " + PatchData());
            Debug.Log("[DEADZONE] Functional buildings scene: " + PatchScene());
        }

        public static string PatchData()
        {
            ItemDataGenerator.Generate();
            BuildingPrefabGenerator.GenerateAll(false);
            BuildingDatabaseGenerator.GenerateDefinitions();
            int activated = BuildingDatabaseGenerator.ActivateFunctionalSeeds();
            BuildingDatabaseGenerator.LinkPrefabs();

            int added = 0;
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(EditorPaths.GameConfigAsset);
            if (config != null)
            {
                foreach ((string id, string file, Vector3 position) p in Placements)
                {
                    if (config.startingBuildings.Exists(b => b.buildingId == p.id)) continue;
                    config.startingBuildings.Add(new GameConfig.StartingBuilding(p.id, 1));
                    added++;
                }
                if (added > 0) EditorUtility.SetDirty(config);
            }
            AssetDatabase.SaveAssets();
            return activated + " definitions activated, " + added + " starting buildings added.";
        }

        public static string PatchScene()
        {
            string path = EditorPaths.ScenePath(SceneNames.Base);
            if (!File.Exists(path)) return "Base scene not found.";

            Scene previousActive = SceneManager.GetActiveScene();
            Scene existing = SceneManager.GetSceneByPath(path);
            bool wasLoaded = existing.IsValid() && existing.isLoaded;
            Scene scene = wasLoaded ? existing : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var present = new System.Collections.Generic.HashSet<string>();
                Transform parent = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (root.name == "Buildings [PLACEHOLDER]") parent = root.transform;
                    foreach (BuildingSelectable selectable in root.GetComponentsInChildren<BuildingSelectable>(true)) present.Add(selectable.BuildingId);
                }

                int placed = 0;
                foreach ((string id, string file, Vector3 position) p in Placements)
                {
                    if (present.Contains(p.id)) continue;
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EditorPaths.PrefabsBuildings + "/" + p.file + ".prefab");
                    if (prefab == null) continue;
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    if (parent != null) instance.transform.SetParent(parent, true);
                    instance.transform.position = p.position;
                    placed++;
                }
                if (placed > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                return placed + " buildings placed in the Base scene.";
            }
            finally
            {
                if (previousActive.IsValid() && previousActive.isLoaded) SceneManager.SetActiveScene(previousActive);
                if (!wasLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}

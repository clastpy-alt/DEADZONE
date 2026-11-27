using System;
using System.Collections.Generic;
using System.IO;
using Deadzone.Buildings;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// PHASE 09.5 before/after screenshots from IDENTICAL camera setups (the game's isometric orthographic angle 35.26/45).
    /// Batch usage (needs a GPU, no -nographics):  Unity -batchmode -projectPath . -executeMethod Deadzone.EditorTools.QualityShots.Before|After
    /// Files go to Docs/Screenshots/09.5/. The game's scenes and prefabs are never saved or changed here (swaps are in memory only).
    /// </summary>
    public static class QualityShots
    {
        private const string OutDir = "Docs/Screenshots/09.5";
        private const int Width = 1280, Height = 960;

        public static void Before() => Run(false);
        public static void After() => Run(true);

        [MenuItem("Tools/DEADZONE/Capture Quality Shots (Before)", priority = 64)] private static void MenuBefore() => Before();
        [MenuItem("Tools/DEADZONE/Capture Quality Shots (After)", priority = 65)] private static void MenuAfter() => After();

        private static void Run(bool after)
        {
            Directory.CreateDirectory(OutDir);
            string tag = after ? "after" : "before";
            HeadquartersShots(tag, after);
            MarcusShots(tag, after);
            TileShots(tag, after);
            if (after) SampleShots();
            Debug.Log("[DEADZONE] Quality shots written to " + OutDir + " (" + tag + ")");
        }

        // ------------------------------------------------------------------ headquarters in the real Base scene
        private static void HeadquartersShots(string tag, bool after)
        {
            EditorSceneManager.OpenScene(EditorPaths.ScenePath("Base"), OpenSceneMode.Single);
            GameObject hq = GameObject.Find("Headquarters");
            if (hq == null) { Debug.LogError("Headquarters not found in Base"); return; }
            Vector3 position = hq.transform.position;
            Quaternion rotation = hq.transform.rotation;
            if (after)
            {
                hq.SetActive(false); // in memory only, the scene is never saved
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(QualitySampleTools.HqPrefab);
                hq = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                hq.transform.SetPositionAndRotation(position, rotation);
            }
            foreach (int tier in new[] { 1, 7 })
            {
                hq.GetComponent<BuildingVisualTiers>()?.ShowTier(tier);
                Shoot(Path.Combine(OutDir, $"hq_tier{tier}_{tag}.png"), position + Vector3.up * 2f, 35.264f, 45f, 5.2f);
            }
            // the HQ in its game context (whole base, the camera's default framing) once with the final tier
            Shoot(Path.Combine(OutDir, $"base_context_{tag}.png"), position + new Vector3(0f, 0f, -12f), 35.264f, 45f, 15f);
        }

        // ------------------------------------------------------------------ Marcus in neutral staging
        private static void MarcusShots(string tag, bool after)
        {
            NewStaging(out Camera camera, 6f);
            string path = after ? QualitySampleTools.MarcusPrefab : EditorPaths.Root + "/Prefabs/Commanders/marcus.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            Vector3 focus = new Vector3(0f, 0.95f, 0f);
            Shoot(Path.Combine(OutDir, $"marcus_game_angle_{tag}.png"), focus, 35.264f, 45f, 1.35f, camera);
            Shoot(Path.Combine(OutDir, $"marcus_front_{tag}.png"), focus, 8f, 180f, 1.25f, camera);
            Shoot(Path.Combine(OutDir, $"marcus_back_{tag}.png"), focus, 8f, 0f, 1.25f, camera);
        }

        // ------------------------------------------------------------------ a map area: old base environment vs new tile
        private static void TileShots(string tag, bool after)
        {
            if (!after)
            {
                EditorSceneManager.OpenScene(EditorPaths.ScenePath("Base"), OpenSceneMode.Single);
                Shoot(Path.Combine(OutDir, $"tile_game_angle_{tag}.png"), new Vector3(-8f, 0f, -4f), 35.264f, 45f, 11f);
                return;
            }
            NewStaging(out Camera camera, 15.5f);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(QualitySampleTools.TilePrefab);
            PrefabUtility.InstantiatePrefab(prefab);
            Shoot(Path.Combine(OutDir, $"tile_game_angle_{tag}.png"), Vector3.zero, 35.264f, 45f, 15.5f, camera);
            Shoot(Path.Combine(OutDir, $"tile_close_{tag}.png"), new Vector3(-2f, 0.5f, -1f), 30f, 25f, 6f, camera);
        }

        /// <summary>The QualitySample scene exactly as the player of the sample sees it (HQ, Marcus on the road, tile).</summary>
        private static void SampleShots()
        {
            EditorSceneManager.OpenScene(QualitySampleTools.ScenePath, OpenSceneMode.Single);
            Camera camera = Camera.main;
            Shoot(Path.Combine(OutDir, "sample_tile_after.png"), Vector3.zero, 35.264f, 45f, 15.5f, camera);
            Shoot(Path.Combine(OutDir, "sample_hq_after.png"), new Vector3(-19f, 2f, 0f), 35.264f, 45f, 6f, camera);
        }

        // ------------------------------------------------------------------ helpers
        private static void NewStaging(out Camera camera, float orthoSize)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Shot Camera") { tag = "MainCamera" };
            camera = cameraObject.AddComponent<Camera>();
            QualitySampleTools.ApplyGameLighting(camera);
            camera.orthographicSize = orthoSize;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ground.name = "Staging ground";
            ground.transform.position = new Vector3(0f, -0.3f, 0f);
            ground.transform.localScale = new Vector3(40f, 0.05f, 40f);
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.17f, 0.18f, 0.2f) };
            ground.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void Shoot(string file, Vector3 focus, float pitch, float yaw, float orthoSize, Camera camera = null)
        {
            camera = camera != null ? camera : Camera.main;
            if (camera == null)
            {
                var go = new GameObject("Shot Camera") { tag = "MainCamera" };
                camera = go.AddComponent<Camera>();
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            }
            camera.orthographic = true;
            camera.orthographicSize = orthoSize;
            camera.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            camera.transform.position = focus - camera.transform.forward * 80f;
            var descriptor = new RenderTextureDescriptor(Width, Height, RenderTextureFormat.ARGB32, 24) { msaaSamples = 4, sRGB = true };
            var rt = RenderTexture.GetTemporary(descriptor);
            var previous = camera.targetTexture;
            camera.targetTexture = rt;
            camera.Render();
            camera.targetTexture = previous;
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = old;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}

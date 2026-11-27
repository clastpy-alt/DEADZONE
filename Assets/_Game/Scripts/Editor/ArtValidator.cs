using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Automatic model, texture, animation and licence checks (ART_PRODUCTION_PIPELINE.md §10).
    /// Errors break the EditMode test; warnings are tracked defects of existing assets (never silently ignored).
    /// </summary>
    public static class ArtValidator
    {
        public sealed class Report
        {
            public readonly List<string> Errors = new List<string>();
            public readonly List<string> Warnings = new List<string>();
            public int ModelsChecked, TexturesChecked, PrefabsChecked;
        }

        internal const int CharacterTriangleBudget = 8000, BuildingTriangleBudget = 12000, PropTriangleBudget = 2000, MapTileTriangleBudget = 16000;
        internal const int MaxTextureSize = 2048;

        private static readonly string[] ModelFolders = { EditorPaths.Root + "/Art/Models", EditorPaths.Root + "/Art/Commanders", EditorPaths.Root + "/Art/Imported", EditorPaths.Root + "/Art/Characters", EditorPaths.Root + "/Art/Showcase" };
        private static readonly string[] TextureFolders = { EditorPaths.Root + "/Art" };

        [MenuItem("Tools/DEADZONE/Validate Art Assets", priority = 26)]
        private static void Menu()
        {
            Report report = Validate();
            foreach (string w in report.Warnings) Debug.LogWarning("[DEADZONE ART] " + w);
            foreach (string e in report.Errors) Debug.LogError("[DEADZONE ART] " + e);
            Debug.Log($"[DEADZONE ART] {report.ModelsChecked} models, {report.PrefabsChecked} commander prefabs, {report.TexturesChecked} textures: {report.Errors.Count} errors, {report.Warnings.Count} warnings.");
        }

        public static Report Validate()
        {
            var report = new Report();
            string register = File.Exists("ASSET_REGISTER.md") ? File.ReadAllText("ASSET_REGISTER.md") : "";

            foreach (string guid in AssetDatabase.FindAssets("t:Model", ModelFolders.Where(AssetDatabase.IsValidFolder).ToArray()))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!IsSourceModel(path)) continue;
                report.ModelsChecked++;
                CheckModel(path, report);
                CheckLicence(path, register, report);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { EditorPaths.Root + "/Prefabs/Commanders" }))
                CheckCommanderPrefab(AssetDatabase.GUIDToAssetPath(guid), report);
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", TextureFolders))
                CheckTexture(AssetDatabase.GUIDToAssetPath(guid), report);
            return report;
        }

        private static bool IsSourceModel(string path) =>
            path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) || path.EndsWith(".glb", System.StringComparison.OrdinalIgnoreCase) || path.EndsWith(".gltf", System.StringComparison.OrdinalIgnoreCase);

        private static void CheckModel(string path, Report report)
        {
            int triangles = 0;
            foreach (Mesh mesh in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>())
                for (int i = 0; i < mesh.subMeshCount; i++) triangles += (int)(mesh.GetIndexCount(i) / 3);

            bool character = path.Contains("/Commanders/Models/") || path.Contains("/Characters/");
            bool prop = path.Contains("/Props/");
            int budget = character ? CharacterTriangleBudget : prop ? PropTriangleBudget : path.Contains("/Tile/") ? MapTileTriangleBudget : BuildingTriangleBudget;
            if (triangles > budget) report.Errors.Add($"{path}: {triangles} triangles > budget {budget}");

            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) return;
            if (importer.isReadable) report.Warnings.Add(path + ": Read/Write enabled (doubles mesh memory)");
            if (importer.importCameras || importer.importLights) report.Warnings.Add(path + ": imports cameras/lights");
            if (character)
            {
                // New characters must be Humanoid (shared Animator Controller, Mixamo retargeting); the six legacy generic commanders are tracked as warnings.
                List<string> sink = path.Contains("/Characters/") ? report.Errors : report.Warnings;
                if (importer.animationType != ModelImporterAnimationType.Human) sink.Add(path + ": character is not a Humanoid rig" + (sink == report.Warnings ? " (legacy generic)" : ""));
                else if (!AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().Any(a => a.isValid && a.isHuman)) sink.Add(path + ": Humanoid avatar is invalid");
            }
        }

        private static void CheckCommanderPrefab(string path, Report report)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return;
            report.PrefabsChecked++;
            foreach (Renderer renderer in prefab.GetComponentsInChildren<Renderer>(true))
                if (renderer.enabled && renderer.gameObject.activeSelf && renderer.name.StartsWith("Icosphere", System.StringComparison.Ordinal))
                    report.Warnings.Add($"{path}: stray visible helper mesh '{renderer.name}' (export defect, hide or re-export)");
        }

        private static void CheckTexture(string path, Report report)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.textureType == TextureImporterType.Sprite || path.Contains("/UI/") || path.Contains("/Portraits/")) return;
            report.TexturesChecked++;
            if (path.Contains("/Textures/") && Directory.GetFiles(Path.GetDirectoryName(path), "LICENSE*").Length == 0) report.Errors.Add(path + ": texture set without a LICENSE file (source URL + licence)");
            if (importer.maxTextureSize > MaxTextureSize) report.Errors.Add($"{path}: max size {importer.maxTextureSize} > {MaxTextureSize}");
            if (importer.textureCompression == TextureImporterCompression.Uncompressed) report.Warnings.Add(path + ": uncompressed texture");
        }

        /// <summary>Every model must be mentioned in ASSET_REGISTER.md (file name, stem or folder); third-party folders also need a LICENSE file.</summary>
        private static void CheckLicence(string path, string register, Report report)
        {
            string name = Path.GetFileName(path), stem = Path.GetFileNameWithoutExtension(path), folder = Path.GetFileName(Path.GetDirectoryName(path));
            if (!register.Contains(name) && !register.Contains(stem) && !register.Contains(folder + "/"))
                report.Errors.Add(path + ": not listed in ASSET_REGISTER.md");
            if (path.Contains("/ThirdParty/") && Directory.GetFiles(Path.GetDirectoryName(path), "LICENSE*").Length == 0)
                report.Errors.Add(path + ": third-party model without a LICENSE file next to it");
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deadzone.Visuals;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// GFX-005 world-map nature layer: import rules for the Mountain Terrain pack (Asset Store, git-ignored) and the
    /// map-scale tree copy, plus the menu that builds the WorldMapNatureSet. Re-running updates the same asset in place.
    /// </summary>
    public sealed class WorldMapNatureImportRules : AssetPostprocessor
    {
        public const string PackRoot = "Assets/Mountain Terrain rocks and tree/";
        public const string MapCopyRoot = "Assets/_Game/Art/Fab/WorldMapNature/";
        public const int MapTextureMax = 1024;

        private static string Norm(string p) => p.Replace('\\', '/');

        private void OnPreprocessModel()
        {
            string path = Norm(assetPath);
            if (!path.StartsWith(PackRoot + "3d model/") && !path.StartsWith(MapCopyRoot)) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;          // merged into one mesh per material at runtime
            // The Blender copies already carry +Y up in their mesh data; never let Unity bake a second conversion on top.
            if (path.StartsWith(MapCopyRoot)) importer.bakeAxisConversion = false;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
        }

        private void OnPreprocessTexture()
        {
            string path = Norm(assetPath);
            if (!path.StartsWith(PackRoot) || path.Contains("/SkyBox/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = MapTextureMax;   // seen from the map camera only; 2048 sources are wasted there
            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = MapTextureMax;
            android.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(android);
        }
    }

    public static class WorldMapNatureTools
    {
        public const string SetPath = WorldMapNatureImportRules.MapCopyRoot + "Resources/" + WorldMapNatureSet.ResourcePath + ".asset";
        public const string TreeMapCopy = WorldMapNatureImportRules.MapCopyRoot + "tree_01_map.fbx";
        public const string MountainMapCopy = WorldMapNatureImportRules.MapCopyRoot + "mountain_terrain_01_map.fbx";

        [MenuItem("Tools/DEADZONE/Fab/Build World Map Nature Set")]
        public static void Build()
        {
            string pack = WorldMapNatureImportRules.PackRoot;
            var rocks = new List<Mesh>();
            for (int i = 1; i <= 4; i++)
            {
                Mesh m = FirstMesh(pack + $"3d model/Rock/rock_set_0{i}.fbx");
                if (m != null) rocks.Add(m);
            }
            Mesh tree = FirstMesh(TreeMapCopy) ?? FirstMesh(pack + "3d model/Trees/tree_01.fbx");
            Mesh mountain = FirstMesh(MountainMapCopy) ?? FirstMesh(pack + "3d model/Terrain/mountain_terrain_01.fbx");
            var rockMat = AssetDatabase.LoadAssetAtPath<Material>(pack + "Materials/Rock/rock_set_mat.mat");
            var bark = AssetDatabase.LoadAssetAtPath<Material>(pack + "Materials/Trees/tree_01/bark_01.mat");
            var leaves = AssetDatabase.LoadAssetAtPath<Material>(pack + "Materials/Trees/tree_01/leaves_01.mat");
            var terrainMat = AssetDatabase.LoadAssetAtPath<Material>(pack + "Materials/Terrain/mountain_terrain_01/mountain_terrain_01.mat");
            if (rocks.Count == 0 || rockMat == null)
            {
                Debug.LogWarning("[DEADZONE] Mountain Terrain pack not installed under " + pack + " — nothing to build.");
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(SetPath));
            var set = AssetDatabase.LoadAssetAtPath<WorldMapNatureSet>(SetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<WorldMapNatureSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }
            set.rocks = rocks.ToArray();
            set.rockMaterial = rockMat;
            set.tree = tree;
            set.treeMaterials = tree != null ? TreeMaterials(tree, bark, leaves) : new Material[0];
            set.mountain = mountain;
            set.mountainMaterial = terrainMat;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[DEADZONE] World map nature set: {rocks.Count} rocks, tree {(tree != null ? tree.name + " " + Tris(tree) + " tris" : "none")}, mountain {(mountain != null ? Tris(mountain) + " tris" : "none")}.");
        }

        /// <summary>Sub-mesh order follows the FBX; match each sub-mesh to bark or leaves by the source material name.</summary>
        private static Material[] TreeMaterials(Mesh tree, Material bark, Material leaves)
        {
            string path = AssetDatabase.GetAssetPath(tree);
            var renderer = AssetDatabase.LoadAllAssetsAtPath(path).OfType<GameObject>()
                .Select(g => g.GetComponentInChildren<MeshRenderer>(true)).FirstOrDefault(r => r != null);
            var result = new Material[tree.subMeshCount];
            for (int i = 0; i < result.Length; i++)
            {
                string name = renderer != null && i < renderer.sharedMaterials.Length && renderer.sharedMaterials[i] != null
                    ? renderer.sharedMaterials[i].name.ToLowerInvariant() : (i == 0 ? "bark" : "leaf");
                result[i] = name.Contains("leaf") || name.Contains("leaves") ? leaves : bark;
            }
            return result;
        }

        private static Mesh FirstMesh(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault();

        public static int Tris(Mesh m)
        {
            int t = 0;
            for (int s = 0; s < m.subMeshCount; s++) t += (int)m.GetIndexCount(s) / 3;
            return t;
        }

        [MenuItem("Tools/DEADZONE/Fab/Reimport World Map Nature Art")]
        public static void Reimport()
        {
            int n = 0;
            foreach (string root in new[] { WorldMapNatureImportRules.PackRoot.TrimEnd('/'), WorldMapNatureImportRules.MapCopyRoot.TrimEnd('/') })
            {
                if (!AssetDatabase.IsValidFolder(root)) continue;
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D t:Model", new[] { root }))
                {
                    AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
                    n++;
                }
            }
            Debug.Log($"[DEADZONE] Reimported {n} world map nature assets.");
        }

        /// <summary>Diagnostics: mesh-space bounds and the model root rotation Unity applies (axis conversion) per nature model.</summary>
        public static void LogAxes()
        {
            string pack = WorldMapNatureImportRules.PackRoot;
            foreach (string path in new[] { pack + "3d model/Rock/rock_set_01.fbx", pack + "3d model/Trees/tree_01.fbx", TreeMapCopy, pack + "3d model/Terrain/mountain_terrain_01.fbx", MountainMapCopy })
            {
                Mesh mesh = FirstMesh(path);
                GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Transform meshTransform = root != null ? root.GetComponentInChildren<MeshFilter>(true)?.transform : null;
                Debug.Log($"[NatureAxes] {Path.GetFileName(path)} meshBounds={(mesh != null ? mesh.bounds.size.ToString("F2") : "-")} " +
                          $"rootRot={(root != null ? root.transform.localRotation.eulerAngles.ToString("F0") : "-")} " +
                          $"meshNodeRot={(meshTransform != null ? meshTransform.localRotation.eulerAngles.ToString("F0") : "-")} " +
                          $"meshNodeScale={(meshTransform != null ? meshTransform.lossyScale.ToString("F2") : "-")}");
            }
        }

        public const string ZombieSetPath = FabPremiumModels.PremiumFolder + "/Resources/" + WorldMapZombieSet.ResourcePath + ".asset";

        /// <summary>DZ-005: points the world-map close-up crowd at the existing Zombie_Walker prefab (no second import of the pack).</summary>
        [MenuItem("Tools/DEADZONE/Fab/Build World Map Zombie Set")]
        public static void BuildZombieSet()
        {
            var walker = AssetDatabase.LoadAssetAtPath<GameObject>(FabPremiumModels.ZombiePrefab);
            if (walker == null)
            {
                Debug.LogWarning("[DEADZONE] Zombie_Walker prefab not installed (" + FabPremiumModels.ZombiePrefab + ") — run Build Premium Models first.");
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(ZombieSetPath));
            var set = AssetDatabase.LoadAssetAtPath<WorldMapZombieSet>(ZombieSetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<WorldMapZombieSet>();
                AssetDatabase.CreateAsset(set, ZombieSetPath);
            }
            set.walker = walker;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log("[DEADZONE] World map zombie set -> " + FabPremiumModels.ZombiePrefab);
        }

        /// <summary>Batch entry: reimport with the rules, then build the sets.</summary>
        public static void ReimportAndBuild()
        {
            Reimport();
            Build();
            BuildZombieSet();
        }
    }
}

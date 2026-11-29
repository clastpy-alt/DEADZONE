using System.Collections.Generic;
using Deadzone.Heroes;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Builds the game-ready prefabs of licensed models (files live in the git-ignored Art/Fab folder): URP materials, the shared humanoid
    /// animator, heavy optional parts switched off for mobile, and links them to the hero data. Re-running rebuilds the generated prefabs
    /// only; vendor files are never edited. Without the vendor files nothing happens and the project keeps its own models.
    /// </summary>
    public static class FabPremiumModels
    {
        public const string PremiumFolder = FabMaterialConverter.FabRoot + "/Premium";
        public const string MarcusSource = FabMaterialConverter.FabRoot + "/Sci_Fi_Character_08/Prefabs/Sci_Fi_Character_08_04.prefab"; // variant 04: open face (Head_02) instead of the masked head
        public const string MarcusPrefab = PremiumFolder + "/Marcus_Renegade.prefab";
        public const string ZombieSource = FabMaterialConverter.FabRoot + "/ZombieMale_AAB/Prefabs/URP/ZombieMale_AAB_URP.prefab";
        public const string ZombiePrefab = PremiumFolder + "/Zombie_Walker.prefab";
        public const string HumanoidController = "Assets/_Game/Art/Characters/Shared/Humanoid_Shared.controller";
        public const string MarcusHero = "Assets/_Game/ScriptableObjects/Heroes/Hero_marcus.asset";

        /// <summary>Optional Renegade parts that are hidden: high-density shoe detail and the extra pouches (about 100 K triangles together).</summary>
        public static readonly string[] MarcusHiddenParts =
        {
            "Sci_Fi_Character_08_Shoes_Details_02", "Sci_Fi_Character_08_Bag_01", "Sci_Fi_Character_08_Bag_02"
        };

        public const int MaxTexture = 1024;

        /// <summary>Licence notes written next to every vendor texture set (ArtValidator requires a LICENSE file per texture folder).</summary>
        public static readonly (string folder, string licence)[] Vendors =
        {
            (FabMaterialConverter.FabRoot + "/Sci_Fi_Character_08",
             "Sci-Fi Character 08 (Renegade) by Bugrimov Maksim\nSource: https://www.fab.com/listings/a9ff3ca3-31ab-40be-aa8f-c7f2d7e0819d\n" +
             "Licence: Fab Standard License (https://www.fab.com/eula) - commercial use in projects made with any engine; no standalone redistribution.\n" +
             "The listing's licence field was blank on 2026-11-29; free Fab content is offered under the Standard License.\n" +
             "Raw files are kept out of the repository (.gitignore). Textures reduced to 1024 px PNG for mobile.\n"),
            (FabMaterialConverter.FabRoot + "/ZombieMale_AAB",
             "FREE Zombie Male AAB by Studio New Punch\nSource: https://assetstore.unity.com/packages/3d/characters/humanoids/free-zombie-male-aab-336744\n" +
             "Licence: Standard Unity Asset Store EULA (Extension Asset), checked 2026-11-29.\n" +
             "Raw files are kept out of the repository (.gitignore). Textures reduced to 1024 px PNG for mobile.\n"),
        };

        [MenuItem("Tools/DEADZONE/Fab/Build Premium Models")]
        public static void BuildAll()
        {
            foreach (var vendor in Vendors) PrepareVendorFolder(vendor.folder, vendor.licence);
            FabMaterialConverter.ConvertFolder(FabMaterialConverter.FabRoot, out _);
            var report = new List<string>();
            GameObject marcus = Build(MarcusSource, MarcusPrefab, MarcusHiddenParts, report);
            Build(ZombieSource, ZombiePrefab, new string[0], report);
            LinkHero(MarcusHero, marcus, report);
            AssetDatabase.SaveAssets();
            Debug.Log("[Fab] Premium models:\n" + string.Join("\n", report));
        }

        /// <summary>Writes the LICENSE note into every folder holding textures and caps the texture import size (all platforms, ASTC on Android).</summary>
        public static void PrepareVendorFolder(string folder, string licence)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;
            var textureFolders = new HashSet<string> { folder };
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                textureFolders.Add(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                var android = importer.GetPlatformTextureSettings("Android");
                bool changed = importer.maxTextureSize > MaxTexture || importer.textureCompression == TextureImporterCompression.Uncompressed
                    || !android.overridden || android.maxTextureSize > MaxTexture;
                if (!changed) continue;
                importer.maxTextureSize = Mathf.Min(importer.maxTextureSize, MaxTexture);
                if (importer.textureCompression == TextureImporterCompression.Uncompressed) importer.textureCompression = TextureImporterCompression.Compressed;
                android.overridden = true;
                android.maxTextureSize = MaxTexture;
                android.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
            foreach (string dir in textureFolders)
            {
                string file = System.IO.Path.Combine(dir, "LICENSE.txt");
                if (!System.IO.File.Exists(file) || System.IO.File.ReadAllText(file) != licence) System.IO.File.WriteAllText(file, licence);
            }
            AssetDatabase.Refresh();
        }

        public static GameObject Build(string sourcePath, string targetPath, IEnumerable<string> hiddenParts, List<string> report)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (source == null) { report.Add($"skip {targetPath}: vendor files missing ({sourcePath})"); return null; }
            if (!AssetDatabase.IsValidFolder(PremiumFolder)) AssetDatabase.CreateFolder(FabMaterialConverter.FabRoot, "Premium");

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                instance.name = System.IO.Path.GetFileNameWithoutExtension(targetPath);
                var hidden = new HashSet<string>(hiddenParts);
                foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
                    if (hidden.Contains(t.name)) t.gameObject.SetActive(false);
                foreach (Collider c in instance.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                Animator animator = instance.GetComponentInChildren<Animator>(true);
                if (animator == null) animator = instance.AddComponent<Animator>();
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HumanoidController);
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, targetPath);
                report.Add($"{targetPath}: {Triangles(saved)} visible triangles, avatar {(animator.avatar != null && animator.avatar.isHuman ? "humanoid" : "MISSING")}");
                return saved;
            }
            finally { Object.DestroyImmediate(instance); }
        }

        private static void LinkHero(string heroPath, GameObject model, List<string> report)
        {
            var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(heroPath);
            if (hero == null || model == null || hero.premiumModelPrefab == model) return;
            hero.premiumModelPrefab = model;
            EditorUtility.SetDirty(hero);
            report.Add($"{heroPath}: premium model linked");
        }

        /// <summary>Triangles of the renderers that are drawn (active in the hierarchy and enabled), as the game would draw them.</summary>
        public static int Triangles(GameObject root)
        {
            if (root == null) return 0;
            int total = 0;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                // activeInHierarchy is false for prefab assets, so walk activeSelf up to the root.
                bool drawn = r.enabled;
                for (Transform t = r.transform; t != null && drawn; t = t.parent) drawn &= t.gameObject.activeSelf;
                if (!drawn) continue;
                Mesh mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh != null) total += (int)(mesh.GetIndexCount(0) / 3) + SubmeshTriangles(mesh);
            }
            return total;
        }

        private static int SubmeshTriangles(Mesh mesh)
        {
            int extra = 0;
            for (int i = 1; i < mesh.subMeshCount; i++) extra += (int)(mesh.GetIndexCount(i) / 3);
            return extra;
        }
    }
}

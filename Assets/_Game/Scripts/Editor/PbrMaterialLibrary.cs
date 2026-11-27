using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Builds URP/Lit materials from CC0 texture sets (ambientCG, Poly Haven) dropped into Art/Textures/PBR/&lt;SetName&gt;/.
    /// A set needs a LICENSE.txt (source URL + licence) next to the textures, otherwise it is skipped (and flagged by ArtValidator).
    /// Recognised map names: ambientCG (_Color, _NormalGL, _Roughness, _AmbientOcclusion, _Metalness) and Poly Haven (_diff, _nor_gl, _rough, _ao, _metal).
    /// </summary>
    public static class PbrMaterialLibrary
    {
        public const string TextureRoot = EditorPaths.Root + "/Art/Textures/PBR";
        public const string MaterialRoot = EditorPaths.Root + "/Art/Materials/PBR";

        [MenuItem("Tools/DEADZONE/Generate PBR Materials", priority = 62)]
        public static void Generate()
        {
            if (!AssetDatabase.IsValidFolder(TextureRoot)) { Debug.Log("[DEADZONE] No PBR texture sets in " + TextureRoot); return; }
            EditorPaths.EnsureFolder(MaterialRoot);
            int created = 0;
            foreach (string folder in AssetDatabase.GetSubFolders(TextureRoot))
            {
                string set = Path.GetFileName(folder);
                if (Directory.GetFiles(folder, "LICENSE*").Length == 0) { Debug.LogWarning($"[DEADZONE] PBR set '{set}' skipped: no LICENSE file."); continue; }
                string materialPath = $"{MaterialRoot}/{set}.mat";
                if (File.Exists(materialPath)) continue;

                var textures = AssetDatabase.FindAssets("t:Texture2D", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).ToList();
                Texture2D Find(params string[] keys) =>
                    AssetDatabase.LoadAssetAtPath<Texture2D>(textures.FirstOrDefault(p => keys.Any(k => Path.GetFileNameWithoutExtension(p).ToLowerInvariant().Contains(k))));

                var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = set };
                material.SetTexture("_BaseMap", Find("_color", "_diff", "_albedo", "_basecolor"));
                Texture2D normal = Find("_normalgl", "_nor_gl", "_normal");
                if (normal != null) { material.SetTexture("_BumpMap", normal); material.EnableKeyword("_NORMALMAP"); }
                Texture2D occlusion = Find("_ambientocclusion", "_ao");
                if (occlusion != null) { material.SetTexture("_OcclusionMap", occlusion); material.EnableKeyword("_OCCLUSIONMAP"); }
                material.SetFloat("_Smoothness", 0.3f); // roughness maps are packed into smoothness by a later step (see ART_PRODUCTION_PIPELINE.md §6)
                AssetDatabase.CreateAsset(material, materialPath);
                created++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[DEADZONE] PBR materials created: " + created);
        }
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// Converts vendor materials that still use the built-in "Standard" shader (pink under URP) to URP/Lit, keeping their maps and values.
    /// Only materials under Art/Fab are touched; URP materials are skipped, so running it again changes nothing.
    /// </summary>
    public static class FabMaterialConverter
    {
        public const string FabRoot = "Assets/_Game/Art/Fab";
        public const string UrpLit = "Universal Render Pipeline/Lit";

        /// <summary>True when the material was converted; false when it already uses another shader than Standard.</summary>
        public static bool Convert(Material material)
        {
            if (material == null || material.shader == null || material.shader.name != "Standard") return false;
            Shader lit = Shader.Find(UrpLit);
            if (lit == null) return false;

            Texture albedo = Tex(material, "_MainTex"), normal = Tex(material, "_BumpMap"), metallicMap = Tex(material, "_MetallicGlossMap");
            Texture occlusion = Tex(material, "_OcclusionMap"), emission = Tex(material, "_EmissionMap");
            Color color = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
            Color emissionColor = material.HasProperty("_EmissionColor") ? material.GetColor("_EmissionColor") : Color.black;
            Vector2 tiling = material.GetTextureScale("_MainTex"), offset = material.GetTextureOffset("_MainTex");
            float bumpScale = Float(material, "_BumpScale", 1f), metallic = Float(material, "_Metallic", 0f);
            float smoothness = metallicMap != null ? Float(material, "_GlossMapScale", 1f) : Float(material, "_Glossiness", 0.5f);
            float smoothnessChannel = Float(material, "_SmoothnessTextureChannel", 0f), occlusionStrength = Float(material, "_OcclusionStrength", 1f);
            float cutoff = Float(material, "_Cutoff", 0.5f);
            bool cutout = Mathf.RoundToInt(Float(material, "_Mode", 0f)) == 1;
            bool emissive = material.IsKeywordEnabled("_EMISSION") && emission != null;

            material.shader = lit;
            material.shaderKeywords = new string[0];
            material.SetTexture("_BaseMap", albedo);
            material.SetTextureScale("_BaseMap", tiling);
            material.SetTextureOffset("_BaseMap", offset);
            material.SetColor("_BaseColor", color);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", bumpScale);
            material.SetTexture("_MetallicGlossMap", metallicMap);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_SmoothnessTextureChannel", smoothnessChannel);
            material.SetTexture("_OcclusionMap", occlusion);
            material.SetFloat("_OcclusionStrength", occlusionStrength);
            material.SetTexture("_EmissionMap", emissive ? emission : null);
            material.SetColor("_EmissionColor", emissive ? emissionColor : Color.black);
            material.SetFloat("_AlphaClip", cutout ? 1f : 0f);
            material.SetFloat("_Cutoff", cutoff);

            if (normal != null) material.EnableKeyword("_NORMALMAP");
            if (metallicMap != null) material.EnableKeyword("_METALLICSPECGLOSSMAP");
            if (occlusion != null) material.EnableKeyword("_OCCLUSIONMAP");
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (cutout)
            {
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            else material.renderQueue = -1;
            return true;
        }

        [MenuItem("Tools/DEADZONE/Fab/Convert Built-in Materials To URP")]
        public static void ConvertAll()
        {
            int converted = ConvertFolder(FabRoot, out int scanned);
            Debug.Log($"[Fab] URP conversion: {converted} of {scanned} materials converted under {FabRoot}.");
        }

        public static int ConvertFolder(string folder, out int scanned)
        {
            scanned = 0;
            if (!AssetDatabase.IsValidFolder(folder)) return 0;
            int converted = 0;
            var changed = new List<Material>();
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { folder }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                scanned++;
                if (!Convert(material)) continue;
                EditorUtility.SetDirty(material);
                changed.Add(material);
                converted++;
            }
            if (changed.Count > 0) AssetDatabase.SaveAssets();
            return converted;
        }

        private static Texture Tex(Material m, string name) => m.HasProperty(name) ? m.GetTexture(name) : null;
        private static float Float(Material m, string name, float fallback) => m.HasProperty(name) ? m.GetFloat(name) : fallback;
    }
}

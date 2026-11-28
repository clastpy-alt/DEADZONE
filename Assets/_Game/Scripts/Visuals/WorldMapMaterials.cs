using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.Visuals
{
    /// <summary>
    /// The handful of simple URP/Lit materials the world map uses (flat colours, a few emissive ones). They are created at runtime from the
    /// shader the project already ships, so nothing is added to the build size. A missing shader throws, so the map view can fall back to the
    /// old grid instead of rendering pink.
    /// </summary>
    public sealed class WorldMapMaterials
    {
        private readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        private readonly Dictionary<string, Color> emission = new Dictionary<string, Color>();
        private Shader lit;

        private static readonly Dictionary<string, string> Colors = new Dictionary<string, string>
        {
            { "concrete", "#8A9096" }, { "concreteDark", "#5A6068" }, { "olive", "#5E6E40" }, { "oliveDark", "#3E4A2C" }, { "rust", "#8E4F2D" },
            { "steel", "#A3AEBA" }, { "gold", "#D4AF63" }, { "white", "#DCE1E5" }, { "food", "#4CAF72" }, { "wood", "#6B4A2C" },
            { "tree", "#2F6B3F" }, { "treeDark", "#234F30" }, { "red", "#C73A2E" }, { "oil", "#23262A" }, { "oilPatch", "#2B1A33" },
            { "tent", "#74804F" }, { "pip", "#F2D27A" }, { "zombie", "#5E7050" }, { "zombieSkin", "#8FA37A" },
            { "boss", "#6A2D7C" }, { "bossSpike", "#B7A5C4" }, { "marchDot", "#F2B134" }
        };

        // key -> (colour, emission colour)
        private static readonly Dictionary<string, (string color, string glow)> Glowing = new Dictionary<string, (string, string)>
        {
            { "labDome", ("#5CCBE0", "#2E9FB8") }, { "beacon", ("#4C9FE8", "#2E7ED0") }, { "bossGlow", ("#FF5A4A", "#FF2A1A") },
            { "gemFood", ("#6BE08F", "#2FAE5A") }, { "gemGold", ("#FFD65A", "#E0A800") }, { "gemSteel", ("#C5D3E3", "#7C93AB") },
            { "gemWood", ("#C98A4B", "#8E5A2A") }, { "gemFuel", ("#FF8A3C", "#D95A0E") }
        };

        public WorldMapMaterials()
        {
            lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) throw new System.InvalidOperationException("URP/Lit shader not available");
        }

        public Material Get(string key)
        {
            if (cache.TryGetValue(key, out Material material)) return material;
            if (Glowing.TryGetValue(key, out (string color, string glow) g))
                material = Make(key, ParseColor(g.color), 0.35f, ParseColor(g.glow));
            else if (Colors.TryGetValue(key, out string hex))
                material = Make(key, ParseColor(hex), 0.12f, null);
            else
                throw new KeyNotFoundException("Unknown map material " + key);
            cache[key] = material;
            return material;
        }

        public Color GlowColor(string key) => emission.TryGetValue(key, out Color c) ? c : Color.black;

        /// <summary>Sets the pulsing strength of an emissive material (1 = authored brightness).</summary>
        public void SetGlow(string key, float strength)
        {
            if (!emission.TryGetValue(key, out Color glow)) return;
            Get(key).SetColor("_EmissionColor", glow * strength);
        }

        public Material Terrain(Texture2D texture)
        {
            Material m = Make("WM_Terrain_PH", Color.white * 0.8f, 0f, null);
            m.SetTexture("_BaseMap", texture);
            m.SetTexture("_EmissionMap", texture);
            m.SetColor("_EmissionColor", Color.white * 0.38f);   // keeps the baked hill shading readable under any scene light
            m.EnableKeyword("_EMISSION");
            m.SetFloat("_SpecularHighlights", 0f);
            m.SetFloat("_EnvironmentReflections", 0f);
            return m;
        }

        public Material Soil()
        {
            Material m = Make("WM_Soil_PH", ParseColor("#2D241D"), 0f, null);
            m.SetFloat("_SpecularHighlights", 0f);
            return m;
        }

        /// <summary>Transparent drifting mist laid over the map (alpha comes from the texture).</summary>
        public Material Mist(Texture2D texture)
        {
            Material m = Make("WM_Mist_PH", new Color(0.42f, 0.5f, 0.58f, 0.4f), 0f, null);
            m.SetTexture("_BaseMap", texture);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetFloat("_SpecularHighlights", 0f);
            m.SetFloat("_EnvironmentReflections", 0f);
            return m;
        }

        /// <summary>Always-bright coloured material for lines (rings, march routes).</summary>
        public Material Line(string key, Color color)
        {
            if (cache.TryGetValue(key, out Material existing)) return existing;
            Material m = Make(key, color, 0f, color);
            cache[key] = m;
            return m;
        }

        public void Dispose()
        {
            foreach (Material m in cache.Values) if (m != null) { if (Application.isPlaying) Object.Destroy(m); else Object.DestroyImmediate(m); }
            cache.Clear();
        }

        private Material Make(string name, Color color, float smoothness, Color? glow)
        {
            var m = new Material(lit) { name = "WM_" + name + "_PH" };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            if (glow.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", glow.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                emission[name] = glow.Value;
            }
            return m;
        }

        private static Color ParseColor(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}

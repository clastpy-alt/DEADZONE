using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.Visuals
{
    /// <summary>
    /// Meshes and materials for the world-map nature layer (Mountain Terrain, Rocks and Tree, Jermesa Studio, Asset Store).
    /// The asset lives in the git-ignored licensed-art folder (Assets/_Game/Art/Fab/WorldMapNature/Resources) and is built by
    /// Tools > DEADZONE > Fab > Build World Map Nature Set. Without it the map keeps its primitive scenery.
    /// Source meshes must be Read/Write enabled (WorldMapNatureImportRules) because the layer merges them at runtime.
    /// </summary>
    [CreateAssetMenu(menuName = "DEADZONE/World Map Nature Set", fileName = "WorldMapNature")]
    public sealed class WorldMapNatureSet : ScriptableObject
    {
        public const string ResourcePath = "WorldMapNature";

        public Mesh[] rocks = new Mesh[0];
        public Material rockMaterial;
        [Tooltip("Map-scale tree (decimated copy). Each sub-mesh uses the material with the same index.")]
        public Mesh tree;
        [Tooltip("Off by default (V21 visual review): at map scale the realistic beech reads as a bare twig next to the stylised cone forests.")]
        public bool useTrees = false;
        public Material[] treeMaterials = new Material[0];
        public Mesh mountain;
        public Material mountainMaterial;

        [Header("Size in map cells")]
        public float treeHeight = 0.5f;
        public float rockHeight = 0.2f;
        public float mountainWidth = 13f;

        [Header("Caps (HIGH profile; LOW/MEDIUM scale them down)")]
        [Min(0)] public int maxTrees = 40;
        [Min(0)] public int maxRocks = 60;
        public bool mountains = true;

        private static WorldMapNatureSet loaded;
        private static bool loadAttempted;
        private static bool overrideActive;
        private static WorldMapNatureSet overrideSet;

        public static WorldMapNatureSet Active
        {
            get
            {
                if (overrideActive) return overrideSet;
                if (!loadAttempted) { loadAttempted = true; loaded = Resources.Load<WorldMapNatureSet>(ResourcePath); }
                return loaded;
            }
        }

        public static void OverrideForTests(WorldMapNatureSet set) { overrideActive = true; overrideSet = set; }
        public static void ClearOverrideForTests() { overrideActive = false; overrideSet = null; }

        public int TreeCap => useTrees && tree != null ? maxTrees : 0;

        public bool IsUsable => rocks != null && rocks.Length > 0 && rocks[0] != null && rockMaterial != null;

        public int RockVariants
        {
            get
            {
                int n = 0;
                if (rocks != null) foreach (Mesh m in rocks) if (m != null) n++;
                return n;
            }
        }

        public List<Mesh> ValidRocks()
        {
            var list = new List<Mesh>();
            if (rocks != null) foreach (Mesh m in rocks) if (m != null) list.Add(m);
            return list;
        }
    }
}

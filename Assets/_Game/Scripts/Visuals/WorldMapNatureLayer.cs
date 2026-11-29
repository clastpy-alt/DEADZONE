using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadzone.Visuals
{
    /// <summary>
    /// Merges the nature props into one mesh per material (rocks, each tree sub-mesh, mountains) so the whole layer costs a
    /// handful of draw calls, like the existing merged scenery. Models are normalised to map cells from their own bounds, so
    /// import scale or units do not matter. Returns meshes the caller owns (destroy them on rebuild).
    /// </summary>
    public static class WorldMapNatureLayer
    {
        public struct Part
        {
            public string name;
            public Mesh mesh;
            public Material material;
            public int triangles;
        }

        public static List<Part> Build(WorldMapNatureSet set, List<WorldMapNature.Prop> props, bool withMountains)
        {
            var parts = new List<Part>();
            if (set == null || !set.IsUsable) return parts;

            List<Mesh> rocks = set.ValidRocks();
            var rockCombine = new List<CombineInstance>();
            int treeSubMeshes = set.tree != null ? set.tree.subMeshCount : 0;
            var treeCombine = new List<CombineInstance>[treeSubMeshes];
            for (int i = 0; i < treeSubMeshes; i++) treeCombine[i] = new List<CombineInstance>();

            foreach (WorldMapNature.Prop p in props)
            {
                if (p.kind == WorldMapNature.Kind.Rock)
                {
                    Mesh mesh = rocks[Mathf.Clamp(p.variant, 0, rocks.Count - 1)];
                    float h = set.rockHeight * Mathf.Lerp(0.7f, 1.3f, p.size01);
                    rockCombine.Add(Instance(mesh, 0, p.position, p.yaw, h / Height(mesh)));
                }
                else if (set.tree != null)
                {
                    float h = set.treeHeight * Mathf.Lerp(0.8f, 1.25f, p.size01);
                    for (int s = 0; s < treeSubMeshes; s++)
                        treeCombine[s].Add(Instance(set.tree, s, p.position, p.yaw, h / Height(set.tree)));
                }
            }

            Add(parts, "Nature_Rocks", rockCombine, set.rockMaterial);
            for (int s = 0; s < treeSubMeshes; s++)
            {
                Material material = set.treeMaterials != null && s < set.treeMaterials.Length ? set.treeMaterials[s] : null;
                Add(parts, "Nature_Tree" + s, treeCombine[s], material);
            }

            if (withMountains && set.mountain != null && set.mountainMaterial != null)
            {
                var mountains = new List<CombineInstance>();
                float width = Mathf.Max(set.mountain.bounds.size.x, set.mountain.bounds.size.z);
                foreach (WorldMapNature.Backdrop b in WorldMapNature.Mountains())
                {
                    float scale = set.mountainWidth * Mathf.Lerp(0.75f, 1.1f, b.scale01) / Mathf.Max(0.001f, width);
                    mountains.Add(Instance(set.mountain, 0, b.position, b.yaw, scale));
                }
                Add(parts, "Nature_Mountains", mountains, set.mountainMaterial);
            }
            return parts;
        }

        private static float Height(Mesh mesh) => Mathf.Max(0.001f, mesh.bounds.size.y);

        /// <summary>Places the mesh so its lowest point sits on 'ground' (pivot-independent).</summary>
        private static CombineInstance Instance(Mesh mesh, int subMesh, Vector3 ground, float yaw, float scale)
        {
            Vector3 lift = new Vector3(-mesh.bounds.center.x, -mesh.bounds.min.y, -mesh.bounds.center.z) * scale;
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            Matrix4x4 m = Matrix4x4.TRS(ground + rotation * lift, rotation, Vector3.one * scale);
            return new CombineInstance { mesh = mesh, subMeshIndex = subMesh, transform = m };
        }

        private static void Add(List<Part> parts, string name, List<CombineInstance> combine, Material material)
        {
            if (combine.Count == 0 || material == null) return;
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(combine.ToArray(), true, true, false);
            mesh.RecalculateBounds();
            int tris = 0;
            for (int s = 0; s < mesh.subMeshCount; s++) tris += (int)mesh.GetIndexCount(s) / 3;
            parts.Add(new Part { name = name, mesh = mesh, material = material, triangles = tris });
        }
    }
}

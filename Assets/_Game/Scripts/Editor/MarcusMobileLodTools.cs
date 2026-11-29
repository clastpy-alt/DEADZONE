using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Deadzone.EditorTools
{
    /// <summary>DZ-006 diagnostics: what Marcus_Renegade really draws (per visible skinned part).</summary>
    public static partial class MarcusMobileLodTools
    {
        public static void Diag()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FabPremiumModels.MarcusPrefab);
            if (prefab == null) { Debug.LogWarning("[DZ-006] Marcus_Renegade not installed"); return; }
            int totalTris = 0, totalVerts = 0;
            foreach (SkinnedMeshRenderer r in VisibleSkinned(prefab))
            {
                Mesh m = r.sharedMesh;
                int tris = Enumerable.Range(0, m.subMeshCount).Sum(i => (int)m.GetIndexCount(i) / 3);
                totalTris += tris; totalVerts += m.vertexCount;
                Debug.Log($"[DZ-006] part {r.name}: tris {tris}, verts {m.vertexCount}, submeshes {m.subMeshCount}, blendshapes {m.blendShapeCount}, bones {r.bones.Length}, readable {m.isReadable}, lods {m.lodCount}");
            }
            Debug.Log($"[DZ-006] TOTAL visible tris {totalTris}, verts {totalVerts}, FabPremiumModels.Triangles={FabPremiumModels.Triangles(prefab)}");
        }

        /// <summary>Skinned parts that are drawn (active up to the root and enabled), as FabPremiumModels.Triangles counts them.</summary>
        public static List<SkinnedMeshRenderer> VisibleSkinned(GameObject root)
        {
            var list = new List<SkinnedMeshRenderer>();
            foreach (SkinnedMeshRenderer r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool drawn = r.enabled && r.sharedMesh != null;
                for (Transform t = r.transform; t != null && drawn; t = t.parent) drawn &= t.gameObject.activeSelf;
                if (drawn) list.Add(r);
            }
            return list;
        }
    }
}

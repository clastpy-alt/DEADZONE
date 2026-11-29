using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deadzone.Heroes;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deadzone.EditorTools
{
    /// <summary>
    /// DZ-006: mobile Marcus with a LODGroup (LOD0 ≤ 40 K, LOD1 ≈ 17 K, LOD2 ≈ 6.5 K triangles) built from the premium model without
    /// touching it. Each visible skinned part gets Unity Mesh LODs on a copy; the chosen level's triangles are extracted into a
    /// compacted mesh that keeps the original bind poses, bone weights and bone order, so the humanoid avatar, animations and
    /// equipment sockets work unchanged. Reduction is greedy (largest part first) and the head is protected on LOD0.
    /// </summary>
    public static partial class MarcusMobileLodTools
    {
        public const string MobilePrefab = FabPremiumModels.PremiumFolder + "/Marcus_Renegade_Mobile.prefab";
        public const string MeshAsset = FabPremiumModels.PremiumFolder + "/Mobile/Marcus_Mobile_Meshes.asset";
        public static readonly int[] TierTargets = { 40000, 17000, 6500 };
        public static readonly float[] TierScreenHeights = { 0.22f, 0.08f, 0.015f };

        /// <summary>
        /// Greedy level choice: while the tier is over budget, step the part with the most triangles to its next level. Head parts may
        /// drop at most 'headCap' levels on this tier. Pure, so it is unit-tested.
        /// </summary>
        public static int[] ChooseLevels(IReadOnlyList<int[]> trisPerLevel, IReadOnlyList<bool> isHead, int target, int headCap)
        {
            var level = new int[trisPerLevel.Count];
            int Total() => Enumerable.Range(0, level.Length).Sum(i => trisPerLevel[i][level[i]]);
            while (Total() > target)
            {
                int best = -1;
                for (int i = 0; i < level.Length; i++)
                {
                    bool canStep = level[i] + 1 < trisPerLevel[i].Length && (!isHead[i] || level[i] + 1 <= headCap);
                    if (canStep && (best < 0 || trisPerLevel[i][level[i]] > trisPerLevel[best][level[best]])) best = i;
                }
                if (best < 0) break;   // nothing left to reduce
                level[best]++;
            }
            return level;
        }

        [MenuItem("Tools/DEADZONE/Fab/Build Mobile Marcus (LOD)")]
        public static void BuildMobile()
        {
            var premium = AssetDatabase.LoadAssetAtPath<GameObject>(FabPremiumModels.MarcusPrefab);
            if (premium == null) { Debug.LogWarning("[DZ-006] Marcus_Renegade not installed — nothing to build."); return; }
            List<SkinnedMeshRenderer> parts = VisibleSkinned(premium);

            var restoreReadable = new List<ModelImporter>();
            var lodMeshes = new List<Mesh>();
            try
            {
                foreach (SkinnedMeshRenderer part in parts)
                {
                    if (AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(part.sharedMesh)) is ModelImporter mi && !mi.isReadable)
                    {
                        mi.isReadable = true; mi.SaveAndReimport(); restoreReadable.Add(mi);
                    }
                }
                parts = VisibleSkinned(AssetDatabase.LoadAssetAtPath<GameObject>(FabPremiumModels.MarcusPrefab));

                var trisPerLevel = new List<int[]>();
                foreach (SkinnedMeshRenderer part in parts)
                {
                    Mesh copy = Object.Instantiate(part.sharedMesh);
                    copy.name = part.sharedMesh.name;
                    MeshLodUtility.GenerateMeshLods(copy, 0, -1);
                    lodMeshes.Add(copy);
                    trisPerLevel.Add(copy.GetLods(0).Select(r => (int)r.indexCount / 3).ToArray());
                }
                bool[] head = parts.Select(p => p.name.Contains("Head")).ToArray();
                int[][] tiers =
                {
                    ChooseLevels(trisPerLevel, head, TierTargets[0], 1),
                    ChooseLevels(trisPerLevel, head, TierTargets[1], 3),
                    ChooseLevels(trisPerLevel, head, TierTargets[2], 99),
                };

                Directory.CreateDirectory(Path.GetDirectoryName(MeshAsset));
                if (AssetDatabase.LoadMainAssetAtPath(MeshAsset) != null) AssetDatabase.DeleteAsset(MeshAsset);
                Mesh container = null;   // first generated mesh is the main asset, the rest are sub-assets
                var tierMeshes = new Mesh[3][];
                var report = new List<string>();
                for (int t = 0; t < 3; t++)
                {
                    tierMeshes[t] = new Mesh[parts.Count];
                    int total = 0;
                    for (int i = 0; i < parts.Count; i++)
                    {
                        Mesh reduced = Extract(lodMeshes[i], tiers[t][i], $"{parts[i].name}_LOD{t}");
                        if (container == null) { AssetDatabase.CreateAsset(reduced, MeshAsset); container = reduced; }
                        else AssetDatabase.AddObjectToAsset(reduced, container);
                        tierMeshes[t][i] = reduced;
                        total += (int)reduced.GetIndexCount(0) / 3;
                    }
                    report.Add($"LOD{t}: {total} tris (target ≤ {TierTargets[t]}), levels [{string.Join(",", tiers[t])}]");
                }
                AssetDatabase.SaveAssets();

                GameObject mobile = AssembleMobilePrefab(tierMeshes);
                LinkHero(mobile);
                Debug.Log("[DZ-006] Mobile Marcus built:\n" + string.Join("\n", report));
            }
            finally
            {
                foreach (Mesh m in lodMeshes) Object.DestroyImmediate(m);
                foreach (ModelImporter mi in restoreReadable) { mi.isReadable = false; mi.SaveAndReimport(); }
            }
        }

        /// <summary>Compacted copy of one Mesh LOD level: only the vertices that level uses, original bind poses and bone weights.</summary>
        public static Mesh Extract(Mesh withLods, int level, string name)
        {
            SubMeshDescriptor desc = withLods.GetSubMesh(0);
            MeshLodRange range = withLods.GetLods(0)[Mathf.Clamp(level, 0, withLods.lodCount - 1)];
            int[] all = withLods.GetIndices(0, false);              // whole sub-mesh buffer incl. every LOD (relative to baseVertex)
            if (range.indexStart + range.indexCount > all.Length)
                all = ReadRawIndices(withLods, desc);                // fallback when GetIndices only returns LOD0
            var map = new Dictionary<int, int>();
            var order = new List<int>();
            var indices = new int[range.indexCount];
            for (int k = 0; k < range.indexCount; k++)
            {
                int old = all[range.indexStart + k];
                if (!map.TryGetValue(old, out int fresh)) { fresh = order.Count; map.Add(old, fresh); order.Add(old); }
                indices[k] = fresh;
            }

            var mesh = new Mesh { name = name, indexFormat = order.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            Vector3[] v = withLods.vertices, n = withLods.normals;
            Vector4[] tan = withLods.tangents;
            Color[] col = withLods.colors;
            mesh.SetVertices(order.Select(i => v[i + desc.baseVertex]).ToList());
            if (n.Length > 0) mesh.SetNormals(order.Select(i => n[i + desc.baseVertex]).ToList());
            if (tan.Length > 0) mesh.SetTangents(order.Select(i => tan[i + desc.baseVertex]).ToList());
            if (col.Length > 0) mesh.SetColors(order.Select(i => col[i + desc.baseVertex]).ToList());
            for (int ch = 0; ch < 4; ch++)
            {
                var uv = new List<Vector2>();
                withLods.GetUVs(ch, uv);
                if (uv.Count > 0) mesh.SetUVs(ch, order.Select(i => uv[i + desc.baseVertex]).ToList());
            }

            NativeArray<byte> perVertex = withLods.GetBonesPerVertex();
            NativeArray<BoneWeight1> weights = withLods.GetAllBoneWeights();
            var starts = new int[perVertex.Length];
            for (int i = 1; i < perVertex.Length; i++) starts[i] = starts[i - 1] + perVertex[i - 1];
            var newPer = new NativeArray<byte>(order.Count, Allocator.Temp);
            var newWeights = new List<BoneWeight1>();
            for (int j = 0; j < order.Count; j++)
            {
                int src = order[j] + desc.baseVertex;
                newPer[j] = perVertex[src];
                for (int w = 0; w < perVertex[src]; w++) newWeights.Add(weights[starts[src] + w]);
            }
            var newWeightArray = new NativeArray<BoneWeight1>(newWeights.ToArray(), Allocator.Temp);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0);
            mesh.bindposes = withLods.bindposes;
            mesh.SetBoneWeights(newPer, newWeightArray);
            newPer.Dispose(); newWeightArray.Dispose();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static int[] ReadRawIndices(Mesh mesh, SubMeshDescriptor desc)
        {
            using (Mesh.MeshDataArray data = Mesh.AcquireReadOnlyMeshData(mesh))
            {
                Mesh.MeshData md = data[0];
                var result = new List<int>();
                if (md.indexFormat == IndexFormat.UInt16)
                {
                    NativeArray<ushort> raw = md.GetIndexData<ushort>();
                    for (int i = desc.indexStart; i < raw.Length; i++) result.Add(raw[i]);
                }
                else
                {
                    NativeArray<int> raw = md.GetIndexData<int>();
                    for (int i = desc.indexStart; i < raw.Length; i++) result.Add(raw[i]);
                }
                return result.ToArray();
            }
        }

        private static GameObject AssembleMobilePrefab(Mesh[][] tierMeshes)
        {
            var premium = AssetDatabase.LoadAssetAtPath<GameObject>(FabPremiumModels.MarcusPrefab);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(premium);
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = Path.GetFileNameWithoutExtension(MobilePrefab);
                List<SkinnedMeshRenderer> parts = VisibleSkinned(instance);
                var tierRenderers = new List<Renderer>[3] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
                for (int i = 0; i < parts.Count; i++)
                {
                    SkinnedMeshRenderer lod0 = parts[i];
                    lod0.sharedMesh = tierMeshes[0][i];
                    tierRenderers[0].Add(lod0);
                    for (int t = 1; t < 3; t++)
                    {
                        var go = new GameObject($"{lod0.name}_LOD{t}");
                        go.transform.SetParent(lod0.transform.parent, false);
                        go.transform.localPosition = lod0.transform.localPosition;
                        go.transform.localRotation = lod0.transform.localRotation;
                        go.transform.localScale = lod0.transform.localScale;
                        var r = go.AddComponent<SkinnedMeshRenderer>();
                        r.sharedMesh = tierMeshes[t][i];
                        r.bones = lod0.bones;
                        r.rootBone = lod0.rootBone;
                        r.sharedMaterials = lod0.sharedMaterials;
                        r.localBounds = lod0.localBounds;
                        r.quality = SkinQuality.Bone2;   // cheaper skinning on the far levels
                        tierRenderers[t].Add(r);
                    }
                }
                // Hidden optional parts stay hidden and are removed from the mobile copy entirely.
                foreach (Transform t in instance.GetComponentsInChildren<Transform>(true).Where(t => !t.gameObject.activeSelf && t.GetComponent<Renderer>() != null).ToList())
                    Object.DestroyImmediate(t.gameObject);

                LODGroup group = instance.GetComponent<LODGroup>();
                if (group == null) group = instance.AddComponent<LODGroup>();   // Unity "missing" is not C# null: no ??
                group.SetLODs(Enumerable.Range(0, 3).Select(t => new LOD(TierScreenHeights[t], tierRenderers[t].ToArray())).ToArray());
                group.RecalculateBounds();
                return PrefabUtility.SaveAsPrefabAsset(instance, MobilePrefab);
            }
            finally { Object.DestroyImmediate(instance); }
        }

        private static void LinkHero(GameObject mobile)
        {
            var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(FabPremiumModels.MarcusHero);
            if (hero == null || mobile == null || hero.mobileModelPrefab == mobile) return;
            hero.mobileModelPrefab = mobile;
            EditorUtility.SetDirty(hero);
            AssetDatabase.SaveAssets();
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.Visuals
{
    /// <summary>
    /// Pooled real zombies shown at one horde when the player zooms in on it. Visual only: no colliders, no shadows, never touches
    /// the horde's data, strength or battle values. Instances are created once and reused (Show/Hide only toggles them).
    /// </summary>
    public sealed class WorldMapZombieCrowd
    {
        private sealed class Walker
        {
            public GameObject go;
            public Animator animator;
            public Vector3 home;
            public float phase, radius, speed;
        }

        public const string SpeedParameter = "Speed";
        private readonly Transform root;
        private readonly WorldMapZombieSet set;
        private readonly float displayHeight;
        private readonly List<Walker> pool = new List<Walker>();

        public int ActiveCount { get; private set; }
        public int PooledCount => pool.Count;
        public string NodeId { get; private set; }

        public WorldMapZombieCrowd(Transform parent, WorldMapZombieSet set, float displayHeightOverride = -1f)
        {
            this.set = set;
            displayHeight = displayHeightOverride > 0f ? displayHeightOverride : set != null ? set.height : 1f;
            root = new GameObject("ZombieCrowd").transform;
            root.SetParent(parent, false);
        }

        public bool IsUsable => set != null && set.walker != null;

        public static int CapFor(GraphicsQuality quality) => quality == GraphicsQuality.Low ? 3 : quality == GraphicsQuality.Medium ? 5 : 7;

        public static List<Vector3> Slots(Vector3 center, int count, int seed)
        {
            var slots = new List<Vector3>();
            for (int i = 0; i < count; i++)
            {
                float a = WorldMapMarkers.Hash(seed, i + 20) * Mathf.PI * 2f;
                float r = 0.12f + WorldMapMarkers.Hash(seed, i + 40) * 0.3f;
                slots.Add(center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            }
            return slots;
        }

        public void Show(string nodeId, Vector3 center, int count, int seed) =>
            Show(nodeId, center, count, seed, null);

        public void Show(string nodeId, Vector3 center, int count, int seed, IReadOnlyList<Vector3> customLocalSlots)
        {
            if (!IsUsable) return;
            NodeId = nodeId;
            List<Vector3> slots = customLocalSlots != null
                ? new List<Vector3>(customLocalSlots)
                : Slots(center, count, seed);
            while (pool.Count < count) pool.Add(Create());
            for (int i = 0; i < pool.Count; i++)
            {
                Walker w = pool[i];
                bool on = i < count;
                w.go.SetActive(on);
                if (!on) continue;
                w.home = slots[i];
                w.phase = WorldMapMarkers.Hash(seed, i + 60) * Mathf.PI * 2f;
                w.radius = 0.05f + WorldMapMarkers.Hash(seed, i + 80) * 0.05f;
                w.speed = 0.35f + WorldMapMarkers.Hash(seed, i + 90) * 0.25f;
                w.go.transform.localPosition = w.home;
            }
            ActiveCount = count;
        }

        public void Hide()
        {
            foreach (Walker w in pool) w.go.SetActive(false);
            ActiveCount = 0;
            NodeId = null;
        }

        public void Tick(float time, bool reducedMotion, System.Func<float, float, float> heightAt)
        {
            for (int i = 0; i < ActiveCount && i < pool.Count; i++)
            {
                Walker w = pool[i];
                float a = reducedMotion ? w.phase : w.phase + time * w.speed;
                var offset = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * w.radius;
                Vector3 p = w.home + offset;
                if (heightAt != null) p.y = heightAt(p.x, p.z);
                w.go.transform.localPosition = p;
                if (!reducedMotion)
                {
                    Vector3 tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                    w.go.transform.localRotation = Quaternion.LookRotation(tangent, Vector3.up);
                }
                if (w.animator != null && w.animator.runtimeAnimatorController != null)
                    w.animator.SetFloat(SpeedParameter, reducedMotion ? 0f : 1f);
            }
        }

        private Walker Create()
        {
            GameObject go = Object.Instantiate(set.walker, root, false);
            go.name = "Walker" + pool.Count;
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Kill(c);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            go.transform.localScale = Vector3.one * NormalisedScale(go, displayHeight) * VariantScale(pool.Count);
            var animator = go.GetComponentInChildren<Animator>(true);
            if (animator != null) animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            go.SetActive(false);
            return new Walker { go = go, animator = animator };
        }

        /// <summary>7.txt §14: deterministic size variation so a close-up horde does not look like clones.</summary>
        public static float VariantScale(int index) => 0.94f + (((index % 3) + 3) % 3) * 0.05f;

        public static float NormalisedScale(GameObject model, float height)
        {
            float tallest = 0f;
            foreach (SkinnedMeshRenderer s in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (s.sharedMesh != null)
                    tallest = Mathf.Max(tallest, s.sharedMesh.bounds.size.y * Mathf.Abs(s.transform.lossyScale.y / Mathf.Max(1e-5f, model.transform.lossyScale.y)));
            foreach (MeshFilter f in model.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh != null)
                    tallest = Mathf.Max(tallest, f.sharedMesh.bounds.size.y * Mathf.Abs(f.transform.lossyScale.y / Mathf.Max(1e-5f, model.transform.lossyScale.y)));
            return tallest > 1e-4f ? height / tallest : 1f;
        }

        /// <summary>ANIM-001: fires an animator trigger ("Attack"/"Hit"/"Death") on one visible walker. Index wraps.</summary>
        public bool SetTrigger(int index, string trigger)
        {
            if (string.IsNullOrEmpty(trigger)) return false;
            int visible = 0;
            foreach (Walker w in pool) if (w.go != null && w.go.activeSelf) visible++;
            if (visible == 0) return false;
            index = ((index % visible) + visible) % visible;
            int seen = 0;
            foreach (Walker w in pool)
            {
                if (w.go == null || !w.go.activeSelf) continue;
                if (seen++ != index) continue;
                if (w.animator == null || w.animator.runtimeAnimatorController == null) return false;
                w.animator.SetTrigger(trigger);
                return true;
            }
            return false;
        }

        public void Dispose()
        {
            foreach (Walker w in pool) if (w.go != null) Kill(w.go);
            pool.Clear();
            if (root != null) Kill(root.gameObject);
        }

        private static void Kill(Object target)
        {
            if (target == null) return;
            if (Application.isPlaying) Object.Destroy(target);
            else Object.DestroyImmediate(target);
        }
    }
}
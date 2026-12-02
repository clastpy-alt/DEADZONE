using UnityEngine;

namespace Deadzone.Visuals
{
    /// <summary>
    /// Shared access to the original Blender base-prop set (7.txt §20): one model, one baked atlas
    /// material, and small helpers so the Base dressing and the battle stage reuse the same art.
    /// </summary>
    public static class BasePropsArt
    {
        public const string ModelPath = "Models/BaseProps";
        public const string BaseMapPath = "Models/BaseProps_BaseMap";
        public const string EmissionPath = "Models/BaseProps_Emission";

        private static Material cached;

        public static GameObject LoadModel() => Resources.Load<GameObject>(ModelPath);

        public static Material Material()
        {
            if (cached != null) return cached;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            cached = new Material(shader) { name = "BaseProps_PH" };
            Texture2D baseMap = Resources.Load<Texture2D>(BaseMapPath);
            if (baseMap != null) cached.SetTexture("_BaseMap", baseMap);
            Texture2D emission = Resources.Load<Texture2D>(EmissionPath);
            if (emission != null)
            {
                cached.SetTexture("_EmissionMap", emission);
                cached.EnableKeyword("_EMISSION");
                cached.SetColor("_EmissionColor", Color.white * 1.6f);
                cached.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            return cached;
        }

        public static Transform FindPart(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child == root) continue;
                if (child.name == name || child.name.StartsWith(name + ".")) return child;
            }
            return null;
        }

        /// <summary>Clones one prop under a parent, with the atlas material, no colliders and no shadows.</summary>
        public static GameObject Clone(Transform parent, Transform part, string name, Vector3 position, float yaw, float scale, Material material)
        {
            if (part == null) return null;
            GameObject clone = Object.Instantiate(part.gameObject, parent, false);
            clone.name = name;
            // Positions are local to the caller's parent (Base root or the battle stage root, which is far from the origin).
            clone.transform.localPosition = position;
            clone.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            clone.transform.localScale = Vector3.one * scale;
            foreach (Renderer renderer in clone.GetComponentsInChildren<Renderer>(true))
            {
                if (material != null) renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            foreach (Collider collider in clone.GetComponentsInChildren<Collider>(true)) Kill(collider);
            return clone;
        }

        public static void Kill(Object target)
        {
            if (target == null) return;
            if (Application.isPlaying) Object.Destroy(target);
            else Object.DestroyImmediate(target);
        }
    }
}

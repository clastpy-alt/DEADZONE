using UnityEngine;

namespace Deadzone.Visuals
{
    /// <summary>
    /// Separate boss preview stage (GFX-006): dark ground, a cold key light, a warm rim light and a low hero camera around a model.
    /// Built at runtime so no scene asset depends on the git-ignored prototype. Returns the root; the caller destroys it.
    /// </summary>
    public static class TitanPreviewStage
    {
        public const string RootName = "TitanPreviewStage";

        public static GameObject Build(GameObject modelPrefab, out Camera camera, out GameObject model)
        {
            var root = new GameObject(RootName);
            root.transform.position = new Vector3(-6000f, 0f, -6000f);   // far from the base and the world-map rig

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(root.transform, false);
            ground.transform.localScale = new Vector3(3f, 1f, 3f);
            var groundRenderer = ground.GetComponent<Renderer>();
            groundRenderer.material.color = new Color(0.12f, 0.12f, 0.11f);
            Object.Destroy(ground.GetComponent<Collider>());

            model = Object.Instantiate(modelPrefab, root.transform, false);
            model.name = modelPrefab.name;
            Bounds b = BoundsOf(model);
            model.transform.position += Vector3.up * (root.transform.position.y - b.min.y);   // feet on the stage floor
            b = BoundsOf(model);

            Light key = new GameObject("KeyLight").AddComponent<Light>();
            key.transform.SetParent(root.transform, false);
            key.type = LightType.Directional;
            key.color = new Color(0.75f, 0.82f, 0.95f);
            key.intensity = 1.1f;
            key.transform.rotation = Quaternion.Euler(38f, -35f, 0f);

            Light rim = new GameObject("RimLight").AddComponent<Light>();
            rim.transform.SetParent(root.transform, false);
            rim.type = LightType.Point;
            rim.color = new Color(1f, 0.45f, 0.2f);
            rim.intensity = 3f;
            rim.range = b.size.y * 3f;
            rim.transform.position = b.center + new Vector3(-b.size.y * 0.6f, b.size.y * 0.3f, b.size.y * 0.9f);

            camera = new GameObject("PreviewCamera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.fieldOfView = 35f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.06f, 0.07f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 200f;
            float distance = b.size.y / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;   // full silhouette incl. both arms in a portrait frame
            camera.transform.position = b.center + new Vector3(0.35f, -0.12f, 1f).normalized * distance;
            camera.transform.LookAt(b.center + Vector3.up * b.size.y * 0.05f);
            return root;
        }

        public static Bounds BoundsOf(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }
    }
}

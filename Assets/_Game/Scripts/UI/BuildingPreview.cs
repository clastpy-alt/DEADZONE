using Deadzone.Buildings;
using UnityEngine;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// Large live preview of the selected building for the info sheet (PHASE 02.5): a clone of the building's generated visual
    /// is placed far away from the base and turned slowly in front of a small off-screen camera that renders into a RenderTexture.
    /// It only renders while a building is selected, at 15 frames per second, and uses the scene lighting, so it matches the base.
    /// A building without a generated visual simply shows no preview.
    /// </summary>
    public sealed class BuildingPreview : MonoBehaviour
    {
        private const float RenderInterval = 1f / 15f;

        /// <summary>Render texture size (square). Set before the first Show.</summary>
        public int TextureSize { get; set; } = 384;
        /// <summary>Extra framing so tall or wide models are never cut (1 = tight bounding sphere).</summary>
        public float FrameMargin { get; set; } = 1.02f;
        /// <summary>Adds a soft key light and a rim light around the stage (point/spot lights with a short range: the base is not lit).</summary>
        public bool StudioLights { get; set; }
        /// <summary>Background colour of the stage camera.</summary>
        public Color Background { get; set; } = new Color32(0x16, 0x1C, 0x23, 255);
        private const float TurnSpeed = 22f;
        /// <summary>Where the off-screen stage is built. A second preview (e.g. the HQ screen) uses another spot so the two never see each other.</summary>
        public Vector3 Origin { get; set; } = new Vector3(4000f, 0f, 4000f);

        [SerializeField] private RawImage target;

        private RenderTexture texture;
        private Camera previewCamera;
        private Transform pivot;
        private GameObject clone;
        private Vector3 center;
        private float distance;
        private float yaw = 35f;
        private float nextRender;

        public void Bind(RawImage image) => target = image;

        public void Show(BuildingSelectable building)
        {
            Clear();
            if (building == null || target == null) return;

            // The scene instance is static-batched at runtime (a clone of it renders nothing), so the clone is made from the prefab
            // asset and the tier groups are then switched to the same state as the scene instance.
            Transform live = building.transform.Find("Mil_Visual");
            if (live == null) return;
            GameObject prefab = building.Definition != null ? building.Definition.prefab : null;
            Transform source = prefab != null ? prefab.transform.Find("Mil_Visual") : null;

            EnsureRig();
            clone = Instantiate(source != null ? source.gameObject : live.gameObject, pivot);
            clone.transform.localPosition = live.localPosition;
            clone.transform.localRotation = live.localRotation;
            clone.SetActive(true);
            CopyActiveStates(live, clone.transform);

            Renderer[] renderers = clone.GetComponentsInChildren<Renderer>(false);
            if (renderers.Length == 0)
            {
                Debug.LogWarning($"[DEADZONE] BuildingPreview: '{building.BuildingId}' has no active renderers in its Mil_Visual clone (prefab visual: {(source != null)}).");
                Clear();
                return;
            }
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);

            center = bounds.center;
            float radius = Mathf.Max(0.5f, bounds.extents.magnitude);
            distance = radius / Mathf.Sin(previewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad) * FrameMargin;
            if (StudioLights) PlaceStudioLights(radius);
            previewCamera.nearClipPlane = Mathf.Max(0.1f, distance - radius * 1.5f);
            previewCamera.farClipPlane = distance + radius * 2f;

            target.texture = texture;
            target.enabled = true;
            previewCamera.enabled = true;
            nextRender = 0f;
        }

        public void Clear()
        {
            if (clone != null) Destroy(clone);
            clone = null;
            if (previewCamera != null) previewCamera.enabled = false;
            if (target != null) target.enabled = false;
        }

        private static void CopyActiveStates(Transform from, Transform to)
        {
            int count = Mathf.Min(from.childCount, to.childCount);
            for (int i = 0; i < count; i++)
            {
                Transform source = from.GetChild(i);
                Transform target = to.GetChild(i);
                if (source.name != target.name) continue;
                target.gameObject.SetActive(source.gameObject.activeSelf);
                CopyActiveStates(source, target);
            }
        }

        private void EnsureRig()
        {
            if (previewCamera != null) return;

            texture = new RenderTexture(TextureSize, TextureSize, 24, RenderTextureFormat.ARGB32) { name = "BuildingPreview" };

            var rig = new GameObject("BuildingPreviewRig");
            rig.transform.position = Origin;
            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(rig.transform, false);

            // The camera must NOT be a parent/child of the pivot: it is moved every frame to orbit the building.
            var cameraObject = new GameObject("BuildingPreviewCamera");
            cameraObject.transform.SetParent(rig.transform, false);
            previewCamera = cameraObject.AddComponent<Camera>();
            previewCamera.enabled = false; // switched on only while a building is shown (URP renders enabled cameras itself)
            previewCamera.targetTexture = texture;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = Background;
            previewCamera.fieldOfView = 24f;
            previewCamera.allowHDR = false;
            previewCamera.allowMSAA = false;
            previewCamera.depth = -20f;
        }

        private Light keyLight, rimLight;

        private void PlaceStudioLights(float radius)
        {
            Transform rig = pivot.parent;
            if (keyLight == null)
            {
                keyLight = new GameObject("KeyLight").AddComponent<Light>();
                keyLight.transform.SetParent(rig, false);
                keyLight.type = LightType.Point;
                keyLight.color = new Color(1f, 0.95f, 0.86f);
                rimLight = new GameObject("RimLight").AddComponent<Light>();
                rimLight.transform.SetParent(rig, false);
                rimLight.type = LightType.Point;
                rimLight.color = new Color(0.62f, 0.78f, 1f);
            }
            // Key: front-left above, soft. Rim: behind and above, cool, outlines the silhouette against the dark hangar.
            keyLight.transform.position = center + new Vector3(-radius * 1.6f, radius * 1.8f, -radius * 1.6f);
            keyLight.range = radius * 6f;
            keyLight.intensity = 2.2f;
            rimLight.transform.position = center + new Vector3(radius * 1.4f, radius * 1.2f, radius * 1.9f);
            rimLight.range = radius * 6f;
            rimLight.intensity = 1.6f;
        }

        private void LateUpdate()
        {
            if (clone == null || previewCamera == null || Time.unscaledTime < nextRender) return;
            nextRender = Time.unscaledTime + RenderInterval;

            yaw += TurnSpeed * RenderInterval;
            Quaternion rotation = Quaternion.Euler(30f, yaw, 0f);
            previewCamera.transform.position = center - rotation * Vector3.forward * distance;
            previewCamera.transform.rotation = rotation;
        }

        private void OnDestroy()
        {
            if (previewCamera != null && previewCamera.transform.parent != null) Destroy(previewCamera.transform.parent.gameObject);
            if (texture != null) texture.Release();
        }
    }
}

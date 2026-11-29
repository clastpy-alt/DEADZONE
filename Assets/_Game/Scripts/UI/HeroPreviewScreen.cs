using System.Text;
using Deadzone.Core;
using Deadzone.Equipment;
using Deadzone.Heroes;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// Real-time 3D hero preview (premium hero screen): the commander's model on a dark hangar stage with studio lights, drawn by an off-screen camera into
    /// a render texture, turned by dragging and zoomed by pinch or wheel, with the worn equipment listed under it. The stage is built from code far from the
    /// world origin so nothing else in the scene is lit or seen. The model comes from HeroDefinition.modelPrefab, so a better model replaces the placeholder
    /// by changing that one field; nothing here depends on which model it is.
    /// </summary>
    public sealed class HeroPreviewScreen : MonoBehaviour, IDragHandler, IScrollHandler
    {
        public static readonly Vector3 StageOrigin = new Vector3(12000f, 0f, 12000f);
        public const float ModelHeight = 1.8f;
        public const float MinDistance = 2.3f, MaxDistance = 5.4f;
        public const float DegreesPerPixel = 0.45f;
        public const int TextureWidth = 720, TextureHeight = 1280;

        public static HeroPreviewScreen Current { get; private set; }

        private string heroId;
        private GameObject stageRoot;
        private GameObject modelInstance;
        private Camera stageCamera;
        private RenderTexture texture;
        private float yaw = 160f;
        private float zoom = 0.2f;                 // 0 = far, 1 = close
        private float lastPinch;
        private TMP_Text equipmentText;

        public string HeroId => heroId;
        public GameObject Model => modelInstance;
        public Camera StageCamera => stageCamera;
        public RenderTexture Texture => texture;
        public float Yaw => yaw;
        public float Zoom => zoom;
        public string EquipmentSummary => equipmentText != null ? equipmentText.text : string.Empty;

        // ------------------------------------------------------------------ open and close

        public static HeroPreviewScreen Open(string heroId)
        {
            if (!Game.IsInitialized || string.IsNullOrEmpty(heroId)) return null;
            HeroDefinition definition = Game.Heroes.GetDefinition(heroId);
            if (definition == null || definition.PreviewModel == null) return null;
            Close();

            var go = new GameObject("HeroPreview", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(HeroPreviewScreen));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 550;                    // above the panels and the guide, below the celebration effect
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            Current = go.GetComponent<HeroPreviewScreen>();
            Current.Build(heroId, definition);
            return Current;
        }

        public static void Close()
        {
            if (Current == null) return;
            Destroy(Current.gameObject);
            Current = null;
        }

        private void OnDestroy()
        {
            if (stageRoot != null) Destroy(stageRoot);
            if (texture != null) { texture.Release(); Destroy(texture); }
            if (Current == this) Current = null;
        }

        // ------------------------------------------------------------------ stage

        private static Material Pack(string key, Color fallback)
        {
            Material source = Resources.Load<Material>("WorldMapPack/" + key);
            if (source != null) return source;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var created = new Material(shader != null ? shader : Shader.Find("Sprites/Default")) { color = fallback };
            return created;
        }

        /// <summary>A copy of a pack material with its colour scaled down: the hangar is dark, and an instance leaves the shared map material untouched.</summary>
        private static Material Dark(string key, Color fallback, float scale)
        {
            var copy = new Material(Pack(key, fallback));
            Color c = copy.HasProperty("_BaseColor") ? copy.GetColor("_BaseColor") : copy.color;
            Color dark = new Color(c.r * scale, c.g * scale, c.b * scale, c.a);
            if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", dark); else copy.color = dark;
            return copy;
        }

        private static GameObject Prop(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        private static Light MakeLight(string name, LightType type, Transform parent, Vector3 position, Vector3 lookAt, Color color, float intensity, float range, float spotAngle = 60f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.LookAt(parent.TransformPoint(lookAt));
            Light light = go.AddComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = spotAngle;
            light.shadows = LightShadows.None;       // mobile: the floor shadow is a dark disc under the feet, not a shadow map
            return light;
        }

        private void BuildStage(HeroDefinition definition)
        {
            stageRoot = new GameObject("HeroPreviewStage");
            stageRoot.transform.position = StageOrigin;
            Transform root = stageRoot.transform;

            Material floor = Dark("concreteDark", new Color(0.12f, 0.13f, 0.14f), 0.35f);
            Material steel = Dark("steel", new Color(0.25f, 0.27f, 0.3f), 0.55f);
            Material lamp = Pack("white", Color.white);

            // Dark military hangar: a round plinth, a back wall, two pillars and ceiling light bars (placeholders until a hangar pack is licensed).
            Prop("Floor_PH", PrimitiveType.Cylinder, root, new Vector3(0f, -0.05f, 0f), new Vector3(5.2f, 0.05f, 5.2f), floor);
            Prop("Plinth_PH", PrimitiveType.Cylinder, root, new Vector3(0f, 0.01f, 0f), new Vector3(2.1f, 0.03f, 2.1f), steel);
            Prop("BackWall_PH", PrimitiveType.Cube, root, new Vector3(0f, 2.6f, 4.2f), new Vector3(16f, 7f, 0.4f), floor);
            Prop("PillarL_PH", PrimitiveType.Cube, root, new Vector3(-3.2f, 2.6f, 3.6f), new Vector3(0.6f, 7f, 0.6f), steel);
            Prop("PillarR_PH", PrimitiveType.Cube, root, new Vector3(3.2f, 2.6f, 3.6f), new Vector3(0.6f, 7f, 0.6f), steel);
            Prop("CeilingBarL_PH", PrimitiveType.Cube, root, new Vector3(-1.6f, 5.2f, 1.4f), new Vector3(0.18f, 0.08f, 4.6f), lamp);
            Prop("CeilingBarR_PH", PrimitiveType.Cube, root, new Vector3(1.6f, 5.2f, 1.4f), new Vector3(0.18f, 0.08f, 4.6f), lamp);

            // Studio lighting: warm key from the front left, cool rim from behind, soft fill; spot and point lights only, so the rest of the scene stays dark.
            MakeLight("Key", LightType.Spot, root, new Vector3(-2.4f, 3.4f, -3.2f), new Vector3(0f, 1.1f, 0f), new Color(1f, 0.93f, 0.82f), 26f, 14f, 55f);
            MakeLight("Rim", LightType.Spot, root, new Vector3(2.6f, 3.0f, 3.0f), new Vector3(0f, 1.2f, 0f), new Color(0.55f, 0.75f, 1f), 24f, 14f, 60f);
            MakeLight("Fill", LightType.Point, root, new Vector3(2.8f, 1.2f, -2.6f), new Vector3(0f, 1f, 0f), new Color(0.8f, 0.85f, 0.95f), 3f, 10f);
            MakeLight("Hangar", LightType.Point, root, new Vector3(0f, 4.6f, 1.2f), new Vector3(0f, 0f, 0f), new Color(0.75f, 0.8f, 0.9f), 6f, 12f);

            // The model, scaled to a standard height with its feet on the plinth, turning around its own vertical axis.
            modelInstance = Instantiate(definition.PreviewModel, root);
            modelInstance.name = "Model";
            foreach (Collider c in modelInstance.GetComponentsInChildren<Collider>()) Destroy(c);
            RemoveStrayPrimitives(modelInstance);
            Normalize(modelInstance.transform);
            Animator animator = modelInstance.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            var cameraObject = new GameObject("PreviewCamera");
            cameraObject.transform.SetParent(root, false);
            stageCamera = cameraObject.AddComponent<Camera>();
            stageCamera.clearFlags = CameraClearFlags.SolidColor;
            stageCamera.backgroundColor = new Color(0.035f, 0.04f, 0.05f);
            stageCamera.fieldOfView = 30f;
            stageCamera.nearClipPlane = 0.1f;
            stageCamera.farClipPlane = 40f;
            stageCamera.allowHDR = false;
            stageCamera.allowMSAA = false;
            stageCamera.depth = -20;
            texture = new RenderTexture(TextureWidth, TextureHeight, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2, name = "HeroPreviewRT" };
            stageCamera.targetTexture = texture;
            ApplyView();
        }

        private static readonly string[] PrimitiveNames = { "icosphere", "sphere", "cube", "cylinder", "plane", "circle", "cone", "torus", "suzanne" };

        /// <summary>
        /// The six commander FBX files carry a leftover default Blender "Icosphere" (a 1.5 m ball with the default material) next to the real skinned mesh.
        /// A mesh that has the name of a default primitive is hidden whenever a skinned mesh is present, so the ball is never drawn or measured (BUG_TRACKER B-016).
        /// </summary>
        public static int RemoveStrayPrimitives(GameObject model)
        {
            if (model.GetComponentInChildren<SkinnedMeshRenderer>() == null) return 0;
            int removed = 0;
            foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                string name = renderer.name.ToLowerInvariant();
                if (!System.Array.Exists(PrimitiveNames, p => name.StartsWith(p))) continue;
                renderer.gameObject.SetActive(false);       // inactive objects are not measured or drawn; Destroy would only act at the end of the frame
                Destroy(renderer.gameObject);
                removed++;
            }
            return removed;
        }

        /// <summary>Puts the model upright at the stage centre with its height set to ModelHeight, whatever the source scale and pivot were.</summary>
        private static void Normalize(Transform model)
        {
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            float height = Mathf.Max(0.01f, bounds.size.y);
            float scale = ModelHeight / height;
            model.localScale = Vector3.one * scale;
            // Re-measure at the new scale and put the feet at y = 0 and the middle at x = z = 0 of the stage.
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            Vector3 stageCentre = model.parent != null ? model.parent.position : Vector3.zero;
            model.position += new Vector3(stageCentre.x - bounds.center.x, stageCentre.y - bounds.min.y, stageCentre.z - bounds.center.z);
        }

        // ------------------------------------------------------------------ view

        private void ApplyView()
        {
            if (stageCamera == null || modelInstance == null) return;
            float distance = Mathf.Lerp(MaxDistance, MinDistance, zoom);
            float focus = Mathf.Lerp(0.95f, 1.35f, zoom);                 // closer means the upper body
            Vector3 target = StageOrigin + new Vector3(0f, focus, 0f);
            stageCamera.transform.position = StageOrigin + new Vector3(0f, focus + 0.15f, -distance);
            stageCamera.transform.LookAt(target);
            modelInstance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        public void Rotate(float degrees)
        {
            yaw = Mathf.Repeat(yaw + degrees, 360f);
            ApplyView();
        }

        public void ZoomBy(float delta)
        {
            zoom = Mathf.Clamp01(zoom + delta);
            ApplyView();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Touchscreen.current != null && CountTouches() >= 2) return;       // two fingers zoom, they do not turn
            Rotate(-eventData.delta.x * DegreesPerPixel);
        }

        public void OnScroll(PointerEventData eventData) => ZoomBy(eventData.scrollDelta.y * 0.0015f);

        private static int CountTouches()
        {
            int n = 0;
            foreach (var touch in Touchscreen.current.touches) if (touch.press.isPressed) n++;
            return n;
        }

        private void Update()
        {
            if (Touchscreen.current == null) return;
            var points = new System.Collections.Generic.List<Vector2>(2);
            foreach (var touch in Touchscreen.current.touches)
            {
                if (touch.press.isPressed) points.Add(touch.position.ReadValue());
                if (points.Count == 2) break;
            }
            if (points.Count < 2) { lastPinch = 0f; return; }
            float distance = Vector2.Distance(points[0], points[1]);
            if (lastPinch > 0f) ZoomBy((distance - lastPinch) / Mathf.Max(1f, Screen.height) * 1.6f);
            lastPinch = distance;
        }

        // ------------------------------------------------------------------ screen

        private void Build(string id, HeroDefinition definition)
        {
            heroId = id;
            BuildStage(definition);

            Image dim = MilitaryPanel.NewImage("Dim", transform, new Color(0.02f, 0.025f, 0.03f, 1f));
            MilitaryPanel.Stretch(dim.rectTransform, 0, 0, 0, 0);

            // The picture keeps the render texture's aspect ratio whatever the screen is (it never stretches the model): a stretched area holds the picture.
            var area = new GameObject("ViewArea", typeof(RectTransform));
            area.transform.SetParent(transform, false);
            var areaRect = (RectTransform)area.transform;
            areaRect.anchorMin = Vector2.zero; areaRect.anchorMax = Vector2.one;
            areaRect.offsetMin = new Vector2(40, 600); areaRect.offsetMax = new Vector2(-40, -150);
            var view = new GameObject("View", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            view.transform.SetParent(area.transform, false);
            var raw = view.GetComponent<RawImage>();
            raw.texture = texture;
            raw.raycastTarget = true;
            var fitter = view.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = (float)TextureWidth / TextureHeight;

            TMP_Text title = MilitaryPanel.NewText(transform, Loc.T(definition.nameKey), 54, UIColors.Gold, TextAlignmentOptions.Center);
            var titleRect = (RectTransform)title.transform;
            titleRect.anchorMin = new Vector2(0f, 1f); titleRect.anchorMax = new Vector2(1f, 1f); titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.offsetMin = new Vector2(40, -140); titleRect.offsetMax = new Vector2(-40, -40);

            TMP_Text hint = MilitaryPanel.NewText(transform, Loc.T("heropreview.hint"), 26, UIColors.TextSecondary, TextAlignmentOptions.Center);
            var hintRect = (RectTransform)hint.transform;
            hintRect.anchorMin = new Vector2(0f, 0f); hintRect.anchorMax = new Vector2(1f, 0f); hintRect.pivot = new Vector2(0.5f, 0f);
            hintRect.offsetMin = new Vector2(40, 540); hintRect.offsetMax = new Vector2(-40, 580);

            Image panel = MilitaryPanel.NewImage("EquipmentPanel", transform, new Color(0.08f, 0.1f, 0.12f, 0.95f));
            var panelRect = panel.rectTransform;
            panelRect.anchorMin = new Vector2(0f, 0f); panelRect.anchorMax = new Vector2(1f, 0f); panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.offsetMin = new Vector2(40, 140); panelRect.offsetMax = new Vector2(-40, 530);
            equipmentText = MilitaryPanel.NewText(panel.transform, BuildEquipmentText(), 28, UIColors.TextPrimary, TextAlignmentOptions.TopLeft);
            MilitaryPanel.Stretch((RectTransform)equipmentText.transform, 24, 16, 24, 16);

            Button close = MilitaryPanel.NewButton(transform, Loc.T("popup.close"), Close, 0, UIColors.Panel);
            var closeRect = (RectTransform)close.transform;
            closeRect.anchorMin = new Vector2(0.2f, 0f); closeRect.anchorMax = new Vector2(0.8f, 0f); closeRect.pivot = new Vector2(0.5f, 0f);
            closeRect.offsetMin = new Vector2(0, 30); closeRect.offsetMax = new Vector2(0, 118);
        }

        /// <summary>Power, stats and the piece worn in each slot (or an empty marker), from the same services the hero screen uses.</summary>
        private string BuildEquipmentText()
        {
            var sb = new StringBuilder();
            HeroStats stats = Game.Heroes.GetStats(heroId);
            sb.Append("<color=#D4AF63>").Append(string.Format(Loc.T("heropreview.power"), NumberFormatter.Compact(Game.Heroes.GetPower(heroId)))).Append("</color>   ")
              .Append(Loc.T("heroes.stat.attack")).Append(' ').Append(stats.attack).Append("  ")
              .Append(Loc.T("heroes.stat.defense")).Append(' ').Append(stats.defense).Append("  ")
              .Append(Loc.T("heroes.stat.health")).Append(' ').Append(NumberFormatter.Compact(stats.health)).Append('\n');
            sb.Append("<b>").Append(Loc.T("heropreview.equipment")).Append("</b>\n");
            if (Game.Equipment == null) return sb.ToString();
            foreach (EquipmentSlot slot in System.Enum.GetValues(typeof(EquipmentSlot)))
            {
                EquipmentInstanceData piece = Game.Equipment.GetEquipped(heroId, slot);
                EquipmentDefinition definition = Game.Equipment.GetDefinition(piece);
                sb.Append("<color=#8C97A3>").Append(Loc.T(EquipmentDefinition.SlotKeyOf(slot))).Append(":</color> ");
                sb.Append(definition != null ? Loc.T(definition.nameKey) + "  " + string.Format(Loc.T("equip.level"), piece.level, Game.Equipment.MaxLevel) : "<color=#8C97A3>" + Loc.T("heropreview.empty") + "</color>");
                sb.Append('\n');
            }
            return sb.ToString().TrimEnd();
        }
    }
}

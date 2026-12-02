using System;
using System.Collections.Generic;
using System.Text;
using Deadzone.Core;
using Deadzone.Visuals;
using Deadzone.World;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Deadzone.UI
{
    /// <summary>
    /// 3D world map (PHASE 09 visual upgrade): a low-poly isometric diorama rendered by an off-screen orthographic camera into a RenderTexture
    /// that a RawImage shows inside the military panel. Terrain, fog of war and sector grid are one mesh + one generated texture, scenery is merged
    /// per material, and everything is placeholder ("_PH") geometry built from primitives. Pan by dragging, zoom with pinch / wheel / buttons,
    /// tap a location to select it. The view only draws; WorldMap/MarchService own all rules. It renders only while visible.
    /// </summary>
    public sealed class WorldMapView : MonoBehaviour, IDragHandler, IScrollHandler, IPointerClickHandler
    {
        public const int TextureWidth = 800;
        public const int TextureHeight = 700;
        public const float ViewHeight = 880f;
        public const float MinZoom = 4.5f, MaxZoom = 17f, StartZoom = 9.5f;
        private const float Pitch = 50f, Yaw = 20f;
        private const float TapRadiusPixels = 70f;                       // in render-texture pixels
        private static readonly Vector3 Origin = new Vector3(8000f, 0f, 8000f);
        private static readonly string[] GemKeys = { "gemFood", "gemGold", "gemSteel", "gemWood", "gemFuel" };

        public event Action<string> NodeTapped;
        public event Action EmptyTapped;
        public float Zoom => zoom;
        /// <summary>Map-cell position the camera is looking at (0..Size); used by the persistent HUD chip.</summary>
        public Vector2 Focus => focus;
        public Vector3 BasePosition => markers != null ? markers.BasePosition : Vector3.zero;
        public IReadOnlyList<MapPick> Picks => markers != null ? (IReadOnlyList<MapPick>)markers.Picks : Array.Empty<MapPick>();

        private bool fullScreen;
        private int texW = TextureWidth, texH = TextureHeight;
        private float MaxZ => fullScreen ? 24f : MaxZoom;
        private float HomeZoom(int radius) => Mathf.Clamp(DefaultZoom(radius) * (fullScreen ? 1.45f : 1f), 6f, MaxZ);
        public RectTransform Root { get; private set; }
        public Camera MapCamera => cam;
        public int VisibleMarkers => markers?.VisibleNodes ?? 0;
        public int DrawnRenderers { get; private set; }
        /// <summary>Nature layer (GFX-005): props placed and merged triangles drawn; 0 when the licensed set is not installed.</summary>
        public int NatureProps { get; private set; }
        /// <summary>DZ-005: real walking zombies shown at the selected horde when zoomed in (0 when off or not installed).</summary>
        public int CrowdWalkers => crowd != null ? crowd.ActiveCount : 0;
        public int CrowdPool => crowd != null ? crowd.PooledCount : 0;
        public string CrowdNodeId => crowdNodeId;
        public const float CrowdZoom = 7f;
        private WorldMapZombieCrowd crowd;
        private string crowdNodeId;
        private Func<WorldNode, bool> lastCleared, lastDepleted;
        private int HordeZombies => markers != null ? markers.HordeZombies : 0;
        public int PrimitiveHordeZombies => HordeZombies;
        public int NatureTriangles { get; private set; }
        public string SelectedId => selectedId;
        /// <summary>Current offset of the first zombie crowd (ambient animation probe; stays constant when motion is reduced).</summary>
        public Vector3 CrowdOffset => zombiesA != null ? zombiesA.localPosition : Vector3.zero;
        /// <summary>Location the route preview points at (null when no preview is shown). The preview is drawing only: it never dispatches or spends.</summary>
        public string RoutePreviewNodeId { get; private set; }
        public int RoutePreviewDots { get; private set; }
        /// <summary>Number of active march lines currently drawn (armies on their way).</summary>
        public int ActiveMarchLines { get; private set; }
        private Transform routeRoot;
        private string routeKey;

        private RectTransform rect;
        private RawImage image;
        private RenderTexture texture;
        private Camera cam;
        private GameObject rig;
        private Transform markerRoot;
        private WorldMapMaterials materials;
        private Texture2D terrainTexture;
        private Texture2D mistTexture;
        private Material mistMaterial;
        private int paintedRadius = -1;
        private string signature;
        private string selectedId;
        private WorldMapMarkers markers;

        private Transform zombiesA, zombiesB, zombiesC, bosses, radar, treesA, treesB, pumpHeads, flames;
        private readonly Dictionary<string, Transform> gems = new Dictionary<string, Transform>();
        private LineRenderer baseRing, selectRing;
        private readonly List<MarchVisual> marchVisuals = new List<MarchVisual>();

        private TMP_Text centerLabel;
        private Vector2 focus = new Vector2(WorldMapTerrain.BaseCenter, WorldMapTerrain.BaseCenter);
        private Vector2 focusTarget;
        private float zoom = StartZoom, zoomTarget = StartZoom;
        private float lastPinch;
        private double utcSmooth;
        private float utcRealtime;
        private long utcLast = -1;

        private sealed class MarchVisual
        {
            public LineRenderer line;
            public Transform dot;
        }

        // ------------------------------------------------------------------ creation

        /// <summary>Creates the viewport under a parent. Returns null (and logs) if the 3D rig cannot be built, so the caller can use the flat grid.</summary>
        public static WorldMapView Create(Transform parent, bool fullScreen = false)
        {
            var root = new GameObject("WorldMapViewport", typeof(RectTransform), typeof(LayoutElement));
            root.transform.SetParent(parent, false);
            var element = root.GetComponent<LayoutElement>();
            element.preferredHeight = ViewHeight;
            element.minHeight = ViewHeight;
            element.flexibleWidth = 1;
            if (fullScreen) Stretch(root.GetComponent<RectTransform>());

            try
            {
                Image background = MilitaryPanel.NewImage("Background", root.transform, UIColors.Background);
                Stretch(background.rectTransform);
                var mapObject = new GameObject("Map", typeof(RectTransform), typeof(RawImage), typeof(WorldMapView));
                mapObject.transform.SetParent(root.transform, false);
                Stretch(mapObject.GetComponent<RectTransform>());
                var view = mapObject.GetComponent<WorldMapView>();
                view.fullScreen = fullScreen;
                if (fullScreen) { view.texW = 720; view.texH = 1280; }
                view.Root = root.GetComponent<RectTransform>();
                view.Initialize();
                return view;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[DEADZONE] World map 3D view unavailable, using the flat grid: " + exception.Message);
                Destroy(root);
                return null;
            }
        }

        private void Initialize()
        {
            rect = GetComponent<RectTransform>();
            image = GetComponent<RawImage>();
            image.raycastTarget = true;
            materials = new WorldMapMaterials();

            texture = new RenderTexture(texW, texH, 24, RenderTextureFormat.ARGB32) { name = "WorldMapView", antiAliasing = 1, filterMode = FilterMode.Bilinear };
            image.texture = texture;

            rig = new GameObject("WorldMapRig");
            rig.transform.position = Origin;
            DontDestroyOnLoad(rig);

            // Terrain top + soil sides + drifting mist.
            terrainTexture = WorldMapTerrain.CreateTexture();
            Spawn("Terrain", rig.transform, WorldMapTerrain.BuildTopMesh(), materials.Terrain(terrainTexture));
            Spawn("Soil", rig.transform, WorldMapTerrain.BuildSideMesh(), materials.Soil());
            mistTexture = BuildMistTexture();
            mistMaterial = materials.Mist(mistTexture);
            if (mistMaterial != null)   // null in a build without the map pack: an opaque mist would cover the whole map
            {
                var mist = Spawn("Mist", rig.transform, BuildQuad(0f, WorldMap.Size), mistMaterial);
                mist.transform.localPosition = new Vector3(0, 1.7f, 0);
                mistMaterial.SetTextureScale("_BaseMap", new Vector2(1.4f, 1.4f));
            }

            routeRoot = new GameObject("RoutePreview").transform;
            routeRoot.SetParent(rig.transform, false);
            markerRoot = new GameObject("Markers").transform;
            markerRoot.SetParent(rig.transform, false);

            baseRing = MakeRing("BaseRing", materials.Line("lineGold", new Color(1f, 0.82f, 0.38f)), 0.95f, 0.07f);
            selectRing = MakeRing("SelectRing", materials.Line("lineSelect", new Color(1f, 1f, 1f)), 0.62f, 0.07f);
            selectRing.gameObject.SetActive(false);

            var cameraObject = new GameObject("WorldMapCamera");
            cameraObject.transform.SetParent(rig.transform, false);
            cam = cameraObject.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = zoom;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 220f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x0C, 0x10, 0x14, 255);
            cam.targetTexture = texture;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.depth = -30f;
            var data = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderShadows = false;
            data.renderPostProcessing = false;
            cam.enabled = isActiveAndEnabled;
            rig.SetActive(isActiveAndEnabled);

            if (!fullScreen) BuildControls();   // the full-screen map gets its buttons from WorldMapScreen
            focusTarget = focus;
            ApplyCamera(true);
        }

        private void BuildControls()
        {
            MakeButton("Zoom+", "+", new Vector2(1, 1), new Vector2(-16, -16), () => ZoomBy(0.78f));
            MakeButton("Zoom-", "-", new Vector2(1, 1), new Vector2(-16, -112), () => ZoomBy(1.28f));
            MakeButton("Center", Loc.T("world.node.playerbase"), new Vector2(0, 0), new Vector2(16, 16), ToggleBaseOverview, 150f);
        }

        private void MakeButton(string name, string label, Vector2 anchor, Vector2 offset, Action onClick, float width = 84f)
        {
            Image bg = MilitaryPanel.NewImage(name, Root, UIColors.WithAlpha(UIColors.Background, 0.82f));
            RectTransform r = bg.rectTransform;
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = anchor;
            r.sizeDelta = new Vector2(width, 84f);
            r.anchoredPosition = offset;
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(() => onClick());
            TMP_Text text = MilitaryPanel.NewText(r, label, 40, UIColors.Gold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            text.raycastTarget = false;
            if (name == "Center") centerLabel = text;
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------------ meshes / helpers

        private static GameObject Spawn(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }

        private static Mesh BuildQuad(float min, float max)
        {
            var mesh = new Mesh { name = "WM_Quad" };
            mesh.vertices = new[] { new Vector3(min, 0, min), new Vector3(min, 0, max), new Vector3(max, 0, max), new Vector3(max, 0, min) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Texture2D BuildMistTexture()
        {
            const int size = 96;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "WM_Mist_PH" };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Tileable cloud noise: sample Perlin on a torus.
                    float u = x / (float)size * Mathf.PI * 2f, v = y / (float)size * Mathf.PI * 2f;
                    float n = Mathf.PerlinNoise(Mathf.Cos(u) * 0.8f + 5f + Mathf.Sin(v) * 0.5f, Mathf.Sin(u) * 0.8f + 9f + Mathf.Cos(v) * 0.5f);
                    float alpha = Mathf.SmoothStep(0.3f, 0.85f, n) * 0.5f;
                    pixels[y * size + x] = new Color(1, 1, 1, alpha);
                }
            t.SetPixels32(pixels);
            t.Apply(false, true);
            return t;
        }

        private LineRenderer MakeRing(string name, Material material, float radius, float width)
        {
            var go = new GameObject(name, typeof(LineRenderer));
            go.transform.SetParent(rig.transform, false);
            var line = go.GetComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.loop = true;
            line.useWorldSpace = false;
            line.widthMultiplier = width;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            const int points = 36;
            line.positionCount = points;
            for (int i = 0; i < points; i++)
            {
                float a = i / (float)points * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius));
            }
            line.alignment = LineAlignment.View;
            return line;
        }

        // ------------------------------------------------------------------ sync with game state

        /// <summary>Redraws what changed: the fog texture (explored radius), the location markers (cleared / depleted) and the selection ring.</summary>
        public void Sync(int exploredRadius, string selectedNodeId, Func<WorldNode, bool> cleared, Func<WorldNode, bool> depleted)
        {
            lastCleared = cleared;
            lastDepleted = depleted;
            if (paintedRadius != exploredRadius)
            {
                bool first = paintedRadius < 0;
                WorldMapTerrain.Paint(terrainTexture, exploredRadius);
                paintedRadius = exploredRadius;
                if (first) { zoomTarget = zoom = HomeZoom(exploredRadius); }
            }

            string newSignature = BuildSignature(exploredRadius, cleared, depleted);
            if (newSignature != signature)
            {
                signature = newSignature;
                RebuildMarkers(exploredRadius, cleared, depleted);
            }
            SetSelected(selectedNodeId);
        }

        private static string BuildSignature(int radius, Func<WorldNode, bool> cleared, Func<WorldNode, bool> depleted)
        {
            var sb = new StringBuilder().Append(radius).Append('|');
            foreach (WorldNode node in WorldMap.Nodes)
            {
                if (!WorldMap.IsVisible(node.x, node.y, radius)) continue;
                if (node.IsFightable && cleared != null && cleared(node)) sb.Append('c').Append(node.id).Append(',');
                else if (node.IsGatherable && depleted != null && depleted(node)) sb.Append('d').Append(node.id).Append(',');
            }
            return sb.ToString();
        }

        private void RebuildMarkers(int radius, Func<WorldNode, bool> cleared, Func<WorldNode, bool> depleted)
        {
            for (int i = markerRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = markerRoot.GetChild(i);
                MeshFilter filter = child.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null) Destroy(filter.sharedMesh);
                Destroy(child.gameObject);
            }
            gems.Clear();
            zombiesA = zombiesB = zombiesC = bosses = radar = treesA = treesB = pumpHeads = flames = null;

            // GFX-005: real rocks/trees from the licensed nature set replace the primitive scenery on the cells they use.
            WorldMapNatureSet natureSet = WorldMapNatureSet.Active;
            List<WorldMapNature.Prop> nature = null;
            if (natureSet != null && natureSet.IsUsable)
                nature = WorldMapNature.Place(radius, natureSet.TreeCap, natureSet.maxRocks,
                                              WorldMapNature.DensityFor(GraphicsSettingsService.Current), natureSet.RockVariants);
            markers = WorldMapMarkers.Build(radius, cleared, depleted, nature != null ? WorldMapNature.Cells(nature) : null, crowdNodeId);
            HordeMigrationColumn.Create(markerRoot, radius); // roadmap #8: ambient migrating horde (visual only)
            int renderers = 3;
            NatureProps = nature != null ? nature.Count : 0;
            NatureTriangles = 0;
            if (nature != null)
            {
                bool mountains = natureSet.mountains && GraphicsSettingsService.Current != GraphicsQuality.Low;
                foreach (WorldMapNatureLayer.Part part in WorldMapNatureLayer.Build(natureSet, nature, mountains))
                {
                    Spawn(part.name, markerRoot, part.mesh, part.material);
                    NatureTriangles += part.triangles;
                    renderers++;
                }
            }

            foreach (string key in markers.Statics.Keys)
            {
                Mesh mesh = markers.Statics.Build(key);
                if (mesh != null) { Spawn("Static_" + key, markerRoot, mesh, materials.Get(key)); renderers++; }
            }
            zombiesA = BuildGroup("ZombiesA", markers.ZombiesA, ref renderers);
            zombiesB = BuildGroup("ZombiesB", markers.ZombiesB, ref renderers);
            zombiesC = BuildGroup("ZombiesC", markers.ZombiesC, ref renderers);
            treesA = BuildGroup("TreesA", markers.TreesA, ref renderers);
            treesB = BuildGroup("TreesB", markers.TreesB, ref renderers);
            pumpHeads = BuildGroup("PumpHeads", markers.PumpHeads, ref renderers);
            flames = BuildGroup("Flames", markers.Flames, ref renderers);
            bosses = BuildGroup("Bosses", markers.Bosses, ref renderers);
            foreach (string key in markers.Gems.Keys)
            {
                Mesh mesh = markers.Gems.Build(key);
                if (mesh == null) continue;
                gems[key] = Spawn("Gems_" + key, markerRoot, mesh, materials.Get(key)).transform;
                renderers++;
            }
            if (markers.Radar.PartCount > 0)
            {
                var pivot = new GameObject("Radar").transform;
                pivot.SetParent(markerRoot, false);
                pivot.localPosition = markers.BasePosition + WorldMapMarkers.RadarOffset;
                foreach (string key in markers.Radar.Keys)
                {
                    Mesh mesh = markers.Radar.Build(key);
                    if (mesh != null) { Spawn("Radar_" + key, pivot, mesh, materials.Get(key)); renderers++; }
                }
                radar = pivot;
            }

            baseRing.transform.localPosition = markers.BasePosition + new Vector3(0, 0.07f, 0);
            DrawnRenderers = renderers;
        }

        private Transform BuildGroup(string name, WorldMapShapes.PartSet set, ref int renderers)
        {
            if (set.PartCount == 0) return null;
            var group = new GameObject(name).transform;
            group.SetParent(markerRoot, false);
            foreach (string key in set.Keys)
            {
                Mesh mesh = set.Build(key);
                if (mesh != null) { Spawn(name + "_" + key, group, mesh, materials.Get(key)); renderers++; }
            }
            return group;
        }

        private void SetSelected(string nodeId)
        {
            selectedId = nodeId;
            WorldNode node = WorldMap.Get(nodeId);
            bool show = node != null && markers != null && markers.Picks.Exists(p => p.nodeId == nodeId);
            selectRing.gameObject.SetActive(show);
            if (show) selectRing.transform.localPosition = new Vector3(node.x + 0.5f, WorldMapTerrain.CellHeight(node.x, node.y) + 0.08f, node.y + 0.5f);
            UpdateRoutePreview(show ? node : null);
        }

        /// <summary>
        /// Dotted route from the base to the selected location, shown BEFORE an army is sent. It is hidden when nothing is selected and when an
        /// army is already marching there (the active march line takes over). Read-only: it calls no service that changes state.
        /// </summary>
        private void UpdateRoutePreview(WorldNode node)
        {
            bool visible = node != null && markers != null && markers.BasePosition != Vector3.zero
                && !(Game.IsInitialized && Game.Marches.IsTargeted(node.id));
            string key = visible ? node.id + "@" + markers.BasePosition : null;
            if (key == routeKey) return;
            routeKey = key;
            for (int i = routeRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = routeRoot.GetChild(i);
                MeshFilter filter = child.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null) Destroy(filter.sharedMesh);
                Destroy(child.gameObject);
            }
            RoutePreviewNodeId = null;
            RoutePreviewDots = 0;
            if (!visible) return;

            Vector3 to = new Vector3(node.x + 0.5f, WorldMapTerrain.CellHeight(node.x, node.y), node.y + 0.5f);
            List<Vector3> points = RoutePoints(markers.BasePosition, to);
            if (points.Count == 0) return;
            var dots = new WorldMapShapes.PartSet();
            for (int i = 0; i < points.Count; i++)
            {
                float growth = points.Count > 1 ? i / (float)(points.Count - 1) : 1f;   // dots grow toward the target: a direction cue
                float size = Mathf.Lerp(0.24f, 0.42f, growth);
                dots.Add("routePreview", WorldMapShapes.Diamond, points[i], new Vector3(size, size * 1.2f, size), i * 40f);
            }
            Mesh mesh = dots.Build("routePreview");
            if (mesh == null) return;
            Spawn("RouteDots", routeRoot, mesh, materials.Get("routePreview"));
            RoutePreviewNodeId = node.id;
            RoutePreviewDots = points.Count;
        }

        /// <summary>
        /// Points of the dotted route between two map positions (map space, y = terrain height). The route keeps a gap around the base and the
        /// target so the dots do not cover the models. Pure geometry, no scene needed.
        /// </summary>
        public static List<Vector3> RoutePoints(Vector3 from, Vector3 to, float spacing = 0.55f, float startGap = 0.9f, float endGap = 0.75f)
        {
            var points = new List<Vector3>();
            Vector2 a = new Vector2(from.x, from.z), b = new Vector2(to.x, to.z);
            float length = Vector2.Distance(a, b);
            float usable = length - startGap - endGap;
            if (usable < 0f || spacing <= 0.01f) return points;
            Vector2 direction = (b - a) / length;
            int count = Mathf.FloorToInt(usable / spacing) + 1;
            for (int i = 0; i < count; i++)
            {
                Vector2 p = a + direction * (startGap + i * spacing);
                points.Add(new Vector3(p.x, WorldMapTerrain.HeightAt(p.x, p.y) + 0.2f, p.y));
            }
            return points;
        }

        // ------------------------------------------------------------------ camera

        public void RefreshLabels()
        {
            if (centerLabel != null) centerLabel.text = Loc.T("world.node.playerbase");
        }

        /// <summary>Moves the camera to a location. closeUp also zooms in so the animated model fills the view.</summary>
        public void FocusOn(string nodeId, bool closeUp = false)
        {
            WorldNode node = WorldMap.Get(nodeId);
            if (node == null) return;
            focusTarget = new Vector2(node.x + 0.5f, node.y + 0.5f);
            if (closeUp) zoomTarget = CloseUpZoom;
        }

        public const float CloseUpZoom = 5.2f;

        /// <summary>The "Üs" button: first press flies back to the base, a second press (already there) pulls out to show the whole map.</summary>
        public void ToggleBaseOverview()
        {
            var baseCenter = new Vector2(WorldMapTerrain.BaseCenter, WorldMapTerrain.BaseCenter);
            float home = HomeZoom(paintedRadius < 0 ? WorldMap.StartRadius : paintedRadius);
            bool atBase = Vector2.Distance(focusTarget, baseCenter) < 0.6f && Mathf.Abs(zoomTarget - home) < 0.8f;
            if (atBase) { zoomTarget = MaxZ; return; }
            CenterOnBase();
        }

        /// <summary>Zoom that frames the explored area (a small start area is shown large, the full map fits at the maximum).</summary>
        public static float DefaultZoom(int exploredRadius) => Mathf.Clamp(exploredRadius * 0.9f + 2.2f, 6f, MaxZoom);

        public void CenterOnBase()
        {
            focusTarget = new Vector2(WorldMapTerrain.BaseCenter, WorldMapTerrain.BaseCenter);
            zoomTarget = HomeZoom(paintedRadius < 0 ? WorldMap.StartRadius : paintedRadius);
        }

        public void ZoomBy(float factor) => zoomTarget = Mathf.Clamp(zoomTarget * factor, MinZoom, MaxZ);

        private void ApplyCamera(bool snap)
        {
            float t = snap ? 1f : 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            focus = Vector2.Lerp(focus, focusTarget, t);
            zoom = Mathf.Lerp(zoom, zoomTarget, t);
            focus.x = Mathf.Clamp(focus.x, 3f, WorldMap.Size - 3f);
            focus.y = Mathf.Clamp(focus.y, 3f, WorldMap.Size - 3f);
            cam.orthographicSize = zoom;
            Quaternion rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 target = rig.transform.position + new Vector3(focus.x, 0.2f, focus.y);
            cam.transform.rotation = rotation;
            cam.transform.position = target - rotation * Vector3.forward * 90f;
        }

        // ------------------------------------------------------------------ input

        public void OnDrag(PointerEventData eventData)
        {
            if (Time.unscaledTime - lastPinch < 0.25f) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, null, out Vector2 now)) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position - eventData.delta, null, out Vector2 before);
            Vector2 d = now - before;
            float dx = d.x / rect.rect.width * texW, dy = d.y / rect.rect.height * texH;
            float unitsPerPixel = 2f * zoom / texH;
            Vector3 forward = cam.transform.forward; forward.y = 0f; forward.Normalize();
            Vector3 move = (cam.transform.right * dx + forward * (dy / Mathf.Sin(Pitch * Mathf.Deg2Rad))) * unitsPerPixel;
            focusTarget -= new Vector2(move.x, move.z);
            focusTarget.x = Mathf.Clamp(focusTarget.x, 3f, WorldMap.Size - 3f);
            focusTarget.y = Mathf.Clamp(focusTarget.y, 3f, WorldMap.Size - 3f);
            focus = focusTarget; // dragging follows the finger directly
        }

        public void OnScroll(PointerEventData eventData) => ZoomBy(eventData.scrollDelta.y > 0 ? 0.88f : 1.14f);

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, null, out Vector2 local)) return;
            var viewport = new Vector2((local.x - rect.rect.xMin) / rect.rect.width, (local.y - rect.rect.yMin) / rect.rect.height);
            if (TryPick(viewport, out string id)) NodeTapped?.Invoke(id);
            else EmptyTapped?.Invoke();
        }

        /// <summary>Finds the revealed location nearest to a viewport point (0..1) within a finger-sized radius.</summary>
        public bool TryPick(Vector2 viewport, out string nodeId)
        {
            nodeId = null;
            if (markers == null) return false;
            float best = TapRadiusPixels * TapRadiusPixels;
            foreach (MapPick pick in markers.Picks)
            {
                Vector3 vp = cam.WorldToViewportPoint(rig.transform.position + pick.position);
                if (vp.z <= 0f) continue;
                float dx = (vp.x - viewport.x) * texW, dy = (vp.y - viewport.y) * texH;
                float d = dx * dx + dy * dy;
                if (d < best) { best = d; nodeId = pick.nodeId; }
            }
            return nodeId != null;
        }

        /// <summary>Viewport position (0..1) of a point given in map space (used to pin level badges onto the 3D map).</summary>
        public bool Project(Vector3 mapPosition, out Vector2 viewport)
        {
            viewport = default;
            if (cam == null) return false;
            Vector3 vp = cam.WorldToViewportPoint(rig.transform.position + mapPosition);
            viewport = new Vector2(vp.x, vp.y);
            return vp.z > 0f;
        }

        /// <summary>Viewport position (0..1) of a node marker for the current camera (used by tests and focus logic).</summary>
        public bool TryGetViewportPoint(string nodeId, out Vector2 viewport)
        {
            viewport = default;
            if (markers == null) return false;
            foreach (MapPick pick in markers.Picks)
            {
                if (pick.nodeId != nodeId) continue;
                Vector3 vp = cam.WorldToViewportPoint(rig.transform.position + pick.position);
                viewport = new Vector2(vp.x, vp.y);
                return vp.z > 0f;
            }
            return false;
        }

        private void PinchUpdate()
        {
            Touchscreen screen = Touchscreen.current;
            if (screen == null) return;
            var points = new List<Vector2>(2);
            foreach (var touch in screen.touches)
                if (touch.isInProgress && RectTransformUtility.RectangleContainsScreenPoint(rect, touch.position.ReadValue(), null)) points.Add(touch.position.ReadValue());
            if (points.Count < 2) { lastPinchDistance = 0f; return; }
            float distance = Vector2.Distance(points[0], points[1]);
            if (lastPinchDistance > 0f && distance > 1f) ZoomBy(lastPinchDistance / distance);
            lastPinchDistance = distance;
            lastPinch = Time.unscaledTime;
        }

        private float lastPinchDistance;

        // ------------------------------------------------------------------ lifecycle / animation

        private void OnEnable()
        {
            if (cam != null) cam.enabled = true;
            if (rig != null) rig.SetActive(true);
        }

        private void OnDisable()
        {
            if (cam != null) cam.enabled = false;
            if (rig != null) rig.SetActive(false);
        }

        private void Update()
        {
            if (cam == null) return;
            PinchUpdate();
            ApplyCamera(false);
            float t = AccessibilitySettings.AmbientTime;      // frozen when the player reduced motion (02.5.6)
            UpdateCrowd(t);

            // Zombie crowds shamble: three thirds of every horde drift on small loops and hop at different rhythms.
            if (zombiesA != null) zombiesA.localPosition = new Vector3(Mathf.Sin(t * 1.7f) * 0.05f, Mathf.Abs(Mathf.Sin(t * 3.1f)) * 0.06f, Mathf.Cos(t * 1.3f) * 0.05f);
            if (zombiesB != null) zombiesB.localPosition = new Vector3(Mathf.Sin(t * 1.5f + 2f) * 0.05f, Mathf.Abs(Mathf.Sin(t * 2.7f + 1.7f)) * 0.06f, Mathf.Cos(t * 1.1f + 1f) * 0.05f);
            if (zombiesC != null) zombiesC.localPosition = new Vector3(Mathf.Cos(t * 1.9f + 4f) * 0.05f, Mathf.Abs(Mathf.Sin(t * 3.4f + 3f)) * 0.06f, Mathf.Sin(t * 1.2f + 2f) * 0.05f);
            if (bosses != null) bosses.localPosition = new Vector3(0, Mathf.Sin(t * 2f) * 0.04f, 0);
            // Forests sway in the wind, pumpjacks nod, flare flames flicker.
            if (treesA != null) treesA.localPosition = new Vector3(Mathf.Sin(t * 1.3f) * 0.03f, 0, Mathf.Cos(t * 1.1f) * 0.018f);
            if (treesB != null) treesB.localPosition = new Vector3(Mathf.Sin(t * 1.3f + 1.7f) * 0.03f, 0, Mathf.Cos(t * 1.1f + 1.2f) * 0.018f);
            if (pumpHeads != null) pumpHeads.localPosition = new Vector3(0, Mathf.Sin(t * 2.4f) * 0.075f, 0);
            if (flames != null) flames.localPosition = new Vector3(Mathf.Sin(t * 13f) * 0.006f, Mathf.Sin(t * 9f) * 0.03f, 0);
            materials.SetGlow("flame", 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 11f) * Mathf.Sin(t * 5.3f + 1f)) + 0.2f);
            materials.SetGlow("zombieEye", 0.7f + 0.3f * Mathf.Sin(t * 4.5f));
            if (radar != null) radar.localRotation = Quaternion.Euler(0, t * 70f, 0);
            foreach (KeyValuePair<string, Transform> gem in gems)
                if (gem.Value != null) gem.Value.localPosition = new Vector3(0, 0.05f + Mathf.Sin(t * 2.2f + gem.Key.Length) * 0.05f, 0);
            materials.SetGlow("bossGlow", 0.55f + 0.45f * Mathf.Sin(t * 4f));
            if (RoutePreviewDots > 0) materials.SetGlow("routePreview", 0.55f + 0.45f * Mathf.Sin(t * 5f));
            materials.SetGlow("labDome", 0.7f + 0.3f * Mathf.Sin(t * 1.6f));
            materials.SetGlow("beacon", 0.65f + 0.35f * Mathf.Sin(t * 2.4f + 1f));
            foreach (string key in GemKeys) materials.SetGlow(key, 0.75f + 0.25f * Mathf.Sin(t * 3f));

            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3f);
            if (baseRing != null) baseRing.widthMultiplier = 0.05f + 0.05f * pulse;
            if (selectRing != null && selectRing.gameObject.activeSelf) selectRing.widthMultiplier = 0.05f + 0.07f * (0.5f + 0.5f * Mathf.Sin(t * 6f));
            if (mistMaterial != null) mistMaterial.SetTextureOffset("_BaseMap", new Vector2(t * 0.012f, t * 0.006f));

            UpdateMarches();
        }

        private void UpdateMarches()
        {
            int shown = 0;
            if (Game.IsInitialized && markers != null)
            {
                long utc = Game.Clock.UtcNowSeconds;
                if (utc != utcLast) { utcLast = utc; utcSmooth = utc; utcRealtime = Time.unscaledTime; }
                double now = utcSmooth + (Time.unscaledTime - utcRealtime);
                foreach (MarchData march in Game.Marches.Marches)
                {
                    WorldNode node = WorldMap.Get(march.nodeId);
                    if (node == null || !WorldMap.IsVisible(node.x, node.y, Game.Marches.ExploredRadius)) continue;
                    float progress = MarchProgress(march, now);

                    MarchVisual visual = GetMarchVisual(shown++);
                    Vector3 from = markers.BasePosition + new Vector3(0, 0.2f, 0);
                    Vector3 to = new Vector3(node.x + 0.5f, WorldMapTerrain.CellHeight(node.x, node.y) + 0.2f, node.y + 0.5f);
                    visual.line.gameObject.SetActive(true);
                    visual.line.SetPosition(0, from);
                    visual.line.SetPosition(1, to);
                    visual.dot.gameObject.SetActive(true);
                    visual.dot.localPosition = Vector3.Lerp(from, to, progress) + new Vector3(0, 0.08f, 0);
                    visual.dot.localRotation = Quaternion.Euler(0, Time.unscaledTime * 120f, 0);
                }
            }
            ActiveMarchLines = shown;
            for (int i = shown; i < marchVisuals.Count; i++)
            {
                marchVisuals[i].line.gameObject.SetActive(false);
                marchVisuals[i].dot.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Position of an army on its route: 0 = base, 1 = the location. Outbound and returning armies move, working armies stand at the
        /// location, and a recalled army (it never reached the location) walks back from the point where it turned around.
        /// </summary>
        public static float MarchProgress(MarchData march, double now)
        {
            double travel = Math.Max(1, march.arriveUtc - march.startUtc);
            switch (march.phase)
            {
                case MarchPhase.Outbound:
                    return Mathf.Clamp01((float)((now - march.startUtc) / travel));
                case MarchPhase.Working:
                    return 1f;
                default:
                    if (march.gatherAmount == 0 && !march.fought)
                    {
                        // MarchService.Recall: returnUtc = turn + (turn - startUtc), so the turning time can be recovered from the saved data.
                        double turn = (march.returnUtc + march.startUtc) * 0.5;
                        float turned = Mathf.Clamp01((float)((turn - march.startUtc) / travel));
                        return turned * Mathf.Clamp01((float)((march.returnUtc - now) / Math.Max(1, march.returnUtc - turn)));
                    }
                    return Mathf.Clamp01((float)((march.returnUtc - now) / Math.Max(1, march.returnUtc - march.workEndUtc)));
            }
        }

        private MarchVisual GetMarchVisual(int index)
        {
            while (marchVisuals.Count <= index)
            {
                var lineObject = new GameObject("MarchLine", typeof(LineRenderer));
                lineObject.transform.SetParent(rig.transform, false);
                var line = lineObject.GetComponent<LineRenderer>();
                line.sharedMaterial = materials.Line("lineMarch", new Color(0.95f, 0.69f, 0.2f));
                line.useWorldSpace = false;
                line.positionCount = 2;
                line.widthMultiplier = 0.06f;
                line.alignment = LineAlignment.View;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                GameObject dot = Spawn("MarchDot", rig.transform, WorldMapShapes.Diamond, materials.Get("marchDot"));
                dot.transform.localScale = new Vector3(0.3f, 0.34f, 0.3f);
                marchVisuals.Add(new MarchVisual { line = line, dot = dot.transform });
            }
            return marchVisuals[index];
        }

        /// <summary>
        /// DZ-005: when the selected location is an uncleared horde and the map is zoomed in, its primitive zombies are swapped for pooled,
        /// animated real walkers (cap by graphics profile). Zooming out or deselecting swaps back. Visual only.
        /// </summary>
        private void UpdateCrowd(float time)
        {
            string wanted = null;
            WorldMapZombieSet set = WorldMapZombieSet.Active;
            if (set != null && set.walker != null && selectedId != null && zoom <= CrowdZoom && paintedRadius >= 0)
            {
                WorldNode node = WorldMap.Get(selectedId);
                if (node != null && node.kind == WorldNodeKind.ZombieHorde && !(lastCleared != null && lastCleared(node))
                    && WorldMap.IsVisible(node.x, node.y, paintedRadius))
                    wanted = node.id;
            }
            if (wanted != crowdNodeId)
            {
                crowdNodeId = wanted;
                if (wanted != null && crowd == null) crowd = new WorldMapZombieCrowd(rig.transform, set);
                RebuildMarkers(paintedRadius, lastCleared, lastDepleted);
                SetSelected(selectedId);
                if (wanted == null) crowd?.Hide();
                else
                {
                    WorldNode node = WorldMap.Get(wanted);
                    int count = Mathf.Min(WorldMapMarkers.CrowdSize(node), WorldMapZombieCrowd.CapFor(GraphicsSettingsService.Current));
                    var center = new Vector3(node.x + 0.5f, WorldMapTerrain.CellHeight(node.x, node.y), node.y + 0.5f);
                    crowd.Show(node.id, center, count, node.x * 31 + node.y);
                }
            }
            if (crowd != null && crowd.ActiveCount > 0) crowd.Tick(time, AccessibilitySettings.ReduceMotion, WorldMapTerrain.HeightAt);
        }

        private void OnDestroy()
        {
            crowd?.Dispose();
            if (rig != null) Destroy(rig);
            if (texture != null) texture.Release();
            if (terrainTexture != null) Destroy(terrainTexture);
            if (mistTexture != null) Destroy(mistTexture);
            materials?.Dispose();
        }
    }
}

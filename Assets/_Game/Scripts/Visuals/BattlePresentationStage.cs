using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.Visuals
{
    /// <summary>
    /// DZ-023 / 04.4.3 battle presentation slice: licensed walkers on a simple enemy line, isolated from Base and the world map.
    /// Simulation and rewards stay in CombatEngine — this is visuals only.
    /// </summary>
    public static class BattlePresentationStage
    {
        public const string RootName = "BattlePresentationStage";
        public const float WalkerHeightUnits = 1.75f;
        public const int SceneryPieces = 18;
        private static readonly Vector3 StageOrigin = new Vector3(-5500f, 0f, -7000f);

        private static Material groundMaterial, sceneryDark, sceneryWall, sceneryGlow;

        public const int WalkersPerRow = 4;
        public const float RowDepth = 1.2f;

        /// <summary>Enemy line in rows of four (portrait frame), each row centred on x = 0, rows step away from the camera.</summary>
        public static IReadOnlyList<Vector3> LineSlots(int count, float spacing = 1.1f)
        {
            var slots = new List<Vector3>(count);
            for (int i = 0; i < count; i++)
            {
                int row = i / WalkersPerRow;
                int inRow = Mathf.Min(WalkersPerRow, count - row * WalkersPerRow);
                int col = i % WalkersPerRow;
                float x = (col - (inRow - 1) * 0.5f) * spacing;
                slots.Add(new Vector3(x, 0f, 2.5f + row * RowDepth));
            }
            return slots;
        }

        public static GameObject Build(int walkerCount, out Camera camera, out WorldMapZombieCrowd crowd)
        {
            var root = new GameObject(RootName);
            root.transform.position = StageOrigin;

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(root.transform, false);
            ground.transform.localScale = new Vector3(6f, 1f, 6f);
            var groundRenderer = ground.GetComponent<Renderer>();
            groundRenderer.sharedMaterial = Material(ref groundMaterial, "BattleGround_PH", new Color(0.14f, 0.15f, 0.13f));
            Kill(ground.GetComponent<Collider>());
            BuildScenery(root.transform);

            Light key = new GameObject("KeyLight").AddComponent<Light>();
            key.transform.SetParent(root.transform, false);
            key.type = LightType.Directional;
            key.color = new Color(0.8f, 0.85f, 0.9f);
            key.intensity = 1.05f;
            key.transform.rotation = Quaternion.Euler(42f, -28f, 0f);

            WorldMapZombieSet set = WorldMapZombieSet.Active;
            crowd = new WorldMapZombieCrowd(root.transform, set, WalkerHeightUnits);
            int cap = 0;
            if (crowd.IsUsable)
            {
                cap = Mathf.Min(walkerCount, WorldMapZombieCrowd.CapFor(GraphicsSettingsService.Current));
                crowd.Show("battle", Vector3.zero, cap, 90210, LineSlots(cap));
            }
            BattleVfxPresenter.Attach(root.transform, Mathf.Max(1, cap), crowd); // VFX-001 + ANIM-001 triggers on the enemy line

            camera = new GameObject("BattleCamera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.fieldOfView = 40f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.05f, 0.06f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 120f;
            camera.depth = 10f;   // above the scene's placeholder camera
            // Local to the stage root: the stage sits far from the world origin (isolated from Base / world map).
            // Slightly farther and higher than the first slice so the ruined street is visible around the line.
            camera.transform.localPosition = new Vector3(0f, 2.6f, -9.5f);
            camera.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
            return root;
        }

        /// <summary>
        /// FINAL.04/05: a ruined street behind the enemy line — dark skyline blocks, a few lit windows,
        /// rubble, barricades and a red beacon. Visual only, no colliders, shadows off, deterministic layout.
        /// </summary>
        private static void BuildScenery(Transform root)
        {
            Material dark = Material(ref sceneryDark, "BattleSceneryDark_PH", new Color(0.045f, 0.05f, 0.065f));
            Material wall = Material(ref sceneryWall, "BattleSceneryWall_PH", new Color(0.08f, 0.085f, 0.09f));
            Material glow = Material(ref sceneryGlow, "BattleSceneryGlow_PH", new Color(1f, 0.62f, 0.25f));
            if (dark == null) return;
            if (glow != null)
            {
                glow.EnableKeyword("_EMISSION");
                glow.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.18f) * 1.6f);
                glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }

            var blocks = new (float x, float z, float w, float h, float d)[]
            {
                (-12f, 26f, 4f, 7f, 2.5f),
                (-7f, 23f, 2.8f, 4.5f, 2.2f),
                (-3f, 27f, 4.2f, 9f, 2.8f),
                (2f, 24f, 3.4f, 5.8f, 2.4f),
                (7f, 26.5f, 3f, 7.5f, 2.4f),
                (12f, 23.5f, 4.6f, 5f, 2.6f)
            };
            int index = 0;
            foreach (var block in blocks)
            {
                Material material = index % 2 == 0 ? wall : dark;
                Piece(root, "Scenery_Block_" + index, new Vector3(block.x, block.h * 0.5f, block.z),
                    new Vector3(block.w, block.h, block.d), material);
                index++;
            }

            // Lit windows on the two central towers, facing the camera.
            Piece(root, "Scenery_Window_1", new Vector3(-4.2f, 4.8f, 25.55f), new Vector3(1.1f, 0.22f, 0.06f), glow);
            Piece(root, "Scenery_Window_2", new Vector3(-1.8f, 6.2f, 25.55f), new Vector3(1.1f, 0.22f, 0.06f), glow);
            Piece(root, "Scenery_Window_3", new Vector3(6.2f, 5.2f, 25.25f), new Vector3(0.8f, 0.18f, 0.06f), glow);
            Piece(root, "Scenery_Window_4", new Vector3(7.6f, 6.4f, 25.25f), new Vector3(0.8f, 0.18f, 0.06f), glow);

            var rubble = new (float x, float z, float s)[]
            {
                (-3.2f, 7.6f, 0.5f), (-2.5f, 8.2f, 0.35f), (2.9f, 7.4f, 0.6f), (3.8f, 8.3f, 0.4f), (0.4f, 8.8f, 0.3f)
            };
            index = 0;
            foreach (var piece in rubble)
            {
                GameObject go = Piece(root, "Scenery_Rubble_" + index, new Vector3(piece.x, piece.s * 0.5f, piece.z),
                    new Vector3(piece.s, piece.s * 0.7f, piece.s), wall);
                go.transform.localRotation = Quaternion.Euler(0f, index * 17f, 0f);
                index++;
            }

            GameObject barricadeA = Piece(root, "Scenery_Barricade_1", new Vector3(-4.2f, 0.25f, 5.2f), new Vector3(2.2f, 0.5f, 0.25f), dark);
            barricadeA.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
            GameObject barricadeB = Piece(root, "Scenery_Barricade_2", new Vector3(4.2f, 0.22f, 5.4f), new Vector3(2f, 0.45f, 0.25f), dark);
            barricadeB.transform.localRotation = Quaternion.Euler(0f, -9f, 0f);

            Piece(root, "Scenery_Beacon", new Vector3(-3f, 9.2f, 27f), new Vector3(0.22f, 0.22f, 0.22f), glow);
            AddDressingProps(root);
        }

        /// <summary>Reuse the original Blender base props (sandbags, barrels) on the battle street.</summary>
        private static void AddDressingProps(Transform root)
        {
            GameObject source = BasePropsArt.LoadModel();
            if (source == null) return;
            GameObject donor = Object.Instantiate(source);
            Material material = BasePropsArt.Material();
            BasePropsArt.Clone(root, BasePropsArt.FindPart(donor.transform, "Sandbags"), "Scenery_Prop_Sandbags",
                new Vector3(2.4f, 0f, 6.8f), 18f, 1.2f, material);
            BasePropsArt.Clone(root, BasePropsArt.FindPart(donor.transform, "Barrel"), "Scenery_Prop_Barrel_A",
                new Vector3(-3.6f, 0f, 7f), 0f, 1.2f, material);
            BasePropsArt.Clone(root, BasePropsArt.FindPart(donor.transform, "Barrel"), "Scenery_Prop_Barrel_B",
                new Vector3(4.8f, 0f, 7.4f), 0f, 1.1f, material);
            // Foreground dressing frames the line instead of leaving the lower frame empty.
            BasePropsArt.Clone(root, BasePropsArt.FindPart(donor.transform, "Barrel"), "Scenery_Prop_Foreground_Barrel",
                new Vector3(-2.1f, 0f, 1.6f), 0f, 0.95f, material);
            BasePropsArt.Clone(root, BasePropsArt.FindPart(donor.transform, "Sandbags"), "Scenery_Prop_Foreground_Sandbags",
                new Vector3(2.15f, 0f, 1.35f), -18f, 0.95f, material);
            BasePropsArt.Kill(donor);
        }

        private static Material Material(ref Material slot, string name, Color color)
        {
            if (slot != null) return slot;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            slot = new Material(shader) { name = name, color = color };
            return slot;
        }

        private static GameObject Piece(Transform root, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            if (material != null) renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Kill(go.GetComponent<Collider>());
            return go;
        }

        private static void Kill(Object target)
        {
            if (target == null) return;
            if (Application.isPlaying) Object.Destroy(target);
            else Object.DestroyImmediate(target);
        }
    }
}
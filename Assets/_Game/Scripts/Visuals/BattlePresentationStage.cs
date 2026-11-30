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
        private static readonly Vector3 StageOrigin = new Vector3(-5500f, 0f, -7000f);

        public static IReadOnlyList<Vector3> LineSlots(int count, float spacing = 1.25f)
        {
            var slots = new List<Vector3>(count);
            float start = -(count - 1) * spacing * 0.5f;
            for (int i = 0; i < count; i++) slots.Add(new Vector3(start + i * spacing, 0f, 2.5f));
            return slots;
        }

        public static GameObject Build(int walkerCount, out Camera camera, out WorldMapZombieCrowd crowd)
        {
            var root = new GameObject(RootName);
            root.transform.position = StageOrigin;

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(root.transform, false);
            ground.transform.localScale = new Vector3(2.5f, 1f, 2f);
            var groundRenderer = ground.GetComponent<Renderer>();
            groundRenderer.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            groundRenderer.sharedMaterial.color = new Color(0.14f, 0.15f, 0.13f);
            Object.Destroy(ground.GetComponent<Collider>());

            Light key = new GameObject("KeyLight").AddComponent<Light>();
            key.transform.SetParent(root.transform, false);
            key.type = LightType.Directional;
            key.color = new Color(0.8f, 0.85f, 0.9f);
            key.intensity = 1.05f;
            key.transform.rotation = Quaternion.Euler(42f, -28f, 0f);

            WorldMapZombieSet set = WorldMapZombieSet.Active;
            crowd = new WorldMapZombieCrowd(root.transform, set, WalkerHeightUnits);
            if (crowd.IsUsable)
            {
                int cap = Mathf.Min(walkerCount, WorldMapZombieCrowd.CapFor(GraphicsSettingsService.Current));
                crowd.Show("battle", Vector3.zero, cap, 90210, LineSlots(cap));
            }

            camera = new GameObject("BattleCamera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.fieldOfView = 38f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.05f, 0.06f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 120f;
            camera.transform.position = new Vector3(0f, 1.35f, -6.5f);
            camera.transform.rotation = Quaternion.Euler(8f, 0f, 0f);
            return root;
        }
    }
}
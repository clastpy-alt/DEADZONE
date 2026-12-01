using Deadzone.Core;
using Deadzone.World;
using UnityEngine;

namespace Deadzone.Visuals
{
    /// <summary>
    /// Roadmap #8: a small horde column that keeps moving between two explored horde nodes, so the map
    /// feels alive. Visual only: no picks, colliders, saves or battle values. Reduced motion parks it.
    /// </summary>
    public sealed class HordeMigrationColumn : MonoBehaviour
    {
        private const int Walkers = 3;
        private const float LegSeconds = 22f;

        private Transform[] walkers;
        private Vector3 from, to;
        private float startedAt;

        public static HordeMigrationColumn Create(Transform mapRoot, int exploredRadius)
        {
            var hordes = new System.Collections.Generic.List<WorldNode>();
            foreach (WorldNode node in WorldMap.Nodes)
            {
                if (node.kind != WorldNodeKind.ZombieHorde) continue;
                if (!WorldMap.IsVisible(node.x, node.y, exploredRadius)) continue;
                hordes.Add(node);
            }
            if (hordes.Count < 2) return null;

            var go = new GameObject("HordeMigration");
            go.transform.SetParent(mapRoot, false);
            var column = go.AddComponent<HordeMigrationColumn>();
            column.from = Cell(hordes[0]);
            column.to = Cell(hordes[1]);
            column.startedAt = Time.time;
            column.walkers = new Transform[Walkers];
            for (int i = 0; i < Walkers; i++)
            {
                var walker = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                walker.name = "MigratingWalker" + i + "_PH";
                Object.Destroy(walker.GetComponent<Collider>());
                walker.transform.SetParent(go.transform, false);
                walker.transform.localScale = new Vector3(0.22f, 0.35f, 0.22f);
                var renderer = walker.GetComponent<Renderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {
                    color = new Color(0.22f, 0.26f, 0.18f)
                };
                column.walkers[i] = walker.transform;
            }
            return column;
        }

        private static Vector3 Cell(WorldNode node)
            => new Vector3(node.x + 0.5f, WorldMapTerrain.CellHeight(node.x, node.y), node.y + 0.5f);

        private void Update()
        {
            if (walkers == null) return;
            float t = AccessibilitySettings.ReduceMotion ? 0.5f : Mathf.Repeat((Time.time - startedAt) / LegSeconds, 2f);
            bool returning = t > 1f;
            float leg = returning ? 2f - t : t;
            Vector3 a = returning ? to : from;
            Vector3 b = returning ? from : to;
            Vector3 position = Vector3.Lerp(a, b, leg);
            for (int i = 0; i < walkers.Length; i++)
            {
                if (walkers[i] == null) continue;
                float offset = (i - (walkers.Length - 1) * 0.5f) * 0.35f;
                walkers[i].position = position + new Vector3(offset, 0.15f, offset * 0.5f);
            }
        }
    }
}

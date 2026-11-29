using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.Buildings
{
    /// <summary>
    /// Pure placement maths for construction-site dressing: props go on a ring just outside the building footprint,
    /// barriers on the inner ring (aligned with the edge), material piles on the outer ring between them.
    /// Deterministic for a given seed so the same building always gets the same site.
    /// </summary>
    public static class ConstructionSiteLayout
    {
        public enum Kind { Perimeter, Material }

        public struct Placement
        {
            public Kind kind;
            public Vector3 position;
            public float yawDegrees;
        }

        /// <summary>Minimum distance kept between two props on the same ring.</summary>
        public const float MinSpacing = 1.6f;

        public static List<Placement> Compute(Vector3 center, Vector2 halfSize, float groundY,
                                              int perimeterCount, int materialCount, int seed, float margin = 0.8f)
        {
            var result = new List<Placement>();
            halfSize = new Vector2(Mathf.Max(0.1f, Mathf.Abs(halfSize.x)), Mathf.Max(0.1f, Mathf.Abs(halfSize.y)));
            margin = Mathf.Max(0.2f, margin);
            var random = new System.Random(seed);
            float phase = (float)random.NextDouble();

            Vector2 inner = halfSize + Vector2.one * margin;
            Vector2 outer = halfSize + Vector2.one * (margin + MinSpacing);
            int perimeter = Mathf.Min(Mathf.Max(0, perimeterCount), Capacity(inner));
            int material = Mathf.Min(Mathf.Max(0, materialCount), Capacity(outer));

            for (int i = 0; i < perimeter; i++)
            {
                float t = Frac(phase + (float)i / perimeter);
                Vector2 point = PointOnRing(inner, t, out Vector2 tangent);
                result.Add(new Placement
                {
                    kind = Kind.Perimeter,
                    position = new Vector3(center.x + point.x, groundY, center.z + point.y),
                    yawDegrees = Mathf.Atan2(tangent.x, tangent.y) * Mathf.Rad2Deg,
                });
            }

            for (int i = 0; i < material; i++)
            {
                // Offset by half a step so material piles sit between the barriers.
                float t = Frac(phase + (i + 0.5f) / material);
                Vector2 point = PointOnRing(outer, t, out _);
                float yaw = random.Next(4) * 90f + (float)(random.NextDouble() * 20.0 - 10.0);
                result.Add(new Placement
                {
                    kind = Kind.Material,
                    position = new Vector3(center.x + point.x, groundY, center.z + point.y),
                    yawDegrees = yaw,
                });
            }
            return result;
        }

        /// <summary>How many props fit on a ring of the given half size while keeping MinSpacing between them.</summary>
        public static int Capacity(Vector2 ringHalfSize) =>
            Mathf.Max(0, Mathf.FloorToInt(RingLength(ringHalfSize) / MinSpacing));

        public static float RingLength(Vector2 half) => 4f * (Mathf.Abs(half.x) + Mathf.Abs(half.y));

        /// <summary>Stable seed for a building id (string.GetHashCode is not stable across runtimes).</summary>
        public static int SeedFor(string buildingId)
        {
            unchecked
            {
                int hash = 23;
                foreach (char c in buildingId ?? string.Empty) hash = hash * 31 + c;
                return hash;
            }
        }

        private static float Frac(float value) => value - Mathf.Floor(value);

        /// <summary>Point at normalized distance t (0..1) along a rectangle ring, walking its edges in order.</summary>
        private static Vector2 PointOnRing(Vector2 half, float t, out Vector2 tangent)
        {
            float w = 2f * half.x, h = 2f * half.y;
            float d = t * (2f * (w + h));
            if (d < w) { tangent = Vector2.right; return new Vector2(-half.x + d, -half.y); }
            d -= w;
            if (d < h) { tangent = Vector2.up; return new Vector2(half.x, -half.y + d); }
            d -= h;
            if (d < w) { tangent = Vector2.left; return new Vector2(half.x - d, half.y); }
            d -= w;
            tangent = Vector2.down;
            return new Vector2(-half.x, half.y - Math.Min(d, h));
        }
    }
}

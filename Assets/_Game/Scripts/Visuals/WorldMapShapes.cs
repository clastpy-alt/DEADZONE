using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.Visuals
{
    /// <summary>
    /// Tiny flat-shaded primitive meshes for the world map (cube, cylinder, cone, dome, diamond) plus a part collector that merges many
    /// shapes into one mesh per material. Built procedurally so they are always readable at runtime (needed for mesh merging) and cost a few
    /// hundred vertices in total.
    /// </summary>
    public static class WorldMapShapes
    {
        private static Mesh cube, cylinder, cone, pyramid, dome, diamond;

        public static Mesh Cube => cube != null ? cube : cube = MakeCube();
        public static Mesh Cylinder => cylinder != null ? cylinder : cylinder = MakeCylinder(8);
        public static Mesh Cone => cone != null ? cone : cone = MakeCone(7);
        public static Mesh Pyramid => pyramid != null ? pyramid : pyramid = MakeCone(4);
        public static Mesh Dome => dome != null ? dome : dome = MakeDome(8, 3);
        public static Mesh Diamond => diamond != null ? diamond : diamond = MakeDiamond();

        // ------------------------------------------------------------------ builders (flat shading: every triangle owns its vertices)

        private sealed class Soup
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public void Tri(Vector3 a, Vector3 b, Vector3 c) { v.Add(a); v.Add(b); v.Add(c); }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }
            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                var tris = new int[v.Count];
                for (int i = 0; i < tris.Length; i++) tris[i] = i;
                m.SetVertices(v);
                m.SetTriangles(tris, 0);
                var uv = new Vector2[v.Count];
                m.uv = uv;
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }

        private static Mesh MakeCube()
        {
            var s = new Soup();
            Vector3 a = new Vector3(-0.5f, -0.5f, -0.5f), b = new Vector3(0.5f, -0.5f, -0.5f), c = new Vector3(0.5f, 0.5f, -0.5f), d = new Vector3(-0.5f, 0.5f, -0.5f);
            Vector3 e = new Vector3(-0.5f, -0.5f, 0.5f), f = new Vector3(0.5f, -0.5f, 0.5f), g = new Vector3(0.5f, 0.5f, 0.5f), h = new Vector3(-0.5f, 0.5f, 0.5f);
            s.Quad(a, d, c, b); s.Quad(f, g, h, e); s.Quad(e, h, d, a); s.Quad(b, c, g, f); s.Quad(d, h, g, c); s.Quad(e, a, b, f);
            return s.ToMesh("WM_Cube");
        }

        private static Mesh MakeCylinder(int sides)
        {
            var s = new Soup();
            for (int i = 0; i < sides; i++)
            {
                float a0 = i / (float)sides * Mathf.PI * 2f, a1 = (i + 1) / (float)sides * Mathf.PI * 2f;
                Vector3 b0 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f), b1 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);
                Vector3 t0 = b0 + Vector3.up, t1 = b1 + Vector3.up;
                s.Quad(b0, t0, t1, b1);
                s.Tri(new Vector3(0, 0.5f, 0), t1, t0);
                s.Tri(new Vector3(0, -0.5f, 0), b0, b1);
            }
            return s.ToMesh("WM_Cylinder");
        }

        private static Mesh MakeCone(int sides)
        {
            var s = new Soup();
            for (int i = 0; i < sides; i++)
            {
                float a0 = i / (float)sides * Mathf.PI * 2f, a1 = (i + 1) / (float)sides * Mathf.PI * 2f;
                Vector3 b0 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f), b1 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);
                s.Tri(b0, new Vector3(0, 0.5f, 0), b1);
                s.Tri(new Vector3(0, -0.5f, 0), b0, b1);
            }
            return s.ToMesh(sides == 4 ? "WM_Pyramid" : "WM_Cone");
        }

        /// <summary>Half sphere with its flat base at y = 0 and height 0.5 (radius 0.5).</summary>
        private static Mesh MakeDome(int sides, int rings)
        {
            var s = new Soup();
            for (int r = 0; r < rings; r++)
            {
                float p0 = r / (float)rings * Mathf.PI * 0.5f, p1 = (r + 1) / (float)rings * Mathf.PI * 0.5f;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i / (float)sides * Mathf.PI * 2f, a1 = (i + 1) / (float)sides * Mathf.PI * 2f;
                    Vector3 P(float phi, float theta) => new Vector3(Mathf.Cos(theta) * Mathf.Cos(phi) * 0.5f, Mathf.Sin(phi) * 0.5f, Mathf.Sin(theta) * Mathf.Cos(phi) * 0.5f);
                    Vector3 q00 = P(p0, a0), q01 = P(p0, a1), q10 = P(p1, a0), q11 = P(p1, a1);
                    if (r == rings - 1) s.Tri(q00, q10, q01);
                    else s.Quad(q00, q10, q11, q01);
                }
            }
            return s.ToMesh("WM_Dome");
        }

        private static Mesh MakeDiamond()
        {
            var s = new Soup();
            Vector3 top = new Vector3(0, 0.5f, 0), bottom = new Vector3(0, -0.5f, 0);
            for (int i = 0; i < 4; i++)
            {
                float a0 = i / 4f * Mathf.PI * 2f, a1 = (i + 1) / 4f * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.35f, 0, Mathf.Sin(a0) * 0.35f), p1 = new Vector3(Mathf.Cos(a1) * 0.35f, 0, Mathf.Sin(a1) * 0.35f);
                s.Tri(p0, top, p1);
                s.Tri(bottom, p0, p1);
            }
            return s.ToMesh("WM_Diamond");
        }

        // ------------------------------------------------------------------ merging

        /// <summary>Collects shape instances per material key and merges each key into a single mesh (one draw call per key).</summary>
        public sealed class PartSet
        {
            private readonly Dictionary<string, List<CombineInstance>> parts = new Dictionary<string, List<CombineInstance>>();
            public int PartCount { get; private set; }
            public IEnumerable<string> Keys => parts.Keys;

            public void Add(string materialKey, Mesh mesh, Vector3 position, Vector3 scale, float yaw = 0f, float pitch = 0f, float roll = 0f)
            {
                if (!parts.TryGetValue(materialKey, out List<CombineInstance> list)) parts[materialKey] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(position, Quaternion.Euler(pitch, yaw, roll), scale) });
                PartCount++;
            }

            public Mesh Build(string materialKey)
            {
                if (!parts.TryGetValue(materialKey, out List<CombineInstance> list) || list.Count == 0) return null;
                var mesh = new Mesh { name = "WM_Merged_" + materialKey, indexFormat = UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.CombineMeshes(list.ToArray(), true, true);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}

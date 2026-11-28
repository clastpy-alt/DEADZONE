using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.World
{
    /// <summary>
    /// Procedural look of the world map (low-poly diorama): a deterministic height field, the terrain texture (biomes, hill shading, roads,
    /// threat decals, sector grid, fog of war) and the terrain mesh. Pure data work with no scene objects, so it is unit-testable.
    /// One map = one mesh + one 384x384 texture + one side mesh, which keeps the draw calls minimal on mobile.
    /// </summary>
    public static class WorldMapTerrain
    {
        public const int Subdivision = 2;                                  // mesh quads per map cell
        public const int TexelsPerCell = 12;
        public const int TextureSize = WorldMap.Size * TexelsPerCell;      // 512
        public const int SectorSize = 8;                                   // 4x4 sectors on a 32x32 map
        public const float FlatPadHeight = 0.04f;
        public const float BaseCenter = WorldMap.BaseX + 0.5f;
        public const float SideDepth = 0.9f;

        private static float[] heights;                                    // (Size*Subdivision+1)^2 vertex heights
        private static Color32[] cleanPixels;                              // terrain without decals (what unexplored fog shows)
        private static Color32[] decalPixels;                              // terrain + roads + threat decals (what explored land shows)
        /// <summary>Editor/desktop timing of the last base paint and fog paint (not a device measurement).</summary>
        public static long LastBasePaintMilliseconds { get; private set; }
        public static long LastFogPaintMilliseconds { get; private set; }
        private static int VertexRow => WorldMap.Size * Subdivision + 1;

        // ------------------------------------------------------------------ heights

        /// <summary>Height at a point in map cells (0..Size). Hills grow away from the base, the border forms a mountain rim, node cells are flat pads.</summary>
        public static float HeightAt(float fx, float fy)
        {
            EnsureHeights();
            float gx = Mathf.Clamp(fx * Subdivision, 0f, WorldMap.Size * Subdivision);
            float gy = Mathf.Clamp(fy * Subdivision, 0f, WorldMap.Size * Subdivision);
            int x0 = Mathf.Min((int)gx, WorldMap.Size * Subdivision - 1);
            int y0 = Mathf.Min((int)gy, WorldMap.Size * Subdivision - 1);
            float tx = gx - x0, ty = gy - y0;
            float h00 = heights[y0 * VertexRow + x0], h10 = heights[y0 * VertexRow + x0 + 1];
            float h01 = heights[(y0 + 1) * VertexRow + x0], h11 = heights[(y0 + 1) * VertexRow + x0 + 1];
            return Mathf.Lerp(Mathf.Lerp(h00, h10, tx), Mathf.Lerp(h01, h11, tx), ty);
        }

        /// <summary>Height of the centre of a map cell (where markers stand).</summary>
        public static float CellHeight(int x, int y) => HeightAt(x + 0.5f, y + 0.5f);

        private static void EnsureHeights()
        {
            if (heights != null) return;
            int row = VertexRow;
            var result = new float[row * row];
            IReadOnlyList<WorldNode> nodes = WorldMap.Nodes;
            for (int j = 0; j < row; j++)
            {
                for (int i = 0; i < row; i++)
                {
                    float fx = i / (float)Subdivision, fy = j / (float)Subdivision;
                    float dx = fx - BaseCenter, dy = fy - BaseCenter;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float ridge = Smooth(3.5f, 9f, distance);
                    float noise = Mathf.PerlinNoise(fx * 0.18f + 41.3f, fy * 0.18f + 7.9f) * 0.7f + Mathf.PerlinNoise(fx * 0.55f + 3.1f, fy * 0.55f + 19.4f) * 0.3f;
                    float h = Mathf.Max(0f, noise - 0.32f) * 2.4f * ridge;
                    float edge = Mathf.Min(Mathf.Min(fx, fy), Mathf.Min(WorldMap.Size - fx, WorldMap.Size - fy));
                    h += (1f - Smooth(0f, 2.6f, edge)) * 1.5f;           // mountain rim = diorama frame
                    foreach (WorldNode node in nodes)
                    {
                        float ndx = fx - (node.x + 0.5f), ndy = fy - (node.y + 0.5f);
                        float nd = Mathf.Sqrt(ndx * ndx + ndy * ndy);
                        if (nd > 1.7f) continue;
                        h = Mathf.Lerp(h, FlatPadHeight, 1f - Smooth(0.7f, 1.7f, nd));
                    }
                    result[j * row + i] = h;
                }
            }
            heights = result;
        }

        // ------------------------------------------------------------------ mesh

        /// <summary>Terrain top surface. UV covers the whole map so one texture paints everything.</summary>
        public static Mesh BuildTopMesh()
        {
            int row = VertexRow;
            var vertices = new Vector3[row * row];
            var uvs = new Vector2[row * row];
            for (int j = 0; j < row; j++)
            {
                for (int i = 0; i < row; i++)
                {
                    float fx = i / (float)Subdivision, fy = j / (float)Subdivision;
                    vertices[j * row + i] = new Vector3(fx, HeightAt(fx, fy), fy);
                    uvs[j * row + i] = new Vector2(fx / WorldMap.Size, fy / WorldMap.Size);
                }
            }
            var triangles = new int[(row - 1) * (row - 1) * 6];
            int t = 0;
            for (int j = 0; j < row - 1; j++)
            {
                for (int i = 0; i < row - 1; i++)
                {
                    int a = j * row + i, b = a + 1, c = a + row, d = c + 1;
                    triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                    triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
                }
            }
            var mesh = new Mesh { name = "WorldTerrain_PH", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Four soil walls under the terrain edge so the map reads as a solid block (3D diorama feel).</summary>
        public static Mesh BuildSideMesh()
        {
            int row = VertexRow;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Wall(System.Func<int, Vector3> edge, bool flip)
            {
                int start = vertices.Count;
                for (int k = 0; k < row; k++)
                {
                    Vector3 top = edge(k);
                    vertices.Add(top);
                    vertices.Add(new Vector3(top.x, -SideDepth, top.z));
                }
                for (int k = 0; k < row - 1; k++)
                {
                    int a = start + k * 2, b = a + 1, c = a + 2, d = a + 3;
                    if (flip) { triangles.Add(a); triangles.Add(b); triangles.Add(c); triangles.Add(c); triangles.Add(b); triangles.Add(d); }
                    else { triangles.Add(a); triangles.Add(c); triangles.Add(b); triangles.Add(c); triangles.Add(d); triangles.Add(b); }
                }
            }
            float s = WorldMap.Size;
            Wall(k => new Vector3(k / (float)Subdivision, HeightAt(k / (float)Subdivision, 0f), 0f), true);
            Wall(k => new Vector3(k / (float)Subdivision, HeightAt(k / (float)Subdivision, s), s), false);
            Wall(k => new Vector3(0f, HeightAt(0f, k / (float)Subdivision), k / (float)Subdivision), false);
            Wall(k => new Vector3(s, HeightAt(s, k / (float)Subdivision), k / (float)Subdivision), true);
            // bottom
            int bottom = vertices.Count;
            vertices.Add(new Vector3(0, -SideDepth, 0)); vertices.Add(new Vector3(0, -SideDepth, s));
            vertices.Add(new Vector3(s, -SideDepth, s)); vertices.Add(new Vector3(s, -SideDepth, 0));
            triangles.AddRange(new[] { bottom, bottom + 1, bottom + 2, bottom, bottom + 2, bottom + 3 });
            var mesh = new Mesh { name = "WorldTerrainSides_PH" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------------------------ texture

        /// <summary>Creates the terrain texture (once) and returns it painted for the given explored radius.</summary>
        public static Texture2D CreateTexture()
        {
            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                name = "WorldTerrain_PH", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 2
            };
            return texture;
        }

        /// <summary>Repaints the texture for an explored radius (fog of war). Base painting is cached; this pass is cheap.</summary>
        public static void Paint(Texture2D texture, int exploredRadius)
        {
            EnsureBasePixels();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            texture.SetPixels32(BuildPixels(exploredRadius));
            texture.Apply(false, false);
            LastFogPaintMilliseconds = watch.ElapsedMilliseconds;
        }

        /// <summary>Final pixels for a radius (exposed for tests): explored land shows decals, unexplored land is dark, desaturated mist.</summary>
        public static Color32[] BuildPixels(int exploredRadius)
        {
            EnsureBasePixels();
            var output = new Color32[TextureSize * TextureSize];
            float edgeStart = exploredRadius + 0.5f;
            for (int py = 0; py < TextureSize; py++)
            {
                float fy = (py + 0.5f) / TexelsPerCell;
                for (int px = 0; px < TextureSize; px++)
                {
                    float fx = (px + 0.5f) / TexelsPerCell;
                    float d = Mathf.Max(Mathf.Abs(fx - BaseCenter), Mathf.Abs(fy - BaseCenter));
                    int index = py * TextureSize + px;
                    float fog = Smooth(edgeStart, edgeStart + 0.7f, d);
                    Color explored = decalPixels[index];
                    Color result;
                    if (fog <= 0f) result = explored;
                    else
                    {
                        Color clean = cleanPixels[index];
                        float lum = clean.r * 0.3f + clean.g * 0.59f + clean.b * 0.11f;
                        float mist = (Mathf.PerlinNoise(fx * 0.8f + 5f, fy * 0.8f + 2f) - 0.5f) * 0.08f;
                        var fogged = new Color(
                            Mathf.Lerp(clean.r, lum, 0.75f) * 0.34f + 0.02f + mist,
                            Mathf.Lerp(clean.g, lum, 0.75f) * 0.34f + 0.035f + mist,
                            Mathf.Lerp(clean.b, lum, 0.75f) * 0.34f + 0.06f + mist, 1f);
                        result = Color.Lerp(explored, fogged, fog);
                    }

                    // Exploration frontier: a thin warm line where known land ends.
                    float frontier = 1f - Mathf.Clamp01(Mathf.Abs(d - edgeStart) / 0.08f);
                    if (frontier > 0f) result = Color.Lerp(result, new Color(0.92f, 0.66f, 0.22f), frontier * 0.8f);

                    // Sector grid (4x4) stays visible under fog; the fine cell grid only on known land.
                    float sector = SectorLine(fx) + SectorLine(fy);
                    if (sector > 0f) result = Color.Lerp(result, new Color(0.78f, 0.86f, 0.9f), Mathf.Clamp01(sector) * (fog > 0.5f ? 0.28f : 0.34f));
                    else if (fog < 0.5f)
                    {
                        float cell = CellLine(fx) + CellLine(fy);
                        if (cell > 0f) result = Color.Lerp(result, Color.black, Mathf.Clamp01(cell) * 0.16f);
                    }
                    output[index] = result;
                }
            }
            return output;
        }

        private static float SectorLine(float f)
        {
            float m = f % SectorSize;
            float distance = Mathf.Min(m, SectorSize - m) * TexelsPerCell;           // in texels
            return distance < 0.9f && f > 0.2f && f < WorldMap.Size - 0.2f ? 1f : 0f;
        }

        private static float CellLine(float f)
        {
            float m = f - Mathf.Floor(f);
            return Mathf.Min(m, 1f - m) * TexelsPerCell < 0.5f ? 1f : 0f;
        }

        private static void EnsureBasePixels()
        {
            if (cleanPixels != null) return;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            EnsureHeights();
            var clean = new Color32[TextureSize * TextureSize];
            var decals = new Color32[TextureSize * TextureSize];

            // Roads: from the base to a few nearby landmarks.
            var roadEnds = new List<Vector2>();
            var landmarks = new List<WorldNode>();
            foreach (WorldNode node in WorldMap.Nodes)
                if (node.kind == WorldNodeKind.MilitaryCamp || node.kind == WorldNodeKind.StrategicLocation || node.kind == WorldNodeKind.AbandonedCity || node.kind == WorldNodeKind.Laboratory)
                    landmarks.Add(node);
            landmarks.Sort((a, b) => WorldMap.Distance(a.x, a.y).CompareTo(WorldMap.Distance(b.x, b.y)));
            for (int i = 0; i < Mathf.Min(4, landmarks.Count); i++) roadEnds.Add(new Vector2(landmarks[i].x + 0.5f, landmarks[i].y + 0.5f));
            var baseCenter = new Vector2(BaseCenter, BaseCenter);

            var threats = new List<WorldNode>();
            foreach (WorldNode node in WorldMap.Nodes)
                if (node.kind == WorldNodeKind.ZombieHorde || node.kind == WorldNodeKind.MutantBoss) threats.Add(node);
            var light = new Vector3(-0.55f, 0.75f, 0.45f).normalized;
            for (int py = 0; py < TextureSize; py++)
            {
                float fy = (py + 0.5f) / TexelsPerCell;
                for (int px = 0; px < TextureSize; px++)
                {
                    float fx = (px + 0.5f) / TexelsPerCell;
                    float h = HeightAt(fx, fy);

                    float n1 = Mathf.PerlinNoise(fx * 0.35f + 11.3f, fy * 0.35f + 7.7f);
                    float n2 = Mathf.PerlinNoise(fx * 1.3f + 3f, fy * 1.3f + 9f);
                    float n3 = Mathf.PerlinNoise(fx * 5f + 1f, fy * 5f + 2f);
                    Color c = Color.Lerp(new Color(0.24f, 0.30f, 0.19f), new Color(0.38f, 0.33f, 0.24f), Smooth(0.35f, 0.7f, n1));
                    c = Color.Lerp(c, new Color(0.30f, 0.32f, 0.31f), Smooth(0.55f, 0.85f, n2) * 0.7f);
                    c = Color.Lerp(c, new Color(0.40f, 0.40f, 0.41f), Mathf.Clamp01(h / 1.4f) * 0.8f);   // rock on high ground
                    c *= 0.88f + 0.2f * n3;

                    // Hill shading from the height gradient.
                    const float e = 0.25f;
                    float gx = HeightAt(fx + e, fy) - HeightAt(fx - e, fy);
                    float gy = HeightAt(fx, fy + e) - HeightAt(fx, fy - e);
                    var normal = new Vector3(-gx, 2f * e, -gy).normalized;
                    float shade = Mathf.Clamp(0.62f + 0.75f * Vector3.Dot(normal, light), 0.55f, 1.25f);
                    c = new Color(c.r * shade, c.g * shade, c.b * shade, 1f);
                    clean[py * TextureSize + px] = c;

                    // Decals that only appear on explored land: roads and threat zones.
                    Color d = c;
                    var p = new Vector2(fx, fy);
                    foreach (Vector2 end in roadEnds)
                    {
                        float dist = DistanceToSegment(p, baseCenter, end);
                        if (dist < 0.30f)
                        {
                            float k = 1f - Smooth(0.14f, 0.30f, dist);
                            d = Color.Lerp(d, new Color(0.52f, 0.49f, 0.42f) * shade, k * 0.85f);
                        }
                    }
                    foreach (WorldNode node in threats)
                    {
                        float ndx = fx - (node.x + 0.5f), ndy = fy - (node.y + 0.5f);
                        float radius = node.kind == WorldNodeKind.MutantBoss ? 2.4f : 1.9f;
                        float nd = Mathf.Sqrt(ndx * ndx + ndy * ndy);
                        if (nd >= radius) continue;
                        float k = (1f - Smooth(radius * 0.25f, radius, nd)) * (0.55f + 0.3f * n3);
                        Color tint = node.kind == WorldNodeKind.MutantBoss ? new Color(0.46f, 0.14f, 0.52f) : new Color(0.50f, 0.12f, 0.10f);
                        d = Color.Lerp(d, tint * shade, k * 0.65f);
                    }
                    decals[py * TextureSize + px] = d;
                }
            }
            cleanPixels = clean;
            decalPixels = decals;
            LastBasePaintMilliseconds = watch.ElapsedMilliseconds;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return (p - (a + ab * t)).magnitude;
        }

        private static float Smooth(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Test hook: drops the caches (used when the map definition changes in tests).</summary>
        public static void ResetCache() { heights = null; cleanPixels = null; decalPixels = null; }
    }
}

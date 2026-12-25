// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    /// <summary>
    /// Procedural Mars terrain textured with real HiRISE orbital imagery: a flat landing zone for the colony, rolling dunes,
    /// craters, rocks and a ring of hills on the horizon. Also answers grid buildability.
    /// </summary>
    public class MarsTerrain : MonoBehaviour
    {
        public const float CellSize = 2f;

        [SerializeField] int seed = 7;
        [SerializeField] float size = 240f;
        [SerializeField] float quadSize = 1.5f;
        [SerializeField] float buildZoneRadius = 46f;
        [SerializeField] int rockCount = 260;
        [SerializeField] float maxCellHeightDelta = 0.35f;

        Material terrainMat, rockMat;
        readonly HashSet<Vector2Int> blockedCells = new HashSet<Vector2Int>();
        readonly List<Vector4> craters = new List<Vector4>(); // x, z, radius, depth
        float noiseOffsetX, noiseOffsetZ;
        bool generated;

        public float BuildZoneRadius => buildZoneRadius;

        public void Generate(VisualTheme theme)
        {
            if (generated) return;
            generated = true;
            terrainMat = new Material(theme.terrain) { name = "TerrainRuntime" };
            terrainMat.SetColor("_BaseColor", Color.white);
            terrainMat.SetFloat("_Smoothness", 0.08f);
            rockMat = theme.rock;

            var rng = new System.Random(seed);
            noiseOffsetX = (float)rng.NextDouble() * 1000f;
            noiseOffsetZ = (float)rng.NextDouble() * 1000f;

            // Craters outside the landing zone.
            for (int i = 0; i < 14; i++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = buildZoneRadius + 12f + (float)rng.NextDouble() * (size * 0.5f - buildZoneRadius - 20f);
                float r = 4f + (float)rng.NextDouble() * 12f;
                craters.Add(new Vector4(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist, r, r * 0.22f));
            }
            // One small, readable crater close to the base for visual interest.
            craters.Add(new Vector4(-buildZoneRadius - 8f, 18f, 9f, 2.2f));

            terrainMat.SetTexture("_BaseMap", BuildColorMap(Resources.Load<Texture2D>("NASA/GroundHiRISE_PIA23427")));
            BuildTerrainMesh();
            BuildRocks(rng);
        }

        float Fbm(float x, float z, int octaves, float freq)
        {
            float a = 1f, sum = 0f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += a * (Mathf.PerlinNoise(noiseOffsetX + x * freq, noiseOffsetZ + z * freq) - 0.5f);
                norm += a;
                a *= 0.5f; freq *= 2f;
            }
            return sum / norm;
        }

        /// <summary>Terrain height at a world XZ position.</summary>
        public float HeightAt(float x, float z)
        {
            float d = Mathf.Sqrt(x * x + z * z);
            float rough = Fbm(x, z, 4, 0.018f) * 9f + Fbm(x + 50f, z - 30f, 3, 0.09f) * 1.1f;
            float edge = Mathf.InverseLerp(size * 0.32f, size * 0.5f, d);
            rough += Mathf.SmoothStep(0f, 1f, edge) * (14f + Fbm(x * 2f, z * 2f, 3, 0.03f) * 18f);
            foreach (var c in craters)
            {
                float cd = Vector2.Distance(new Vector2(x, z), new Vector2(c.x, c.y)) / c.z;
                if (cd < 1.35f)
                {
                    float bowl = cd < 1f ? -(1f - cd * cd) * c.w : 0f;
                    float rim = Mathf.Exp(-Mathf.Pow((cd - 1f) / 0.18f, 2f)) * c.w * 0.45f;
                    rough += bowl + rim;
                }
            }
            float flat = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(buildZoneRadius - 4f, buildZoneRadius + 14f, d));
            float zone = Fbm(x, z, 2, 0.05f) * 0.12f; // gentle undulation inside the landing zone
            return Mathf.Lerp(zone, rough, flat);
        }

        void BuildTerrainMesh()
        {
            // Smooth height-field mesh; colour comes from a baked texture (see BuildColorMap).
            int n = Mathf.CeilToInt(size / quadSize);
            float half = size * 0.5f;
            var verts = new Vector3[(n + 1) * (n + 1)];
            var uvs = new Vector2[verts.Length];
            for (int iz = 0; iz <= n; iz++)
                for (int ix = 0; ix <= n; ix++)
                {
                    float x = -half + ix * quadSize, z = -half + iz * quadSize;
                    int i = iz * (n + 1) + ix;
                    verts[i] = new Vector3(x, HeightAt(x, z), z);
                    uvs[i] = new Vector2((x + half) / size, (z + half) / size);
                }
            var tris = new int[n * n * 6];
            int t = 0;
            for (int iz = 0; iz < n; iz++)
                for (int ix = 0; ix < n; ix++)
                {
                    int a = iz * (n + 1) + ix, b = a + n + 1, c = b + 1, d = a + 1;
                    tris[t++] = a; tris[t++] = b; tris[t++] = c;
                    tris[t++] = a; tris[t++] = c; tris[t++] = d;
                }
            var mesh = new Mesh { name = "MarsTerrain" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("TerrainMesh");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = terrainMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.layer = gameObject.layer;
        }

        /// <summary>
        /// Bakes the terrain colour: real HiRISE orbital imagery (NASA/JPL-Caltech/University of Arizona,
        /// PIA23427) provides the surface detail; colours are sampled from Perseverance Mastcam-Z photos.
        /// </summary>
        Texture2D BuildColorMap(Texture2D hirise)
        {
            const int res = 1024;
            // Colour palette sampled from real Mastcam-Z images (dark rock -> regolith -> bright dust).
            Color dark = new Color(0.27f, 0.17f, 0.12f), soil = new Color(0.45f, 0.29f, 0.20f), dust = new Color(0.66f, 0.47f, 0.33f);
            Color rockC = new Color(0.31f, 0.22f, 0.17f);
            // Coarse height grid for speed.
            const int g = 161;
            float half = size * 0.5f, step = size / (g - 1);
            var h = new float[g, g];
            for (int i = 0; i < g; i++) for (int j = 0; j < g; j++) h[i, j] = HeightAt(-half + i * step, -half + j * step);
            Color32[] hp = null;
            int hw = 0, hh = 0;
            if (hirise != null && hirise.isReadable) { hp = hirise.GetPixels32(); hw = hirise.width; hh = hirise.height; }

            var px = new Color32[res * res];
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                {
                    float u = (x + 0.5f) / res, v = (y + 0.5f) / res;
                    float gx = u * (g - 1), gy = v * (g - 1);
                    int ix = Mathf.Min(g - 2, (int)gx), iy = Mathf.Min(g - 2, (int)gy);
                    float fx = gx - ix, fy = gy - iy;
                    float height = Mathf.Lerp(Mathf.Lerp(h[ix, iy], h[ix + 1, iy], fx), Mathf.Lerp(h[ix, iy + 1], h[ix + 1, iy + 1], fx), fy);
                    float slope = Mathf.Abs(h[ix + 1, iy] - h[ix, iy]) + Mathf.Abs(h[ix, iy + 1] - h[ix, iy]);
                    slope /= step;
                    float lum = 0.5f;
                    if (hp != null)
                    {
                        var c = hp[Mathf.Min(hh - 1, (int)(v * hh)) * hw + Mathf.Min(hw - 1, (int)(u * hw))];
                        lum = (c.r + c.g + c.b) / (3f * 255f);
                    }
                    float wx = -half + u * size, wz = -half + v * size;
                    float zone = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(buildZoneRadius - 6f, buildZoneRadius + 10f, Mathf.Sqrt(wx * wx + wz * wz)));
                    float tone = Mathf.Clamp01(0.45f + height * 0.025f + (lum - 0.5f) * 1.2f);
                    Color col = tone < 0.5f ? Color.Lerp(dark, soil, tone * 2f) : Color.Lerp(soil, dust, (tone - 0.5f) * 2f);
                    col = Color.Lerp(col, rockC, Mathf.Clamp01(slope * 1.6f));
                    col *= Mathf.Lerp(0.8f, 1.2f, lum);
                    col = Color.Lerp(col, col * 1.06f + new Color(0.02f, 0.015f, 0.01f), zone * 0.5f); // compacted, dusty pad
                    px[y * res + x] = col;
                }
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, true) { name = "TerrainColor", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        void BuildRocks(System.Random rng)
        {
            var mb = new MeshBuilder();
            float half = size * 0.5f - 6f;
            int placed = 0;
            for (int i = 0; i < rockCount * 3 && placed < rockCount; i++)
            {
                float x = ((float)rng.NextDouble() * 2f - 1f) * half;
                float z = ((float)rng.NextDouble() * 2f - 1f) * half;
                float d = Mathf.Sqrt(x * x + z * z);
                bool inZone = d < buildZoneRadius - 2f;
                // Keep the landing zone mostly clear, with a few small obstacles away from the centre.
                if (inZone && (d < 16f || rng.NextDouble() > 0.06)) continue;
                float s = inZone ? 0.5f + (float)rng.NextDouble() * 0.7f : 0.3f + Mathf.Pow((float)rng.NextDouble(), 2.2f) * 3.2f;
                var scale = new Vector3(s * (0.8f + (float)rng.NextDouble() * 0.6f), s * (0.5f + (float)rng.NextDouble() * 0.5f), s * (0.8f + (float)rng.NextDouble() * 0.6f));
                var rot = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, ((float)rng.NextDouble() - 0.5f) * 20f);
                mb.Rock(new Vector3(x, HeightAt(x, z) - s * 0.15f, z), scale, rot, rng);
                placed++;
                if (s > 0.35f) MarkBlocked(x, z, Mathf.Max(scale.x, scale.z));
                if (mb.VertexCount > 60000) { FlushRocks(mb); mb.Clear(); }
            }
            FlushRocks(mb);
        }

        void FlushRocks(MeshBuilder mb)
        {
            if (mb.VertexCount == 0) return;
            var go = new GameObject("Rocks");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("Rocks", smoothingAngle: 70f, autoUv: true, uvScale: 1.5f);
            go.AddComponent<MeshRenderer>().sharedMaterial = rockMat;
        }

        void MarkBlocked(float x, float z, float radius)
        {
            int minX = Mathf.FloorToInt((x - radius) / CellSize), maxX = Mathf.FloorToInt((x + radius) / CellSize);
            int minZ = Mathf.FloorToInt((z - radius) / CellSize), maxZ = Mathf.FloorToInt((z + radius) / CellSize);
            for (int cx = minX; cx <= maxX; cx++)
                for (int cz = minZ; cz <= maxZ; cz++)
                    blockedCells.Add(new Vector2Int(cx, cz));
        }

        public bool IsCellBuildable(Vector2Int cell)
        {
            if (blockedCells.Contains(cell)) return false;
            float x0 = cell.x * CellSize, z0 = cell.y * CellSize;
            float h00 = HeightAt(x0, z0), h10 = HeightAt(x0 + CellSize, z0), h01 = HeightAt(x0, z0 + CellSize), h11 = HeightAt(x0 + CellSize, z0 + CellSize);
            float hc = HeightAt(x0 + CellSize * 0.5f, z0 + CellSize * 0.5f);
            float min = Mathf.Min(Mathf.Min(h00, h10), Mathf.Min(Mathf.Min(h01, h11), hc));
            float max = Mathf.Max(Mathf.Max(h00, h10), Mathf.Max(Mathf.Max(h01, h11), hc));
            return max - min <= maxCellHeightDelta;
        }

        public static Vector2Int WorldToCell(Vector3 world) => new Vector2Int(Mathf.FloorToInt(world.x / CellSize), Mathf.FloorToInt(world.z / CellSize));

        /// <summary>World-space centre of a footprint whose min corner is at cell.</summary>
        public Vector3 FootprintCenter(Vector2Int cell, Vector2Int size)
        {
            float x = (cell.x + size.x * 0.5f) * CellSize;
            float z = (cell.y + size.y * 0.5f) * CellSize;
            float y = 0f;
            for (int i = 0; i <= size.x; i++)
                for (int j = 0; j <= size.y; j++)
                    y = Mathf.Max(y, HeightAt((cell.x + i) * CellSize, (cell.y + j) * CellSize));
            return new Vector3(x, y, z);
        }
    }
}

// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    /// <summary>
    /// Small procedural mesh toolkit for the stylized low-poly look. Every triangle gets its
    /// own vertices so faces are flat-shaded.
    /// </summary>
    public class MeshBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();

        public int VertexCount => verts.Count;

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 uv = default)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            n.Normalize();
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            normals.Add(n); normals.Add(n); normals.Add(n);
            uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv = default)
        {
            Tri(a, b, c, uv);
            Tri(a, c, d, uv);
        }

        public void Box(Vector3 center, Vector3 size, Quaternion rot = default)
        {
            if (rot == default) rot = Quaternion.identity;
            var h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + rot * new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1));
            Quad(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1));
            Quad(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1));
            Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
            Quad(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1));
        }

        /// <summary>Frustum/cylinder along Y from y0 to y1 with radii r0 and r1.</summary>
        public void Cylinder(Vector3 baseCenter, float r0, float r1, float height, int segments, bool capTop = true, bool capBottom = false, float angleOffset = 0f)
        {
            for (int i = 0; i < segments; i++)
            {
                float a0 = angleOffset + i * Mathf.PI * 2f / segments;
                float a1 = angleOffset + (i + 1) * Mathf.PI * 2f / segments;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                Vector3 d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 b0 = baseCenter + d0 * r0, b1 = baseCenter + d1 * r0;
                Vector3 t0 = baseCenter + d0 * r1 + Vector3.up * height, t1 = baseCenter + d1 * r1 + Vector3.up * height;
                Quad(b0, t0, t1, b1);
                if (capTop && r1 > 0.001f) Tri(baseCenter + Vector3.up * height, t1, t0);
                if (capBottom && r0 > 0.001f) Tri(baseCenter, b0, b1);
            }
        }

        /// <summary>Horizontal cylinder along the local Z axis (e.g. pipes, tunnels).</summary>
        public void CylinderZ(Vector3 center, float radius, float length, int segments, bool caps = true, float arc = 360f)
        {
            float a = arc * Mathf.Deg2Rad;
            float z0 = -length * 0.5f, z1 = length * 0.5f;
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * a / segments, a1 = (i + 1) * a / segments;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius, 0);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius, 0);
                Quad(center + p0 + Vector3.forward * z0, center + p1 + Vector3.forward * z0, center + p1 + Vector3.forward * z1, center + p0 + Vector3.forward * z1);
                if (caps)
                {
                    Tri(center + Vector3.forward * z0, center + p1 + Vector3.forward * z0, center + p0 + Vector3.forward * z0);
                    Tri(center + Vector3.forward * z1, center + p0 + Vector3.forward * z1, center + p1 + Vector3.forward * z1);
                }
            }
        }

        /// <summary>Low-poly dome (upper hemisphere), optionally squashed.</summary>
        public void Dome(Vector3 baseCenter, float radius, float height, int segments, int rings)
        {
            for (int r = 0; r < rings; r++)
            {
                float t0 = (float)r / rings * Mathf.PI * 0.5f;
                float t1 = (float)(r + 1) / rings * Mathf.PI * 0.5f;
                float rad0 = Mathf.Cos(t0) * radius, rad1 = Mathf.Cos(t1) * radius;
                float y0 = Mathf.Sin(t0) * height, y1 = Mathf.Sin(t1) * height;
                for (int i = 0; i < segments; i++)
                {
                    float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                    Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                    Vector3 p00 = baseCenter + d0 * rad0 + Vector3.up * y0;
                    Vector3 p01 = baseCenter + d1 * rad0 + Vector3.up * y0;
                    Vector3 p10 = baseCenter + d0 * rad1 + Vector3.up * y1;
                    Vector3 p11 = baseCenter + d1 * rad1 + Vector3.up * y1;
                    if (r == rings - 1) Tri(p00, p10, p01);
                    else Quad(p00, p10, p11, p01);
                }
            }
        }

        /// <summary>Flat ring on the XZ plane.</summary>
        public void Ring(Vector3 center, float inner, float outer, int segments)
        {
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Quad(center + d0 * inner, center + d1 * inner, center + d1 * outer, center + d0 * outer);
            }
        }

        /// <summary>Irregular low-poly rock built from a jittered octahedron subdivision.</summary>
        public void Rock(Vector3 center, Vector3 scale, Quaternion rot, System.Random rng, Vector2 uv = default)
        {
            Vector3[] baseV =
            {
                new Vector3(0, 1, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1),
                new Vector3(-1, 0, 0), new Vector3(0, 0, -1), new Vector3(0, -0.4f, 0)
            };
            int[,] faces = { { 0, 1, 2 }, { 0, 2, 3 }, { 0, 3, 4 }, { 0, 4, 1 }, { 5, 2, 1 }, { 5, 3, 2 }, { 5, 4, 3 }, { 5, 1, 4 } };
            var cache = new Dictionary<long, Vector3>();
            Vector3 J(Vector3 v)
            {
                long key = ((long)Mathf.RoundToInt(v.x * 1000) * 73856093) ^ ((long)Mathf.RoundToInt(v.y * 1000) * 19349663) ^ ((long)Mathf.RoundToInt(v.z * 1000) * 83492791);
                if (!cache.TryGetValue(key, out var j))
                {
                    float f = 0.75f + (float)rng.NextDouble() * 0.5f;
                    j = v.normalized * f;
                    j.y = Mathf.Max(j.y, -0.35f);
                    cache[key] = j;
                }
                return j;
            }
            Vector3 W(Vector3 v) => center + rot * Vector3.Scale(J(v), scale);
            for (int f = 0; f < 8; f++)
            {
                Vector3 a = baseV[faces[f, 0]], b = baseV[faces[f, 1]], c = baseV[faces[f, 2]];
                Vector3 ab = (a + b) * 0.5f, bc = (b + c) * 0.5f, ca = (c + a) * 0.5f;
                // Winding: outward faces are counter-clockwise when viewed from outside in Unity's left-handed space.
                Tri(W(a), W(ca), W(ab), uv);
                Tri(W(ab), W(bc), W(b), uv);
                Tri(W(ca), W(c), W(bc), uv);
                Tri(W(ab), W(ca), W(bc), uv);
            }
        }

        /// <summary>
        /// Builds the mesh. smoothingAngle > 0 averages normals of coincident vertices whose faces
        /// differ by less than that angle (smooth curves, hard box edges). autoUv projects UVs from
        /// the dominant face axis (1 UV unit = uvScale metres) so surfaces can carry textures.
        /// </summary>
        public Mesh ToMesh(string name = "Procedural", float smoothingAngle = 0f, bool autoUv = false, float uvScale = 1f)
        {
            var m = new Mesh { name = name };
            if (verts.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            var outNormals = normals;
            if (smoothingAngle > 0f)
            {
                outNormals = new List<Vector3>(normals);
                float cos = Mathf.Cos(smoothingAngle * Mathf.Deg2Rad);
                var groups = new Dictionary<Vector3Int, List<int>>();
                for (int i = 0; i < verts.Count; i++)
                {
                    var key = new Vector3Int(Mathf.RoundToInt(verts[i].x * 1000f), Mathf.RoundToInt(verts[i].y * 1000f), Mathf.RoundToInt(verts[i].z * 1000f));
                    if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<int>();
                    list.Add(i);
                }
                foreach (var list in groups.Values)
                {
                    foreach (int i in list)
                    {
                        Vector3 sum = Vector3.zero;
                        foreach (int j in list)
                            if (Vector3.Dot(normals[i], normals[j]) >= cos) sum += normals[j];
                        outNormals[i] = sum.sqrMagnitude > 1e-8f ? sum.normalized : normals[i];
                    }
                }
            }
            var outUvs = uvs;
            if (autoUv)
            {
                outUvs = new List<Vector2>(uvs.Count);
                for (int i = 0; i < verts.Count; i++)
                {
                    var n = normals[i];
                    var p = verts[i] / Mathf.Max(0.001f, uvScale);
                    float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                    outUvs.Add(ay >= ax && ay >= az ? new Vector2(p.x, p.z) : ax >= az ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y));
                }
            }
            m.SetVertices(verts);
            m.SetNormals(outNormals);
            m.SetUVs(0, outUvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            if (autoUv) m.RecalculateTangents();
            return m;
        }

        public void Clear() { verts.Clear(); normals.Clear(); uvs.Clear(); tris.Clear(); }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace SpaceDorr.Combat
{
    /// <summary>
    /// Generator mesh 3D prosedural (icosphere, shockwave ring, impact spikes, debris shard).
    /// </summary>
    public static partial class SpaceshipVFXTextures
    {
        private static Mesh BuildIcosphereMesh(int subdivisions, float radius)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            List<Vector3> verts = new List<Vector3>(650)
            {
                new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized,
                new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
                new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized,
                new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
                new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized,
                new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized
            };

            List<int> tris = new List<int>(4000)
            {
                0, 11, 5,  0, 5, 1,   0, 1, 7,   0, 7, 10,  0, 10, 11,
                1, 5, 9,   5, 11, 4,  11, 10, 2, 10, 7, 6,  7, 1, 8,
                3, 9, 4,   3, 4, 2,   3, 2, 6,   3, 6, 8,   3, 8, 9,
                4, 9, 5,   2, 4, 11,  6, 2, 10,  8, 6, 7,   9, 8, 1
            };

            Dictionary<long, int> midpointCache = new Dictionary<long, int>(1024);

            for (int s = 0; s < subdivisions; s++)
            {
                midpointCache.Clear();
                List<int> nextTris = new List<int>(tris.Count * 4);

                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    int ab = GetIcosphereMidpoint(a, b, verts, midpointCache);
                    int bc = GetIcosphereMidpoint(b, c, verts, midpointCache);
                    int ca = GetIcosphereMidpoint(c, a, verts, midpointCache);

                    nextTris.Add(a);  nextTris.Add(ab); nextTris.Add(ca);
                    nextTris.Add(b);  nextTris.Add(bc); nextTris.Add(ab);
                    nextTris.Add(c);  nextTris.Add(ca); nextTris.Add(bc);
                    nextTris.Add(ab); nextTris.Add(bc); nextTris.Add(ca);
                }

                tris = nextTris;
            }

            // Pastikan seluruh urutan segitiga menghadap keluar
            for (int i = 0; i < tris.Count; i += 3)
            {
                Vector3 va = verts[tris[i]];
                Vector3 vb = verts[tris[i + 1]];
                Vector3 vc = verts[tris[i + 2]];
                if (Vector3.Dot(Vector3.Cross(vb - va, vc - va), va + vb + vc) < 0f)
                {
                    int tmp = tris[i + 1];
                    tris[i + 1] = tris[i + 2];
                    tris[i + 2] = tmp;
                }
            }

            Vector3[] finalVerts = new Vector3[verts.Count];
            Vector3[] finalNormals = new Vector3[verts.Count];
            Vector2[] finalUvs = new Vector2[verts.Count];
            Color[] finalColors = new Color[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 dir = verts[i].normalized;
                finalVerts[i] = dir * radius;
                finalNormals[i] = dir;
                finalUvs[i] = new Vector2(0.5f + Mathf.Atan2(dir.z, dir.x) / (2f * Mathf.PI), 0.5f + Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) / Mathf.PI);
                finalColors[i] = Color.white;
            }

            Mesh mesh = new Mesh { name = "VFX_AnimeIcosphere", vertices = finalVerts, normals = finalNormals, uv = finalUvs, colors = finalColors, triangles = tris.ToArray() };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static int GetIcosphereMidpoint(int i1, int i2, List<Vector3> verts, Dictionary<long, int> cache)
        {
            long low = i1 < i2 ? i1 : i2;
            long high = i1 < i2 ? i2 : i1;
            long key = (low << 32) | (high & 0xFFFFFFFFL);
            if (cache.TryGetValue(key, out int existing)) return existing;

            int idx = verts.Count;
            verts.Add((verts[i1] + verts[i2]).normalized);
            cache[key] = idx;
            return idx;
        }

        private static Mesh BuildShockwaveRingMesh(int segments, float innerRadius, float outerRadius)
        {
            int ringVerts = segments + 1;
            Vector3[] verts = new Vector3[ringVerts * 2];
            Vector2[] uvs = new Vector2[ringVerts * 2];
            Color[] cols = new Color[ringVerts * 2];
            int[] tris = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float angle = u * Mathf.PI * 2f;
                float cx = Mathf.Cos(angle);
                float sz = Mathf.Sin(angle);

                verts[i] = new Vector3(cx * innerRadius, 0f, sz * innerRadius);
                uvs[i] = new Vector2(u, 0f);
                cols[i] = Color.white;

                verts[ringVerts + i] = new Vector3(cx * outerRadius, 0f, sz * outerRadius);
                uvs[ringVerts + i] = new Vector2(u, 1f);
                cols[ringVerts + i] = Color.white;
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int a = i, b = i + 1, c = ringVerts + i, d = ringVerts + i + 1;
                tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
            }

            Mesh mesh = new Mesh { name = "VFX_ShockwaveRing3D", vertices = verts, uv = uvs, colors = cols, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildImpactSpikesMesh()
        {
            const int k_SpikeCount = 18;
            List<Vector3> verts = new List<Vector3>(k_SpikeCount * 6);
            List<Vector2> uvs = new List<Vector2>(k_SpikeCount * 6);
            List<Color> cols = new List<Color>(k_SpikeCount * 6);
            List<int> tris = new List<int>(k_SpikeCount * 24);

            const float k_GoldenAngle = 2.3999632f;
            Color coreCol = new Color(1.0f, 0.96f, 1.0f, 1.0f);
            Color midCol = new Color(1.0f, 0.36f, 0.96f, 0.85f);
            Color tipCol = new Color(0.90f, 0.15f, 1.0f, 0.0f);

            for (int i = 0; i < k_SpikeCount; i++)
            {
                float y = 1f - ((i + 0.5f) / k_SpikeCount) * 2f;
                float r = Mathf.Sqrt(Mathf.Max(0.001f, 1f - y * y));
                float theta = i * k_GoldenAngle;
                Vector3 dir = new Vector3(Mathf.Cos(theta) * r, y, Mathf.Sin(theta) * r).normalized;

                Vector3 upRef = Mathf.Abs(dir.y) < 0.9f ? Vector3.up : Vector3.right;
                Vector3 right = Vector3.Cross(upRef, dir).normalized;
                Vector3 forward = Vector3.Cross(dir, right).normalized;

                float length = (i % 3 == 0) ? 1.38f : ((i % 3 == 1) ? 0.96f : 0.72f);
                float halfWidth = (i % 3 == 0) ? 0.088f : 0.068f;
                Vector3 shoulderCenter = dir * (length * 0.20f);

                int baseIdx = verts.Count;
                verts.Add(Vector3.zero);
                uvs.Add(new Vector2(0.5f, 0.5f));
                cols.Add(coreCol);

                verts.Add(shoulderCenter + right * halfWidth);
                verts.Add(shoulderCenter + forward * halfWidth);
                verts.Add(shoulderCenter - right * halfWidth);
                verts.Add(shoulderCenter - forward * halfWidth);
                for (int k = 0; k < 4; k++)
                {
                    uvs.Add(new Vector2(0.5f, 0.5f));
                    cols.Add(midCol);
                }

                verts.Add(dir * length);
                uvs.Add(new Vector2(0.5f, 0.5f));
                cols.Add(tipCol);

                for (int k = 0; k < 4; k++)
                {
                    int s0 = baseIdx + 1 + k;
                    int s1 = baseIdx + 1 + ((k + 1) % 4);
                    int tip = baseIdx + 5;
                    tris.Add(baseIdx); tris.Add(s1); tris.Add(s0);
                    tris.Add(s0); tris.Add(s1); tris.Add(tip);
                }
            }

            Mesh mesh = new Mesh { name = "VFX_AnimeImpactSpikes3D", vertices = verts.ToArray(), uv = uvs.ToArray(), colors = cols.ToArray(), triangles = tris.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildDebrisShardMesh()
        {
            Vector3[] pts = new Vector3[]
            {
                new Vector3( 0.00f,  0.14f,  0.58f),
                new Vector3(-0.46f,  0.08f,  0.05f),
                new Vector3( 0.42f,  0.16f, -0.06f),
                new Vector3( 0.08f,  0.22f, -0.48f),
                new Vector3(-0.24f, -0.18f, -0.34f),
                new Vector3( 0.26f, -0.15f,  0.12f)
            };

            int[] idx = new int[]
            {
                0, 1, 2,  1, 3, 2,  0, 2, 5,  2, 3, 5,
                0, 5, 4,  0, 4, 1,  1, 4, 3,  3, 4, 5
            };

            Vector3[] verts = new Vector3[idx.Length];
            Vector3[] normals = new Vector3[idx.Length];
            Color[] cols = new Color[idx.Length];
            int[] tris = new int[idx.Length];

            for (int i = 0; i < idx.Length; i += 3)
            {
                Vector3 a = pts[idx[i]];
                Vector3 b = pts[idx[i + 1]];
                Vector3 c = pts[idx[i + 2]];

                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, a + b + c) < 0f)
                {
                    Vector3 tmp = b;
                    b = c;
                    c = tmp;
                    n = -n;
                }
                n.Normalize();

                verts[i] = a;     normals[i] = n;     cols[i] = Color.white; tris[i] = i;
                verts[i + 1] = b; normals[i + 1] = n; cols[i + 1] = Color.white; tris[i + 1] = i + 1;
                verts[i + 2] = c; normals[i + 2] = n; cols[i + 2] = Color.white; tris[i + 2] = i + 2;
            }

            Mesh mesh = new Mesh { name = "VFX_ShipDebrisShard", vertices = verts, normals = normals, colors = cols, triangles = tris };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

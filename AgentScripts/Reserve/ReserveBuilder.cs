using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

/// One-shot builder for the nature reserve (terrain shape, layers, trails, water meshes, foliage).
/// Run each stage with: unity command script run --file AgentScripts/Reserve/ReserveBuilder.cs --entry ReserveBuilder.Heights
/// The original stages use the terrain snapshot (see Snapshot.cs). TownVegetation adds to the live terrain.
public static class ReserveBuilder
{
    private const string Scratch = "/tmp/claude-1000/s/299732456749/scratchpad/";
    private const string Snap = Scratch + "snap/";
    private const int N = 1025;
    private const float Size = 600f;
    private const float Cell = Size / (N - 1);
    private const float HMax = 60f;

    // ---- water levels
    private const float ReservoirY = 28.0f;
    private const float CrestY = 30.5f;
    private const float OceanY = 12.0f;

    // ---- city mask for the original reserve stages: rectangle plus a feather
    private const float CityX0 = 400f, CityX1 = 700f, CityZ0 = 130f, CityZ1 = 330f, CityFeather = 20f;

    // ---- layout (world X, Z in metres)
    private static readonly Vector2 Gate = new Vector2(405f, 238f);

    // old waters that are healed before the new ones are cut
    private static readonly Vector2[] OldRiver =
    {
        new Vector2(193, 252), new Vector2(170, 218), new Vector2(204, 164), new Vector2(185, 122), new Vector2(192, 98)
    };
    private static readonly Vector2 OldLake = new Vector2(200, 290);

    // mountain ridges: x, z, crest height, sigma
    private static readonly Vector4[] PassRidge =
    {
        new Vector4(306, 200, 42, 30), new Vector4(318, 226, 48, 32), new Vector4(324, 248, 47, 30),
        new Vector4(326, 264, 43, 28), new Vector4(330, 286, 49, 32), new Vector4(338, 318, 55, 38),
        new Vector4(348, 352, 54, 38), new Vector4(358, 386, 48, 40)
    };
    private static readonly Vector4[] RimRidge =
    {
        new Vector4(120, 232, 33, 26), new Vector4(104, 268, 36, 28), new Vector4(104, 312, 38, 30),
        new Vector4(126, 358, 40, 32), new Vector4(168, 392, 40, 34)
    };

    // reservoir lobes: x, z, rx, rz, rotation (deg)
    private static readonly float[][] Lobes =
    {
        new float[] { 195, 297, 58, 44, 15 },
        new float[] { 160, 338, 34, 17, 52 },
        new float[] { 238, 334, 30, 15, -38 },
        new float[] { 197, 272, 44, 13, 0 }
    };

    // dam crest, east abutment to west abutment (bowed upstream = +Z)
    private static readonly Vector2[] DamCrest =
    {
        new Vector2(254, 251), new Vector2(232, 256), new Vector2(205, 258), new Vector2(178, 258),
        new Vector2(152, 256), new Vector2(128, 252)
    };

    // spillway lip, chute and river, then the sea. Index of the chute end is ChuteEndIndex.
    private static readonly Vector2[] WaterPath =
    {
        new Vector2(200, 266), new Vector2(200, 250), new Vector2(200, 236), new Vector2(200, 222),
        new Vector2(198, 210), new Vector2(188, 198), new Vector2(182, 184), new Vector2(194, 172),
        new Vector2(204, 156), new Vector2(198, 138), new Vector2(184, 124), new Vector2(180, 110),
        new Vector2(188, 98), new Vector2(192, 84), new Vector2(192, 62)
    };
    private const int ChuteEndIndex = 4;

    // ------------------------------------------------------------------------------------------------
    // entry points

    /// Computes the new heightmap from the snapshot. With apply=true it is written to the terrain.
    public static string Heights(bool apply)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var h0 = LoadHeights();
        var h = (float[,])h0.Clone();
        var log = new System.Text.StringBuilder();

        var valleyFloor = Blur(h0, 20);
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                valleyFloor[j, i] -= 0.3f;
            }
        }

        Heal(h);
        Diag("heal", h, h0, log);
        Ridges(h);
        Diag("ridges", h, h0, log);
        var sdf = BasinSdf();
        Basin(h, sdf);
        Diag("basin", h, h0, log);
        Dam(h, valleyFloor);
        Diag("dam", h, h0, log);
        var water = Rivers(h, log);
        Diag("river", h, h0, log);
        Dunes(h, water);
        Smooth(h);
        MouthBar(h, water);
        Trails(h, water, sdf, log);
        SaveTrails(Scratch + "trails.txt");

        // the city is never touched
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                float w = EditWeight(i * Cell, j * Cell);
                h[j, i] = w <= 0f ? h0[j, i] : Mathf.Lerp(h0[j, i], h[j, i], w);
            }
        }

        SaveFloats(Scratch + "design.f32", h);
        water.Save(Scratch + "water.txt");
        Render(h, water, Scratch + "prev_full.png", 0, 0, Size, 1024, false);
        Render(h, water, Scratch + "prev_slope.png", 0, 0, Size, 1024, true);

        if (apply)
        {
            var t = Terrain.activeTerrain;
            var td = t.terrainData;
            var norm = new float[N, N];
            for (int j = 0; j < N; j++)
            {
                for (int i = 0; i < N; i++)
                {
                    norm[j, i] = h[j, i] / HMax;
                }
            }

            Undo.RegisterCompleteObjectUndo(td, "Reserve heights");
            td.SetHeights(0, 0, norm);
            t.heightmapPixelError = 2f;
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssetIfDirty(td);
        }

        return log + "done in " + sw.ElapsedMilliseconds + " ms, applied=" + apply;
    }

    /// Re-renders previews from the last computed design (cheap). mode: 0 shaded, 1 slope.
    public static string Preview(string name, float x0, float z0, float size, int mode)
    {
        var h = LoadFloats(Scratch + "design.f32");
        var water = WaterInfo.Load(Scratch + "water.txt");
        Render(h, water, Scratch + name + ".png", x0, z0, size, 1024, mode == 1);
        return "ok";
    }

    private static void Diag(string stage, float[,] h, float[,] h0, System.Text.StringBuilder log)
    {
        float max = 0f;
        int mi = 0, mj = 0, over45 = 0;
        for (int j = 1; j < N - 1; j++)
        {
            for (int i = 1; i < N - 1; i++)
            {
                float dx = (h[j, i + 1] - h[j, i - 1]) / (2f * Cell), dz = (h[j + 1, i] - h[j - 1, i]) / (2f * Cell);
                float sl = Mathf.Sqrt(dx * dx + dz * dz);
                if (sl > 1f)
                {
                    over45++;
                }

                if (sl > max)
                {
                    max = sl;
                    mi = i;
                    mj = j;
                }
            }
        }

 log.AppendLine("   probe " + stage + " z226=" + Samp(h, 137f, 226f).ToString("F1") + " z228=" + Samp(h, 137f, 228f).ToString("F1"));
        log.AppendLine(stage + ": max slope " + (Mathf.Atan(max) * Mathf.Rad2Deg).ToString("F0") + " deg at (" + (mi * Cell).ToString("F0") +
                       "," + (mj * Cell).ToString("F0") + ") cells>45deg=" + over45);
    }

    // ------------------------------------------------------------------------------------------------
    // helpers

    private static float Sm(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    private static float[,] LoadHeights()
    {
        var b = File.ReadAllBytes(Snap + "heights.f32");
        var f = new float[N, N];
        Buffer.BlockCopy(b, 0, f, 0, b.Length);
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                f[j, i] *= HMax;
            }
        }

        return f;
    }

    private static void SaveFloats(string path, float[,] a)
    {
        var b = new byte[a.Length * 4];
        Buffer.BlockCopy(a, 0, b, 0, b.Length);
        File.WriteAllBytes(path, b);
    }

    private static float[,] LoadFloats(string path)
    {
        var b = File.ReadAllBytes(path);
        var f = new float[N, N];
        Buffer.BlockCopy(b, 0, f, 0, b.Length);
        return f;
    }

    private static float Samp(float[,] a, float x, float z)
    {
        float fx = Mathf.Clamp(x / Cell, 0f, N - 1.001f);
        float fz = Mathf.Clamp(z / Cell, 0f, N - 1.001f);
        int i = (int)fx, j = (int)fz;
        float tx = fx - i, tz = fz - j;
        float a0 = a[j, i] + (a[j, i + 1] - a[j, i]) * tx;
        float a1 = a[j + 1, i] + (a[j + 1, i + 1] - a[j + 1, i]) * tx;
        return a0 + (a1 - a0) * tz;
    }

    private static float[,] Blur(float[,] src, int r, int passes = 2)
    {
        var a = (float[,])src.Clone();
        var tmp = new float[N, N];
        var pre = new double[N + 1];
        for (int p = 0; p < passes; p++)
        {
            for (int j = 0; j < N; j++)
            {
                pre[0] = 0;
                for (int i = 0; i < N; i++)
                {
                    pre[i + 1] = pre[i] + a[j, i];
                }

                for (int i = 0; i < N; i++)
                {
                    int lo = Mathf.Max(0, i - r), hi = Mathf.Min(N - 1, i + r);
                    tmp[j, i] = (float)((pre[hi + 1] - pre[lo]) / (hi - lo + 1));
                }
            }

            for (int i = 0; i < N; i++)
            {
                pre[0] = 0;
                for (int j = 0; j < N; j++)
                {
                    pre[j + 1] = pre[j] + tmp[j, i];
                }

                for (int j = 0; j < N; j++)
                {
                    int lo = Mathf.Max(0, j - r), hi = Mathf.Min(N - 1, j + r);
                    a[j, i] = (float)((pre[hi + 1] - pre[lo]) / (hi - lo + 1));
                }
            }
        }

        return a;
    }

    // ---- noise
    private static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0xFFFFFF;
        }
    }

    private static float VNoise(float x, float y, int seed)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float tx = x - xi, ty = y - yi;
        tx = tx * tx * (3f - 2f * tx);
        ty = ty * ty * (3f - 2f * ty);
        float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed), c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
    }

    private static float Fbm(float x, float y, int seed, int oct = 4)
    {
        float amp = 0.5f, f = 1f, s = 0f, n = 0f;
        for (int i = 0; i < oct; i++)
        {
            s += amp * VNoise(x * f, y * f, seed + i * 17);
            n += amp;
            amp *= 0.5f;
            f *= 2.03f;
        }

        return s / n;
    }

    private static float Ridged(float x, float y, int seed, int oct = 4)
    {
        float amp = 0.5f, f = 1f, s = 0f, n = 0f;
        for (int i = 0; i < oct; i++)
        {
            float v = 1f - Mathf.Abs(2f * VNoise(x * f, y * f, seed + i * 31) - 1f);
            s += amp * v * v;
            n += amp;
            amp *= 0.5f;
            f *= 2.1f;
        }

        return s / n;
    }

    // ---- city mask: 0 inside the rectangle, 1 beyond the feather
    private static float EditWeight(float x, float z)
    {
        float dx = Mathf.Max(CityX0 - x, 0f, x - CityX1);
        float dz = Mathf.Max(CityZ0 - z, 0f, z - CityZ1);
        float d = Mathf.Sqrt(dx * dx + dz * dz);
        if (x >= CityX0 && x <= CityX1 && z >= CityZ0 && z <= CityZ1)
        {
            return 0f;
        }

        return Sm(0f, CityFeather, d);
    }

    // ---- polyline with attributes, resampled every metre
    private sealed class Poly
    {
        public Vector2[] P;
        public float[] S;
        public float[] A;
        public float[] B;
        public float Len;
        public float Step;

        public static Poly Make(Vector2[] c, float[] a = null, float[] b = null, float step = 1f)
        {
            var pts = new List<Vector2>();
            var aa = new List<float>();
            var bb = new List<float>();
            for (int seg = 0; seg < c.Length - 1; seg++)
            {
                Vector2 p0 = c[Mathf.Max(seg - 1, 0)], p1 = c[seg], p2 = c[seg + 1], p3 = c[Mathf.Min(seg + 2, c.Length - 1)];
                int steps = Mathf.Max(4, Mathf.CeilToInt((p2 - p1).magnitude / 0.5f));
                for (int k = 0; k < steps; k++)
                {
                    float t = k / (float)steps;
                    pts.Add(CatmullRom(p0, p1, p2, p3, t));
                    aa.Add(a == null ? 0f : Mathf.Lerp(a[seg], a[seg + 1], t));
                    bb.Add(b == null ? 0f : Mathf.Lerp(b[seg], b[seg + 1], t));
                }
            }

            pts.Add(c[c.Length - 1]);
            aa.Add(a == null ? 0f : a[c.Length - 1]);
            bb.Add(b == null ? 0f : b[c.Length - 1]);

            var cum = new float[pts.Count];
            for (int i = 1; i < pts.Count; i++)
            {
                cum[i] = cum[i - 1] + (pts[i] - pts[i - 1]).magnitude;
            }

            float len = cum[cum.Length - 1];
            int n = Mathf.Max(2, Mathf.RoundToInt(len / step) + 1);
            var poly = new Poly { P = new Vector2[n], S = new float[n], A = new float[n], B = new float[n], Len = len, Step = len / (n - 1) };
            int ptr = 0;
            for (int i = 0; i < n; i++)
            {
                float s = i * poly.Step;
                while (ptr < cum.Length - 2 && cum[ptr + 1] < s)
                {
                    ptr++;
                }

                float seglen = Mathf.Max(1e-4f, cum[ptr + 1] - cum[ptr]);
                float t = Mathf.Clamp01((s - cum[ptr]) / seglen);
                poly.P[i] = Vector2.Lerp(pts[ptr], pts[ptr + 1], t);
                poly.A[i] = Mathf.Lerp(aa[ptr], aa[ptr + 1], t);
                poly.B[i] = Mathf.Lerp(bb[ptr], bb[ptr + 1], t);
                poly.S[i] = s;
            }

            return poly;
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private int Idx(float s, out float t)
        {
            float f = Mathf.Clamp(s / Step, 0f, P.Length - 1.0001f);
            int i = (int)f;
            t = f - i;
            return i;
        }

        public Vector2 Pos(float s)
        {
            int i = Idx(s, out float t);
            return Vector2.Lerp(P[i], P[i + 1], t);
        }

        public Vector2 Tan(float s)
        {
            int i = Idx(s, out float t);
            return (P[i + 1] - P[i]).normalized;
        }

        public float AttrA(float s)
        {
            int i = Idx(s, out float t);
            return Mathf.Lerp(A[i], A[i + 1], t);
        }

        public float AttrB(float s)
        {
            int i = Idx(s, out float t);
            return Mathf.Lerp(B[i], B[i + 1], t);
        }

        /// Distance (metres) and arc-length parameter of the nearest point, for every cell within radius.
        public void Field(float radius, out float[,] dist, out float[,] par)
        {
            var d2 = new float[N, N];
            par = new float[N, N];
            for (int j = 0; j < N; j++)
            {
                for (int i = 0; i < N; i++)
                {
                    d2[j, i] = 1e12f;
                }
            }

            float r2 = radius * radius;
            for (int k = 0; k < P.Length - 1; k++)
            {
                Vector2 a = P[k], b = P[k + 1], seg = b - a;
                float l2 = Mathf.Max(seg.sqrMagnitude, 1e-6f), l = Mathf.Sqrt(l2);
                int i0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - radius) / Cell));
                int i1 = Mathf.Min(N - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + radius) / Cell));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - radius) / Cell));
                int j1 = Mathf.Min(N - 1, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + radius) / Cell));
                for (int j = j0; j <= j1; j++)
                {
                    float pz = j * Cell;
                    for (int i = i0; i <= i1; i++)
                    {
                        float px = i * Cell;
                        float t = Mathf.Clamp01(((px - a.x) * seg.x + (pz - a.y) * seg.y) / l2);
                        float qx = a.x + seg.x * t - px, qz = a.y + seg.y * t - pz;
                        float dd = qx * qx + qz * qz;
                        if (dd < d2[j, i] && dd <= r2)
                        {
                            d2[j, i] = dd;
                            par[j, i] = S[k] + t * l;
                        }
                    }
                }
            }

            dist = d2;
            for (int j = 0; j < N; j++)
            {
                for (int i = 0; i < N; i++)
                {
                    dist[j, i] = d2[j, i] >= 1e11f ? 1e6f : Mathf.Sqrt(d2[j, i]);
                }
            }
        }
    }

    // ------------------------------------------------------------------------------------------------
    // stage ops

    /// Fills in the old river gully and the old crater lake by relaxing the surface between their rims.
    private static void Heal(float[,] h)
    {
        var old = Poly.Make(OldRiver);
        old.Field(14f, out var dist, out _);
        var mask = new bool[N, N];
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                float x = i * Cell, z = j * Cell;
                bool river = dist[j, i] < 12.5f && z > 99f;
                bool lake = (new Vector2(x, z) - OldLake).sqrMagnitude < 54f * 54f;
                mask[j, i] = (river || lake) && EditWeight(x, z) > 0.99f;
            }
        }

        // start from a sensible guess (a blurred surface without the holes), then relax
        var guess = (float[,])h.Clone();
        for (int j = 1; j < N - 1; j++)
        {
            for (int i = 1; i < N - 1; i++)
            {
                if (mask[j, i])
                {
                    float x = i * Cell, z = j * Cell;
                    float lakeD = (new Vector2(x, z) - OldLake).magnitude;
                    guess[j, i] = lakeD < 54f ? 30f : h[j, i] + 3f;
                }
            }
        }

        h = guess;
        const float omega = 1.88f;
        for (int it = 0; it < 1600; it++)
        {
            for (int j = 1; j < N - 1; j++)
            {
                for (int i = 1; i < N - 1; i++)
                {
                    if (!mask[j, i])
                    {
                        continue;
                    }

                    float avg = 0.25f * (h[j, i - 1] + h[j, i + 1] + h[j - 1, i] + h[j + 1, i]);
                    h[j, i] += omega * (avg - h[j, i]);
                }
            }
        }

        // the caller's array is the guess array; copy back
        _healed = h;
    }

    private static float[,] _healed;

    private static void Ridges(float[,] h)
    {
        if (_healed != null)
        {
            Array.Copy(_healed, h, h.Length);
        }

        var smooth = Blur(h, 40);
        var uplift = new float[N, N];
        foreach (var ridge in new[] { PassRidge, RimRidge })
        {
            var ctrl = new Vector2[ridge.Length];
            var crest = new float[ridge.Length];
            var sig = new float[ridge.Length];
            for (int k = 0; k < ridge.Length; k++)
            {
                ctrl[k] = new Vector2(ridge[k].x, ridge[k].y);
                crest[k] = ridge[k].z;
                sig[k] = ridge[k].w;
            }

            // a chain of round peaks every 8 m, joined with max(): continuous, unlike nearest-point lookups
            var poly = Poly.Make(ctrl, crest, sig, 8f);
            for (int k = 0; k < poly.P.Length; k++)
            {
                Vector2 q = poly.P[k];
                float up = Mathf.Max(0f, poly.A[k] - Samp(smooth, q.x, q.y));
                float sg = poly.B[k];
                float reach = sg * 2.6f;
                int i0 = Mathf.Max(0, Mathf.FloorToInt((q.x - reach) / Cell)), i1 = Mathf.Min(N - 1, Mathf.CeilToInt((q.x + reach) / Cell));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((q.y - reach) / Cell)), j1 = Mathf.Min(N - 1, Mathf.CeilToInt((q.y + reach) / Cell));
                for (int j = j0; j <= j1; j++)
                {
                    float z = j * Cell;
                    for (int i = i0; i <= i1; i++)
                    {
                        float x = i * Cell;
                        float dx = x - q.x, dz = z - q.y;
                        float g = Mathf.Exp(-(dx * dx + dz * dz) / (sg * sg));
                        float crag = (Ridged(x * 0.022f, z * 0.022f, 3, 3) - 0.4f) * 3.2f * Mathf.Pow(g, 0.7f) * Mathf.Min(1f, up / 12f);
                        float u = up * g + crag;
                        if (u > uplift[j, i])
                        {
                            uplift[j, i] = u;
                        }
                    }
                }
            }
        }

        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                h[j, i] += uplift[j, i];
            }
        }
    }

    private static float Ellipse(float x, float z, float[] e)
    {
        float c = Mathf.Cos(e[4] * Mathf.Deg2Rad), s = Mathf.Sin(e[4] * Mathf.Deg2Rad);
        float dx = x - e[0], dz = z - e[1];
        float px = dx * c + dz * s, pz = -dx * s + dz * c;
        float qx = px / e[2], qz = pz / e[3];
        float k0 = Mathf.Sqrt(qx * qx + qz * qz);
        float k1 = Mathf.Sqrt(qx * qx / (e[2] * e[2]) + qz * qz / (e[3] * e[3]));
        if (k1 < 1e-6f)
        {
            return -Mathf.Min(e[2], e[3]);
        }

        return k0 * (k0 - 1f) / k1;
    }

    private static float SMin(float a, float b, float k)
    {
        float hh = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
        return Mathf.Min(a, b) - hh * hh * k * 0.25f;
    }

    private static float BasinSdfAt(float x, float z)
    {
        float d = Ellipse(x, z, Lobes[0]);
        for (int k = 1; k < Lobes.Length; k++)
        {
            d = SMin(d, Ellipse(x, z, Lobes[k]), 16f);
        }

        return d + (Fbm(x * 0.028f, z * 0.028f, 11) - 0.5f) * 14f;
    }

    public static float[,] BasinSdf()
    {
        var sdf = new float[N, N];
        for (int j = 0; j < N; j++)
        {
            float z = j * Cell;
            for (int i = 0; i < N; i++)
            {
                float x = i * Cell;
                sdf[j, i] = (x < 60f || x > 360f || z < 200f || z > 460f) ? 999f : BasinSdfAt(x, z);
            }
        }

        return sdf;
    }

    private static void Basin(float[,] h, float[,] sdf)
    {
        const float shoreW = 52f;
        for (int j = 0; j < N; j++)
        {
            float z = j * Cell;
            for (int i = 0; i < N; i++)
            {
                float d = sdf[j, i];
                if (d > shoreW)
                {
                    continue;
                }

                float x = i * Cell;
                if (d <= 0f)
                {
                    float u = -d;
                    float depth = 0.13f * Mathf.Min(u, 5.5f) + 7.2f * Sm(4f, 36f, u);
                    float bed = ReservoirY - depth + (Fbm(x * 0.09f, z * 0.09f, 5) - 0.5f) * 0.5f * Sm(2f, 10f, u);
                    h[j, i] = Mathf.Min(bed, ReservoirY - 0.02f);
                }
                else
                {
                    float slope = Mathf.Lerp(0.16f, 0.5f, Sm(0.25f, 0.75f, Fbm(x * 0.02f, z * 0.02f, 5)));
                    float target = ReservoirY + 0.1f + slope * d;
                    float w = Mathf.Pow(Sm(0f, shoreW, d), 1.4f);
                    float influence = (1f - w) * Sm(238f, 252f, z);
                    h[j, i] = Mathf.Lerp(h[j, i], Mathf.Lerp(target, h[j, i], w), influence);
                }
            }
        }
    }

    private static void Dam(float[,] h, float[,] valleyFloor)
    {
        var crest = Poly.Make(DamCrest);
        crest.Field(60f, out var dist, out var par);
        const float halfW = 2.8f;
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                float d = dist[j, i];
                if (d > 55f)
                {
                    continue;
                }

                float x = i * Cell, z = j * Cell;
                float s = par[j, i];
                Vector2 q = crest.Pos(s), t = crest.Tan(s);
                Vector2 n = new Vector2(-t.y, t.x);
                float c = Vector2.Dot(new Vector2(x, z) - q, n);
                float run = Mathf.Max(0f, d - halfW);
                float slope = c >= 0f ? 2.5f : 2.8f;
                float crestH = CrestY + (Fbm(s * 0.05f, 3f, 21) - 0.5f) * 0.2f;
                float e = crestH - run / slope + (Fbm(x * 0.07f, z * 0.07f, 9) - 0.5f) * 0.5f * Sm(halfW, halfW + 6f, d);
                if (e > h[j, i])
                {
                    h[j, i] = e;
                }
                else if (c > halfW && d < 48f)
                {
                    // in the valley the downstream face runs on down to the valley floor instead of ending on a terrace
                    float valley = (1f - Sm(28f, 62f, Mathf.Abs(x - 200f))) * (1f - Sm(34f, 48f, d));
                    float lowered = Mathf.Max(valleyFloor[j, i], Mathf.Min(h[j, i], e));
                    h[j, i] = Mathf.Lerp(h[j, i], lowered, valley * Sm(halfW, halfW + 6f, d));
                }
            }
        }
    }

    public sealed class WaterInfo
    {
        public float[,] Level = new float[N, N]; // NaN where none
        public List<string> Notes = new List<string>();
        public Vector2 FordPos;

        public void Save(string path)
        {
            var b = new byte[Level.Length * 4];
            Buffer.BlockCopy(Level, 0, b, 0, b.Length);
            File.WriteAllBytes(path + ".lvl", b);
            File.WriteAllLines(path, new[] { FordPos.x + " " + FordPos.y });
        }

        public static WaterInfo Load(string path)
        {
            var w = new WaterInfo();
            var b = File.ReadAllBytes(path + ".lvl");
            Buffer.BlockCopy(b, 0, w.Level, 0, b.Length);
            var l = File.ReadAllLines(path)[0].Split(' ');
            w.FordPos = new Vector2(float.Parse(l[0]), float.Parse(l[1]));
            return w;
        }
    }

    private sealed class TrailDef
    {
        public string Name;
        public Vector2 A, B;
        public float MaxGrade, OptGrade, HalfW;
        public List<Vector2> Via = new List<Vector2>();
    }

    private static List<TrailDef> TrailDefs(WaterInfo water)
    {
        var defs = new List<TrailDef>();
        defs.Add(new TrailDef { Name = "pass", A = new Vector2(402, 238), B = new Vector2(252, 254), MaxGrade = 0.15f, OptGrade = 0.09f, HalfW = 1.7f, Via = { new Vector2(326, 264) } });
        defs.Add(new TrailDef { Name = "river", A = new Vector2(398, 232), B = water.FordPos + new Vector2(11, 0), MaxGrade = 0.12f, OptGrade = 0.08f, HalfW = 1.6f });
        defs.Add(new TrailDef { Name = "coast", A = new Vector2(398, 228), B = new Vector2(380, 122), MaxGrade = 0.12f, OptGrade = 0.08f, HalfW = 1.6f });
        defs.Add(new TrailDef { Name = "beach", A = new Vector2(380, 122), B = new Vector2(212, 118), MaxGrade = 0.12f, OptGrade = 0.08f, HalfW = 1.5f });
        defs.Add(new TrailDef { Name = "westbank", A = water.FordPos + new Vector2(-11, 0), B = new Vector2(150, 215), MaxGrade = 0.14f, OptGrade = 0.09f, HalfW = 1.5f });
        return defs;
    }

    private static void SaveTrails(string path)
    {
        var lines = new List<string>();
        for (int k = 0; k < _trailPolys.Length; k++)
        {
            var pts = new List<string>();
            var p = _trailPolys[k];
            for (int i = 0; i < p.P.Length; i += 2)
            {
                pts.Add(p.P[i].x.ToString("F2") + "," + p.P[i].y.ToString("F2"));
            }

            lines.Add(_trailNames[k] + "|" + _trailPolys[k].A[0].ToString("F2") + "|" + string.Join(";", pts));
        }

        File.WriteAllLines(path, lines);
    }

    private static Poly[] LoadTrails(out string[] names)
    {
        var polys = new List<Poly>();
        var nm = new List<string>();
        foreach (var line in File.ReadAllLines(Scratch + "trails.txt"))
        {
            var parts = line.Split('|');
            var pts = new List<Vector2>();
            foreach (var pt in parts[2].Split(';'))
            {
                var xy = pt.Split(',');
                pts.Add(new Vector2(float.Parse(xy[0]), float.Parse(xy[1])));
            }

            var poly = Poly.Make(pts.ToArray());
            poly.A = new float[poly.P.Length];
            for (int k = 0; k < poly.A.Length; k++)
            {
                poly.A[k] = float.Parse(parts[1]);
            }

            polys.Add(poly);
            nm.Add(parts[0]);
        }

        names = nm.ToArray();
        return polys.ToArray();
    }

    private static Poly[] _trailPolys;
    private static string[] _trailNames;

    private static void Trails(float[,] h, WaterInfo water, float[,] sdf, System.Text.StringBuilder log)
    {
        var defs = TrailDefs(water);
        var polys = new List<Poly>();
        var names = new List<string>();
        foreach (var d in defs)
        {
            var pts = new List<Vector2>();
            Vector2 from = d.A;
            var stops = new List<Vector2>(d.Via) { d.B };
            bool ok = true;
            foreach (var to in stops)
            {
                var leg = AStar(h, water, sdf, from, to, d.MaxGrade, d.OptGrade);
                if (leg == null)
                {
                    log.AppendLine("trail " + d.Name + ": NO PATH " + from + " -> " + to);
                    ok = false;
                    break;
                }

                if (pts.Count > 0)
                {
                    leg.RemoveAt(0);
                }

                pts.AddRange(leg);
                from = to;
            }

            if (!ok || pts.Count < 2)
            {
                continue;
            }

            var poly = Poly.Make(pts.ToArray());
            poly.A = new float[poly.P.Length];
            for (int k = 0; k < poly.A.Length; k++)
            {
                poly.A[k] = d.HalfW;
            }

            GradeTrail(h, water, sdf, poly, d.HalfW, d.MaxGrade, log, d.Name);
            polys.Add(poly);
            names.Add(d.Name);
        }

        _trailPolys = polys.ToArray();
        _trailNames = names.ToArray();
    }

    private static void GradeTrail(float[,] h, WaterInfo water, float[,] sdf, Poly t, float halfW, float gmax, System.Text.StringBuilder log, string name)
    {
        int n = t.P.Length;
        float step = t.Step;
        var ground = new float[n];
        for (int k = 0; k < n; k++)
        {
            ground[k] = Samp(h, t.P[k].x, t.P[k].y);
        }

        var hs = (float[])ground.Clone();
        for (int pass = 0; pass < 2; pass++)
        {
            var c = (float[])hs.Clone();
            for (int k = 0; k < n; k++)
            {
                float sum = 0f;
                int cnt = 0;
                for (int q = -7; q <= 7; q++)
                {
                    sum += c[Mathf.Clamp(k + q, 0, n - 1)];
                    cnt++;
                }

                hs[k] = sum / cnt;
            }
        }

        var p = (float[])hs.Clone();
        float g = gmax * 0.9f * step;
        float a0 = ground[0], a1 = ground[n - 1];
        for (int it = 0; it < 6; it++)
        {
            for (int k = 1; k < n; k++)
            {
                p[k] = Mathf.Clamp(p[k], p[k - 1] - g, p[k - 1] + g);
            }

            for (int k = n - 2; k >= 0; k--)
            {
                p[k] = Mathf.Clamp(p[k], p[k + 1] - g, p[k + 1] + g);
            }
        }

        // keep both ends on the existing ground
        float maxDev = 0f, maxGrade = 0f;
        for (int k = 0; k < n; k++)
        {
            float lo = Mathf.Max(a0 - g * k, a1 - g * (n - 1 - k));
            float hi = Mathf.Min(a0 + g * k, a1 + g * (n - 1 - k));
            p[k] = lo <= hi ? Mathf.Clamp(p[k], lo, hi) : 0.5f * (lo + hi);
            maxDev = Mathf.Max(maxDev, Mathf.Abs(p[k] - ground[k]));
            if (k > 0)
            {
                maxGrade = Mathf.Max(maxGrade, Mathf.Abs(p[k] - p[k - 1]) / step);
            }
        }

        log.AppendLine("trail " + name + ": " + t.Len.ToString("F0") + " m, max cut/fill " + maxDev.ToString("F1") + " m, max grade " +
                       (maxGrade * 100f).ToString("F0") + "%");

        var hb0 = (float[,])h.Clone();
        var num = new float[N, N];
        var den = new float[N, N];
        var wmax = new float[N, N];
        const float reachMax = 14f;
        for (int k = 0; k < n; k++)
        {
            Vector2 q = t.P[k];
            float reach = halfW + reachMax;
            int i0 = Mathf.Max(0, Mathf.FloorToInt((q.x - reach) / Cell)), i1 = Mathf.Min(N - 1, Mathf.CeilToInt((q.x + reach) / Cell));
            int j0 = Mathf.Max(0, Mathf.FloorToInt((q.y - reach) / Cell)), j1 = Mathf.Min(N - 1, Mathf.CeilToInt((q.y + reach) / Cell));
            for (int j = j0; j <= j1; j++)
            {
                for (int i = i0; i <= i1; i++)
                {
                    float dx = i * Cell - q.x, dz = j * Cell - q.y;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    float hb = hb0[j, i];
                    float fall = Mathf.Min(reachMax, 1.5f + 1.1f * Mathf.Abs(p[k] - hb));
                    float w = 1f - Sm(halfW * 0.9f, halfW + fall, d);
                    if (w <= 0f)
                    {
                        continue;
                    }

                    num[j, i] += w * p[k];
                    den[j, i] += w;
                    if (w > wmax[j, i])
                    {
                        wmax[j, i] = w;
                    }
                }
            }
        }

        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                if (den[j, i] <= 0f || !float.IsNaN(water.Level[j, i]))
                {
                    continue;
                }

                if (sdf[j, i] < 2f && sdf[j, i] > -900f)
                {
                    continue;
                }

                h[j, i] = Mathf.Lerp(hb0[j, i], num[j, i] / den[j, i], wmax[j, i]);
            }
        }
    }

    private static float Gauss(float s, float c, float w)
    {
        float t = (s - c) / w;
        return Mathf.Exp(-t * t);
    }

    private static float Stair(float t, int n)
    {
        float f = Mathf.Clamp01(t) * n;
        float fl = Mathf.Floor(f);
        if (fl >= n)
        {
            return 1f;
        }

        return (fl + Sm(0.55f, 1f, f - fl)) / n;
    }

    private static WaterInfo Rivers(float[,] h, System.Text.StringBuilder log)
    {
        var info = new WaterInfo();
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                info.Level[j, i] = float.NaN;
            }
        }

        var poly = Poly.Make(WaterPath, null, null, 0.5f);
        int n = poly.P.Length;
        // chute length = arc length at the chute end control point
        float chuteLen = 0f;
        {
            float best = 1e9f;
            for (int k = 0; k < n; k++)
            {
                float d = (poly.P[k] - WaterPath[ChuteEndIndex]).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    chuteLen = poly.S[k];
                }
            }
        }

        float len = poly.Len;
        float riverLen = len - chuteLen;
        var hsm = Blur(h, 10);
        var w = new float[n];
        for (int k = 0; k < n; k++)
        {
            float s = poly.S[k];
            if (s <= chuteLen)
            {
                w[k] = Mathf.Lerp(ReservoirY - 0.15f, 17f, Stair(s / chuteLen, 6));
                if (s > 12f)
                {
                    w[k] = Mathf.Min(w[k], Samp(hsm, poly.P[k].x, poly.P[k].y) - 0.9f);
                }

                if (k > 0)
                {
                    w[k] = Mathf.Min(w[k], w[k - 1]);
                }
            }
            else
            {
                float prev = w[k - 1];
                float ground = Samp(hsm, poly.P[k].x, poly.P[k].y) - 1.05f;
                w[k] = Mathf.Min(prev - 0.0018f, ground);
                w[k] = Mathf.Min(w[k], (OceanY - 0.2f) + (len - s) * 0.018f);
                w[k] = Mathf.Max(w[k], OceanY - 0.2f);
            }
        }

        // smooth the profile and keep it descending
        for (int pass = 0; pass < 3; pass++)
        {
            var c = (float[])w.Clone();
            for (int k = 0; k < n; k++)
            {
                if (poly.S[k] <= chuteLen + 4f)
                {
                    continue;
                }

                float sum = 0f;
                int cnt = 0;
                for (int q = -12; q <= 12; q++)
                {
                    int kk = Mathf.Clamp(k + q, 0, n - 1);
                    sum += c[kk];
                    cnt++;
                }

                w[k] = sum / cnt;
            }

            for (int k = 1; k < n; k++)
            {
                w[k] = Mathf.Min(w[k], w[k - 1]);
            }
        }

        float pool1 = chuteLen + 0.26f * riverLen, pool2 = chuteLen + 0.66f * riverLen, ford = chuteLen + 0.47f * riverLen;
        var hw = new float[n];
        var dep = new float[n];
        for (int k = 0; k < n; k++)
        {
            float s = poly.S[k];
            float pool = Mathf.Max(Gauss(s, pool1, 20f), Gauss(s, pool2, 23f));
            float wob = 1f + (Fbm(s * 0.045f, 2f, 41) - 0.5f) * 0.5f;
            hw[k] = Mathf.Lerp(4.9f, 9.4f, pool) * wob;
            dep[k] = Mathf.Lerp(0.45f, 1.7f, pool);
            float fordG = Gauss(s, ford, 9f);
            hw[k] = Mathf.Lerp(hw[k], 4.8f, fordG);
            dep[k] = Mathf.Lerp(dep[k], 0.3f, fordG);
            float est = Sm(len - 62f, len - 8f, s);
            hw[k] = Mathf.Lerp(hw[k], 12f, est);
            dep[k] = Mathf.Lerp(dep[k], 0.5f, est);
            if (s <= chuteLen + 6f)
            {
                float t = 1f - Sm(chuteLen - 2f, chuteLen + 6f, s);
                hw[k] = Mathf.Lerp(hw[k], 3.4f, t);
                dep[k] = Mathf.Lerp(dep[k], 0.35f, t);
            }
        }

        info.FordPos = poly.Pos(ford);
        log.AppendLine("river len " + len.ToString("F1") + " chute " + chuteLen.ToString("F1") + " ford at " + info.FordPos +
                       " W start " + w[0].ToString("F2") + " chuteEnd " + w[(int)(chuteLen / poly.Step)].ToString("F2") +
                       " W end " + w[n - 1].ToString("F2"));

        // each cell is shaped by the cross-section at its nearest point on the centreline
        poly.Field(46f, out var dist, out var par);
        for (int j = 0; j < N; j++)
        {
            float z = j * Cell;
            for (int i = 0; i < N; i++)
            {
                float d = dist[j, i];
                if (d > 45f)
                {
                    continue;
                }

                float s = par[j, i];
                float f = Mathf.Clamp(s / poly.Step, 0f, n - 1.001f);
                int k = (int)f;
                float t = f - k;
                float W = Mathf.Lerp(w[k], w[k + 1], t);
                float halfW = Mathf.Lerp(hw[k], hw[k + 1], t);
                float depth = Mathf.Lerp(dep[k], dep[k + 1], t);
                float x = i * Cell;
                float hb = h[j, i];
                if (hb < OceanY - 0.5f)
                {
                    continue;
                }

                if (d <= halfW)
                {
                    float u = d / halfW;
                    float prof = Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.85f);
                    h[j, i] = W - depth * prof + (Fbm(x * 0.12f, z * 0.12f, 51) - 0.5f) * 0.08f * prof;
                    info.Level[j, i] = W;
                }
                else
                {
                    float rise = Mathf.Max(0f, hb - W);
                    float bw = 5f + 2.0f * rise;
                    if (d < halfW + bw)
                    {
                        float bank = W + 0.9f * Sm(halfW, halfW + 2.2f, d);
                        float tt = Sm(halfW + 0.8f, halfW + bw, d);
                        h[j, i] = Mathf.Lerp(bank, hb, tt);
                        if (d < halfW + 1.5f && float.IsNaN(info.Level[j, i]))
                        {
                            info.Level[j, i] = W;
                        }
                    }
                }
            }
        }

        _riverPoly = poly;
        _riverHw = hw;
        _riverW = w;
        return info;
    }

    private static Poly _riverPoly;
    private static float[] _riverHw, _riverW;

    private static void Smooth(float[,] h)
    {
        var poly = _riverPoly;
        poly.Field(46f, out var dist, out var par);
        var blurred = Blur(h, 3, 2);
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                float d = dist[j, i];
                if (d > 45f)
                {
                    continue;
                }

                float f = Mathf.Clamp(par[j, i] / poly.Step, 0f, _riverHw.Length - 1.001f);
                float halfW = _riverHw[(int)f];
                float wgt = Sm(halfW + 0.3f, halfW + 2f, d) * (1f - Sm(30f, 44f, d)) * 0.9f;
                h[j, i] = Mathf.Lerp(h[j, i], blurred[j, i], wgt);
            }
        }
    }

    // Raises the seabed off the river mouth into a bar about 0.6 m under the sea, so the beach is continuous and a
    // player can wade from one side of the estuary to the other. River pools (water above the sea) are left deep.
    private const float BarDepth = 0.6f;

    private static void MouthBar(float[,] h, WaterInfo water)
    {
        float top = OceanY - BarDepth;
        for (int j = 0; j < N; j++)
        {
            float z = j * Cell;
            if (z < 76f || z > 116f)
            {
                continue;
            }

            float wz = Sm(76f, 86f, z) * (1f - Sm(108f, 116f, z));
            for (int i = 0; i < N; i++)
            {
                float x = i * Cell;
                float wx = Sm(158f, 172f, x) * (1f - Sm(208f, 222f, x));
                float lvl = water.Level[j, i];
                if (wx * wz <= 0f || h[j, i] >= top || (!float.IsNaN(lvl) && lvl > OceanY + 0.2f))
                {
                    continue;
                }

                h[j, i] = Mathf.Lerp(h[j, i], top, wx * wz);
            }
        }
    }

    /// Applies only the river-mouth bar to the terrain as it is now (no other stage is re-run).
    public static string ApplyMouthBar()
    {
        var td = Terrain.activeTerrain.terrainData;
        var raw = td.GetHeights(0, 0, N, N);
        var h = new float[N, N];
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                h[j, i] = raw[j, i] * HMax;
            }
        }

        MouthBar(h, WaterInfo.Load(Scratch + "water.txt"));
        int changed = 0;
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                float v = h[j, i] / HMax;
                if (Mathf.Abs(v - raw[j, i]) > 1e-6f)
                {
                    changed++;
                }

                raw[j, i] = v;
            }
        }

        Undo.RegisterCompleteObjectUndo(td, "Reserve mouth bar");
        td.SetHeights(0, 0, raw);
        EditorUtility.SetDirty(td);
        AssetDatabase.SaveAssetIfDirty(td);
        return "mouth bar raised " + changed + " cells";
    }

    private static void Dunes(float[,] h, WaterInfo water)
    {
        for (int j = 0; j < N; j++)
        {
            float z = j * Cell;
            if (z < 100f || z > 152f)
            {
                continue;
            }

            float zw = Sm(104f, 118f, z) * (1f - Sm(134f, 152f, z));
            for (int i = 0; i < N; i++)
            {
                if (!float.IsNaN(water.Level[j, i]))
                {
                    continue;
                }

                float x = i * Cell;
                h[j, i] += (Fbm(x * 0.03f, z * 0.045f, 77) - 0.5f) * 1.6f * zw;
            }
        }
    }

    // ------------------------------------------------------------------------------------------------
    // trail finding: slope-limited A* on a 3 m grid; the result is simplified to a few waypoints

    private static bool IsWet(WaterInfo water, float x, float z)
    {
        int i = Mathf.Clamp(Mathf.RoundToInt(x / Cell), 0, N - 1), j = Mathf.Clamp(Mathf.RoundToInt(z / Cell), 0, N - 1);
        return !float.IsNaN(water.Level[j, i]);
    }

    private static List<Vector2> AStar(float[,] h, WaterInfo water, float[,] sdf, Vector2 a, Vector2 b, float gmax, float optGrade)
    {
        const float cs = 3f;
        int G = Mathf.RoundToInt(Size / cs) + 1;
        var hh = new float[G, G];
        var slope = new float[G, G];
        var blocked = new bool[G, G];
        for (int gz = 0; gz < G; gz++)
        {
            for (int gx = 0; gx < G; gx++)
            {
                float x = gx * cs, z = gz * cs;
                hh[gz, gx] = Samp(h, x, z);
                float dx = (Samp(h, x + cs, z) - Samp(h, x - cs, z)) / (2f * cs), dz = (Samp(h, x, z + cs) - Samp(h, x, z - cs)) / (2f * cs);
                slope[gz, gx] = Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
                bool wet = IsWet(water, x, z) || IsWet(water, x + 2.5f, z) || IsWet(water, x - 2.5f, z) || IsWet(water, x, z + 2.5f) || IsWet(water, x, z - 2.5f);
                int ii = Mathf.Clamp(Mathf.RoundToInt(x / Cell), 0, N - 1), jj = Mathf.Clamp(Mathf.RoundToInt(z / Cell), 0, N - 1);
                bool lake = sdf[jj, ii] < 4f && sdf[jj, ii] > -900f && hh[gz, gx] < ReservoirY + 1.2f;
                bool sea = hh[gz, gx] < OceanY + 0.7f;
                bool city = EditWeight(x, z) < 0.9f && (new Vector2(x, z) - a).magnitude > 16f && (new Vector2(x, z) - b).magnitude > 16f;
                blocked[gz, gx] = wet || lake || sea || city || slope[gz, gx] > 38f;
            }
        }

        var moves = new List<Vector2Int>();
        foreach (var m in new[] { new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(1, 2) })
        {
            foreach (int sx in new[] { 1, -1 })
            {
                foreach (int sz in new[] { 1, -1 })
                {
                    var v = new Vector2Int(m.x * sx, m.y * sz);
                    if (!moves.Contains(v))
                    {
                        moves.Add(v);
                    }
                }
            }
        }

        int Idx(int gx, int gz) => gz * G + gx;
        var gs = new float[G * G];
        var parent = new int[G * G];
        var closed = new bool[G * G];
        for (int k = 0; k < gs.Length; k++)
        {
            gs[k] = float.MaxValue;
            parent[k] = -1;
        }

        int sxg = Mathf.RoundToInt(a.x / cs), szg = Mathf.RoundToInt(a.y / cs), exg = Mathf.RoundToInt(b.x / cs), ezg = Mathf.RoundToInt(b.y / cs);
        var open = new SortedSet<(float f, int idx)>();
        gs[Idx(sxg, szg)] = 0f;
        open.Add((Vector2.Distance(a, b), Idx(sxg, szg)));
        int found = -1;
        while (open.Count > 0)
        {
            var cur = open.Min;
            open.Remove(cur);
            int ci = cur.idx;
            if (closed[ci])
            {
                continue;
            }

            closed[ci] = true;
            int cx = ci % G, cz = ci / G;
            if (cx == exg && cz == ezg)
            {
                found = ci;
                break;
            }

            foreach (var m in moves)
            {
                int nx = cx + m.x, nz = cz + m.y;
                if (nx < 0 || nz < 0 || nx >= G || nz >= G)
                {
                    continue;
                }

                bool goalCell = nx == exg && nz == ezg;
                if (blocked[nz, nx] && !goalCell)
                {
                    continue;
                }

                float len = new Vector2(m.x, m.y).magnitude * cs;
                // check the move in half-steps
                bool ok = true;
                float prevH = hh[cz, cx];
                float worstGrade = 0f;
                int steps = Mathf.CeilToInt(len / 1.5f);
                for (int t = 1; t <= steps; t++)
                {
                    float fx = Mathf.Lerp(cx * cs, nx * cs, t / (float)steps), fz = Mathf.Lerp(cz * cs, nz * cs, t / (float)steps);
                    if (IsWet(water, fx, fz))
                    {
                        ok = false;
                        break;
                    }

                    float hn = Samp(h, fx, fz);
                    worstGrade = Mathf.Max(worstGrade, Mathf.Abs(hn - prevH) / (len / steps));
                    prevH = hn;
                }

                if (!ok || worstGrade > gmax)
                {
                    continue;
                }

                float g = Mathf.Abs(hh[nz, nx] - hh[cz, cx]) / len;
                float sl = Mathf.Max(0f, slope[nz, nx] - 24f) / 10f;
                float cost = len * (1f + (g / optGrade) * (g / optGrade) + sl * sl * 2f);
                float ng = gs[ci] + cost;
                int ni = Idx(nx, nz);
                if (ng < gs[ni])
                {
                    gs[ni] = ng;
                    parent[ni] = ci;
                    open.Add((ng + Vector2.Distance(new Vector2(nx * cs, nz * cs), b), ni));
                }
            }
        }

        if (found < 0)
        {
            return null;
        }

        var path = new List<Vector2>();
        for (int k = found; k >= 0; k = parent[k])
        {
            path.Add(new Vector2(k % G * cs, k / G * cs));
        }

        path.Reverse();
        path[0] = a;
        path[path.Count - 1] = b;
        // average out the grid's stair steps, then keep only the corners that matter
        var avg = new List<Vector2>(path);
        for (int pass = 0; pass < 3; pass++)
        {
            var copy = new List<Vector2>(avg);
            for (int k = 1; k < avg.Count - 1; k++)
            {
                Vector2 sum = Vector2.zero;
                int cnt = 0;
                for (int q = -3; q <= 3; q++)
                {
                    int kk = Mathf.Clamp(k + q, 0, avg.Count - 1);
                    sum += copy[kk];
                    cnt++;
                }

                avg[k] = sum / cnt;
            }
        }

        return Simplify(avg, 1.8f);
    }

    private static List<Vector2> Simplify(List<Vector2> pts, float tol)
    {
        if (pts.Count < 3)
        {
            return new List<Vector2>(pts);
        }

        int idx = 0;
        float best = 0f;
        Vector2 a = pts[0], b = pts[pts.Count - 1];
        for (int k = 1; k < pts.Count - 1; k++)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(pts[k] - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
            float d = (pts[k] - (a + ab * t)).magnitude;
            if (d > best)
            {
                best = d;
                idx = k;
            }
        }

        if (best <= tol)
        {
            return new List<Vector2> { a, b };
        }

        var left = Simplify(pts.GetRange(0, idx + 1), tol);
        var right = Simplify(pts.GetRange(idx, pts.Count - idx), tol);
        left.RemoveAt(left.Count - 1);
        left.AddRange(right);
        return left;
    }

    private static string Fmt(List<Vector2> p)
    {
        if (p == null)
        {
            return "NO PATH";
        }

        var sb = new System.Text.StringBuilder();
        float len = 0f;
        for (int k = 0; k < p.Count; k++)
        {
            sb.Append("new Vector2(" + Mathf.Round(p[k].x) + ", " + Mathf.Round(p[k].y) + "), ");
            if (k > 0)
            {
                len += (p[k] - p[k - 1]).magnitude;
            }
        }

        return sb + " // " + p.Count + " pts ~" + Mathf.RoundToInt(len) + " m";
    }

    /// Finds trail waypoints on the last computed design and prints them.
    public static string FindTrails()
    {
        var h = LoadFloats(Scratch + "design.f32");
        var water = WaterInfo.Load(Scratch + "water.txt");
        var sdf = BasinSdf();
        var sb = new System.Text.StringBuilder();
        Vector2 saddle = new Vector2(326, 264);
        var legA = AStar(h, water, sdf, new Vector2(402, 238), saddle, 0.15f, 0.09f);
        var legB = AStar(h, water, sdf, saddle, new Vector2(252, 254), 0.15f, 0.09f);
        sb.AppendLine("PASS A: " + Fmt(legA));
        sb.AppendLine("PASS B: " + Fmt(legB));
        Vector2 fe = water.FordPos + new Vector2(10, 0), fw = water.FordPos + new Vector2(-10, 0);
        sb.AppendLine("ford " + water.FordPos);
        sb.AppendLine("RIVER: " + Fmt(AStar(h, water, sdf, new Vector2(398, 232), fe, 0.12f, 0.08f)));
        sb.AppendLine("EASTBANK: " + Fmt(AStar(h, water, sdf, fe, new Vector2(214, 252), 0.15f, 0.09f)));
        sb.AppendLine("WESTBANK: " + Fmt(AStar(h, water, sdf, fw, new Vector2(104, 254), 0.15f, 0.09f)));
        sb.AppendLine("COAST: " + Fmt(AStar(h, water, sdf, new Vector2(398, 228), new Vector2(380, 122), 0.12f, 0.08f)));
        sb.AppendLine("BEACH: " + Fmt(AStar(h, water, sdf, new Vector2(380, 122), new Vector2(214, 118), 0.12f, 0.08f)));
        return sb.ToString();
    }

    // ------------------------------------------------------------------------------------------------
    // terrain textures and layers

    private const string TerrainDir = "Assets/CatQuarium/Content/Environment/World/Terrain/";

    private static int Mod(int a, int m) => ((a % m) + m) % m;

    private static float PNoise(float x, float y, int period, int seed)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float tx = x - xi, ty = y - yi;
        tx = tx * tx * (3f - 2f * tx);
        ty = ty * ty * (3f - 2f * ty);
        int x0 = Mod(xi, period), x1 = Mod(xi + 1, period), y0 = Mod(yi, period), y1 = Mod(yi + 1, period);
        return Mathf.Lerp(Mathf.Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), tx), Mathf.Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), tx), ty);
    }

    private static float PFbm(float u, float v, int baseFreq, int oct, int seed)
    {
        float amp = 0.5f, sum = 0f, norm = 0f;
        int f = baseFreq;
        for (int o = 0; o < oct; o++)
        {
            sum += amp * PNoise(u * f, v * f, f, seed + o * 13);
            norm += amp;
            amp *= 0.5f;
            f *= 2;
        }

        return sum / norm;
    }

    /// Distance to the nearest of a jittered point grid (periodic), 0..~1 in cell units.
    private static float Worley(float u, float v, int cells, int seed, out float id)
    {
        float x = u * cells, y = v * cells;
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float best = 9f;
        id = 0f;
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                int cx = xi + dx, cy = yi + dy;
                int wx = Mod(cx, cells), wy = Mod(cy, cells);
                float px = cx + Hash(wx, wy, seed) * 0.8f + 0.1f, py = cy + Hash(wx, wy, seed + 5) * 0.8f + 0.1f;
                float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                if (d < best)
                {
                    best = d;
                    id = Hash(wx, wy, seed + 9);
                }
            }
        }

        return best;
    }

    /// Nearest and second-nearest feature distances of a periodic jittered point grid (cell units) and the nearest cell's id.
    private static void Worley2(float u, float v, int cells, int seed, out float f1, out float f2, out float id)
    {
        float x = u * cells, y = v * cells;
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        f1 = 9f;
        f2 = 9f;
        id = 0f;
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                int cx = xi + dx, cy = yi + dy;
                int wx = Mod(cx, cells), wy = Mod(cy, cells);
                float px = cx + Hash(wx, wy, seed) * 0.8f + 0.1f, py = cy + Hash(wx, wy, seed + 5) * 0.8f + 0.1f;
                float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                if (d < f1)
                {
                    f2 = f1;
                    f1 = d;
                    id = Hash(wx, wy, seed + 9);
                }
                else if (d < f2)
                {
                    f2 = d;
                }
            }
        }
    }

    private delegate void TexFn(float u, float v, out Color c, out float height);

    private static void MakeTexture(string name, TexFn fn, float normalStrength, int size = 512)
    {
        var diff = new Color32[size * size];
        var hts = new float[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                fn((x + 0.5f) / size, (y + 0.5f) / size, out Color c, out float hgt);
                c.a = 1f;
                diff[y * size + x] = c;
                hts[y * size + x] = hgt;
            }
        }

        var nrm = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float hl = hts[y * size + (x + size - 1) % size], hr = hts[y * size + (x + 1) % size];
                float hd = hts[((y + size - 1) % size) * size + x], hu = hts[((y + 1) % size) * size + x];
                var n = new Vector3((hl - hr) * normalStrength, (hd - hu) * normalStrength, 1f).normalized;
                nrm[y * size + x] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255f), (byte)((n.y * 0.5f + 0.5f) * 255f), (byte)((n.z * 0.5f + 0.5f) * 255f), 255);
            }
        }

        WriteTex(TerrainDir + "Textures/" + name + "_D.png", diff, size, false);
        WriteTex(TerrainDir + "Textures/" + name + "_N.png", nrm, size, true);
    }

    private static void WriteTex(string assetPath, Color32[] px, int size, bool normal)
    {
        string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
        Directory.CreateDirectory(Path.GetDirectoryName(full));
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.SetPixels32(px);
        File.WriteAllBytes(full, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(assetPath);
        imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.filterMode = FilterMode.Bilinear;
        imp.anisoLevel = 4;
        imp.mipmapEnabled = true;
        imp.sRGBTexture = !normal;
        imp.SaveAndReimport();
    }

    private static TerrainLayer MakeLayer(string name, float tile, bool existing)
    {
        string path = TerrainDir + name + ".terrainlayer";
        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (layer == null)
        {
            layer = new TerrainLayer();
            AssetDatabase.CreateAsset(layer, path);
        }

        layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(TerrainDir + "Textures/" + name + "_D.png");
        layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(TerrainDir + "Textures/" + name + "_N.png");
        layer.tileSize = new Vector2(tile, tile);
        layer.smoothness = 0f;
        layer.metallic = 0f;
        layer.normalScale = 1f;
        EditorUtility.SetDirty(layer);
        return layer;
    }

    /// Generates the reserve's ground textures and terrain layers (Meadow, ForestFloor, Cliff, Trail; Sand and Rock upgraded in place).
    public static string Textures()
    {
        MakeTexture("Meadow", (float u, float v, out Color c, out float hh) =>
        {
            float big = PFbm(u, v, 4, 4, 11), mid = PFbm(u, v, 16, 3, 23), fine = PNoise(u * 128f, v * 128f, 128, 5);
            float blade = Mathf.Pow(PNoise(u * 96f, v * 160f, 96, 31), 3f);
            var a = new Color(0.29f, 0.51f, 0.17f);
            var b = new Color(0.34f, 0.58f, 0.20f);
            var yel = new Color(0.44f, 0.60f, 0.21f);
            c = Color.Lerp(a, b, Sm(0.2f, 0.8f, mid));
            c = Color.Lerp(c, yel, Sm(0.55f, 0.85f, big) * 0.4f);
            c *= 0.94f + 0.12f * fine;
            c = Color.Lerp(c, new Color(0.52f, 0.72f, 0.27f), blade * 0.2f);
            hh = mid * 0.5f + fine * 0.2f + blade * 0.3f;
        }, 2.5f);

        MakeTexture("ForestFloor", (float u, float v, out Color c, out float hh) =>
        {
            float big = PFbm(u, v, 4, 4, 41), mid = PFbm(u, v, 24, 3, 53), fine = PNoise(u * 160f, v * 160f, 160, 7);
            var soil = new Color(0.29f, 0.27f, 0.14f);
            var moss = new Color(0.23f, 0.36f, 0.14f);
            var leaf = new Color(0.42f, 0.30f, 0.14f);
            c = Color.Lerp(soil, moss, Sm(0.25f, 0.75f, big));
            float litter = Sm(0.6f, 0.8f, PNoise(u * 64f, v * 64f, 64, 61));
            c = Color.Lerp(c, leaf, litter * 0.3f);
            c *= 0.88f + 0.24f * (fine * 0.6f + mid * 0.4f);
            hh = mid * 0.5f + litter * 0.4f + fine * 0.1f;
        }, 3f);

        MakeTexture("Cliff", (float u, float v, out Color c, out float hh) =>
        {
            float warp = PFbm(u, v, 5, 4, 81);
            float band = Mathf.Sin((v + warp * 0.5f) * Mathf.PI * 2f * 6f) * 0.5f + 0.5f;
            float chunk = PFbm(u, v, 10, 4, 91);
            float f1, f2, id;
            Worley2(u + (warp - 0.5f) * 0.18f, v + (PFbm(u, v, 5, 3, 83) - 0.5f) * 0.18f, 6, 95, out f1, out f2, out id);
            float edge = 1f - Sm(0.02f, 0.2f, f2 - f1);
            var lo = new Color(0.42f, 0.37f, 0.33f);
            var hi = new Color(0.62f, 0.56f, 0.49f);
            var warm = new Color(0.64f, 0.49f, 0.36f);
            c = Color.Lerp(lo, hi, Sm(0.2f, 0.8f, band * 0.45f + chunk * 0.55f));
            c = Color.Lerp(c, warm, Sm(0.5f, 0.85f, PFbm(u, v, 4, 3, 111)) * 0.4f);
            c *= 0.9f + 0.2f * id;
            c = Color.Lerp(c, lo * 0.55f, edge * 0.35f);
            hh = chunk * 0.5f + band * 0.25f - edge * 0.35f;
        }, 4f);

        MakeTexture("Trail", (float u, float v, out Color c, out float hh) =>
        {
            float big = PFbm(u, v, 4, 3, 121), fine = PNoise(u * 128f, v * 128f, 128, 17);
            float f1, f2, id;
            Worley2(u, v, 26, 131, out f1, out f2, out id);
            float pebble = (1f - Sm(0.18f, 0.34f, f1)) * Sm(0.45f, 0.75f, id);
            var a = new Color(0.46f, 0.33f, 0.20f);
            var b = new Color(0.58f, 0.44f, 0.27f);
            c = Color.Lerp(a, b, big);
            c = Color.Lerp(c, new Color(0.66f, 0.60f, 0.52f), pebble * 0.55f);
            c *= 0.92f + 0.16f * fine;
            hh = big * 0.3f + pebble * 0.6f + fine * 0.1f;
        }, 3f);

        MakeTexture("Rock", (float u, float v, out Color c, out float hh) =>
        {
            float f1, f2, id;
            float wu = u + (PFbm(u, v, 6, 3, 143) - 0.5f) * 0.12f, wv = v + (PFbm(u, v, 6, 3, 147) - 0.5f) * 0.12f;
            Worley2(wu, wv, 7, 141, out f1, out f2, out id);
            float edge = 1f - Sm(0.02f, 0.22f, f2 - f1);
            float grain = PNoise(u * 160f, v * 160f, 160, 151);
            float big = PFbm(u, v, 5, 4, 157);
            var s1 = new Color(0.56f, 0.53f, 0.49f);
            var s2 = new Color(0.60f, 0.55f, 0.47f);
            var s3 = new Color(0.49f, 0.49f, 0.50f);
            var col = Color.Lerp(id < 0.5f ? s1 : s3, s2, Sm(0.3f, 0.9f, big));
            col *= 0.85f + 0.3f * big;
            col *= 0.94f + 0.12f * grain;
            c = Color.Lerp(col, new Color(0.26f, 0.24f, 0.22f), edge * 0.4f);
            hh = (1f - edge) * (0.5f + 0.4f * big) + 0.1f * grain;
        }, 5f);

        MakeTexture("Sand", (float u, float v, out Color c, out float hh) =>
        {
            float warp = PFbm(u, v, 5, 3, 161) * 0.5f;
            float ripple = Mathf.Sin((u * 0.4f + v + warp) * Mathf.PI * 2f * 9f) * 0.5f + 0.5f;
            float big = PFbm(u, v, 4, 3, 171), fine = PNoise(u * 200f, v * 200f, 200, 19);
            var a = new Color(0.80f, 0.69f, 0.47f);
            var b = new Color(0.88f, 0.79f, 0.58f);
            c = Color.Lerp(a, b, big * 0.7f + ripple * 0.3f);
            c *= 0.94f + 0.12f * fine;
            hh = ripple * 0.4f + fine * 0.2f + big * 0.2f;
        }, 1.2f);

        AssetDatabase.SaveAssets();
        MakeLayer("Meadow", 10f, false);
        MakeLayer("ForestFloor", 8f, false);
        MakeLayer("Cliff", 9f, false);
        MakeLayer("Trail", 4f, false);
        MakeLayer("Rock", 5f, true);
        MakeLayer("Sand", 6f, true);
        AssetDatabase.SaveAssets();
        return "textures and layers done";
    }

    // ------------------------------------------------------------------------------------------------
    // water assets

    private const string WaterDir = "Assets/CatQuarium/Content/Environment/World/Water/";

    private static void WriteDataTexture(string assetPath, Color32[] px, int size, bool mips, TextureWrapMode wrap, bool linearNormalData)
    {
        string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
        Directory.CreateDirectory(Path.GetDirectoryName(full));
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
        t.SetPixels32(px);
        File.WriteAllBytes(full, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(assetPath);
        imp.textureType = TextureImporterType.Default;
        imp.sRGBTexture = false;
        imp.alphaSource = TextureImporterAlphaSource.FromInput;
        imp.alphaIsTransparency = false;
        imp.wrapMode = wrap;
        imp.filterMode = FilterMode.Bilinear;
        imp.mipmapEnabled = mips;
        imp.anisoLevel = mips ? 4 : 0;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.textureCompression = linearNormalData ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Uncompressed;
        imp.isReadable = !mips;
        imp.SaveAndReimport();
    }

    /// Generates the tileable ripple normal map and the foam texture used by the water shader.
    public static string WaterTextures()
    {
        const int size = 512;
        var hts = new float[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                hts[y * size + x] = PFbm(u, v, 8, 4, 501) + 0.6f * PFbm(u, v, 24, 3, 511) + 0.25f * PNoise(u * 96f, v * 96f, 96, 521);
            }
        }

        var nrm = new Color32[size * size];
        const float strength = 9f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float hl = hts[y * size + (x + size - 1) % size], hr = hts[y * size + (x + 1) % size];
                float hd = hts[((y + size - 1) % size) * size + x], hu = hts[((y + 1) % size) * size + x];
                var n = new Vector3((hl - hr) * strength, (hd - hu) * strength, 1f).normalized;
                nrm[y * size + x] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255f), (byte)((n.y * 0.5f + 0.5f) * 255f), (byte)((n.z * 0.5f + 0.5f) * 255f), 255);
            }
        }

        var foam = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                float id;
                float w = Worley(u, v, 11, 531, out id);
                float w2;
                float wb = Worley(u + 0.17f, v + 0.43f, 23, 541, out w2);
                float bubbles = Mathf.Max(Sm(0.5f, 0.12f, w), 0.7f * Sm(0.4f, 0.12f, wb));
                float lace = Sm(0.55f, 0.85f, PFbm(u, v, 14, 3, 551));
                float f = Mathf.Clamp01(Mathf.Max(bubbles * (0.6f + 0.6f * PFbm(u, v, 6, 3, 561)), lace * 0.8f));
                float soft = PFbm(u, v, 4, 3, 571);
                foam[y * size + x] = new Color32((byte)(f * 255f), (byte)(soft * 255f), 0, 255);
            }
        }

        WriteDataTexture(WaterDir + "Textures/WaterNormal.png", nrm, size, true, TextureWrapMode.Repeat, true);
        WriteDataTexture(WaterDir + "Textures/WaterFoam.png", foam, size, true, TextureWrapMode.Repeat, false);
        return "water textures done";
    }

    private static void MakeWaterMaterial(string name, Color shallow, Color deep, float depthMax, float clarity,
        float tiling, float strength, float flowSpeed, float foamEdge, float foamEdgeStrength, bool waves,
        float maxVisibility)
    {
        string path = WaterDir + "Materials/" + name + ".mat";
        var shader = Shader.Find("CatQuarium/Water");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", WaterDir + "Materials")));
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.shader = shader;
        mat.SetColor("_ShallowColor", shallow);
        mat.SetColor("_DeepColor", deep);
        mat.SetFloat("_DepthMax", depthMax);
        mat.SetFloat("_Clarity", clarity);
        mat.SetFloat("_MaxVisibility", maxVisibility);
        mat.SetFloat("_NormalTiling", tiling);
        mat.SetFloat("_NormalStrength", strength);
        mat.SetFloat("_FlowSpeed", flowSpeed);
        mat.SetFloat("_FoamEdge", foamEdge);
        mat.SetFloat("_FoamEdgeStrength", foamEdgeStrength);
        // Existing materials retain their saved surface settings when the shader defaults change.
        foreach (string property in new[] { "_ReflectionStrength", "_ReflectionRoughness", "_SpecPower",
                     "_SpecIntensity", "_Refraction", "_DepthBanding", "_RippleHighlight" })
        {
            mat.SetFloat(property, shader.GetPropertyDefaultFloatValue(shader.FindPropertyIndex(property)));
        }

        mat.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(WaterDir + "Textures/WaterNormal.png"));
        mat.SetTexture("_FoamTex", AssetDatabase.LoadAssetAtPath<Texture2D>(WaterDir + "Textures/WaterFoam.png"));
        var flow = AssetDatabase.LoadAssetAtPath<Texture2D>(WaterDir + "ReserveFlowMap.png");
        if (flow != null)
        {
            mat.SetTexture("_FlowMap", flow);
        }

        mat.SetVector("_FlowRect", new Vector4(0f, 0f, Size, Size));
        mat.SetFloat("_Waves", waves ? 1f : 0f);
        if (waves)
        {
            mat.EnableKeyword("_WAVES");
        }
        else
        {
            mat.DisableKeyword("_WAVES");
        }

        // Start the blend just inland of the river grid's diagonal cut. The sea is the lower layer
        // even when viewed from upstream, so transparent distance sorting must not swap the pair.
        bool mouth = name == "Water_River" || name == "Water_Ocean";
        mat.SetVector("_Mouth", mouth ? new Vector4(182f, OceanY, 105.25f, 12f) : Vector4.zero);
        mat.SetVector("_Upstream", mouth ? new Vector4(-4.5f, 5.4f, 0f, 0f) : Vector4.zero);
        mat.renderQueue = name == "Water_Ocean" ? 2999 : 3000;
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssetIfDirty(mat);
    }

    /// Creates the three reserve water materials (reservoir, river, sea).
    public static string WaterMaterials()
    {
        AssetDatabase.Refresh();
        if (Shader.Find("CatQuarium/Water") == null)
        {
            return "shader CatQuarium/Water not found (compile error?)";
        }

        MakeWaterMaterial("Water_Reservoir", new Color(0.30f, 0.73f, 0.68f), new Color(0.09f, 0.40f, 0.50f),
            5f, 2.2f, 0.11f, 0.22f, 2f, 0.16f, 0.55f, false, 0.46f);
        MakeWaterMaterial("Water_River", new Color(0.31f, 0.76f, 0.69f), new Color(0.10f, 0.46f, 0.52f),
            2f, 0.9f, 0.19f, 0.36f, 2.4f, 0.14f, 0.66f, false, 0.5f);
        MakeWaterMaterial("Water_Ocean", new Color(0.26f, 0.79f, 0.78f), new Color(0.07f, 0.34f, 0.57f),
            9f, 3.2f, 0.09f, 0.29f, 2f, 0.42f, 0.72f, true, 0.44f);
        return "water materials done";
    }

    // ------------------------------------------------------------------------------------------------
    // water meshes

    private const float WaveOmega = 1.45f; // must match the ocean material's _WaveOmega
    private const float Gravity = 9.81f;

    private static float WaveNumber(float depth)
    {
        float d = Mathf.Max(depth, 0.15f);
        float k = WaveOmega * WaveOmega / Gravity;
        for (int it = 0; it < 8; it++)
        {
            k = WaveOmega * WaveOmega / (Gravity * (float)Math.Tanh(k * d));
        }

        return k;
    }

    /// Grid mesh (every 2nd heightmap cell) over every cell that has a water level, grown by 'dilate' cells so it tucks under the banks.
    private static void RasterMesh(float[,] level, int dilate, float minZ, float trimBelow, Mesh mesh)
    {
        var lv = (float[,])level.Clone();
        for (int pass = 0; pass < dilate; pass++)
        {
            var next = (float[,])lv.Clone();
            for (int j = 1; j < N - 1; j++)
            {
                for (int i = 1; i < N - 1; i++)
                {
                    if (!float.IsNaN(lv[j, i]))
                    {
                        continue;
                    }

                    float sum = 0f;
                    int cnt = 0;
                    for (int dj = -1; dj <= 1; dj++)
                    {
                        for (int di = -1; di <= 1; di++)
                        {
                            float v = lv[j + dj, i + di];
                            if (!float.IsNaN(v))
                            {
                                sum += v;
                                cnt++;
                            }
                        }
                    }

                    if (cnt > 0)
                    {
                        next[j, i] = sum / cnt;
                    }
                }
            }

            lv = next;
        }

        const int stride = 2;
        int vn = (N - 1) / stride + 1;
        var map = new int[vn, vn];
        var verts = new List<Vector3>();
        for (int b = 0; b < vn; b++)
        {
            for (int a = 0; a < vn; a++)
            {
                int i = a * stride, j = b * stride;
                float l = lv[j, i];
                map[b, a] = -1;
                if (!float.IsNaN(l) && j * Cell >= minZ)
                {
                    map[b, a] = verts.Count;
                    verts.Add(new Vector3(i * Cell, l, j * Cell));
                }
            }
        }

        var tris = new List<int>();
        for (int b = 0; b < vn - 1; b++)
        {
            for (int a = 0; a < vn - 1; a++)
            {
                int v00 = map[b, a], v10 = map[b, a + 1], v01 = map[b + 1, a], v11 = map[b + 1, a + 1];
                if (v00 < 0 || v10 < 0 || v01 < 0 || v11 < 0)
                {
                    continue;
                }

                if (verts[v00].y < trimBelow && verts[v10].y < trimBelow && verts[v01].y < trimBelow && verts[v11].y < trimBelow)
                {
                    continue;
                }

                tris.Add(v00);
                tris.Add(v01);
                tris.Add(v11);
                tris.Add(v00);
                tris.Add(v11);
                tris.Add(v10);
            }
        }

        mesh.Clear();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        var normals = new Vector3[verts.Count];
        var uv = new Vector2[verts.Count];
        for (int k = 0; k < normals.Length; k++)
        {
            normals[k] = Vector3.up;
            uv[k] = new Vector2(verts[k].x, verts[k].z);
        }

        mesh.normals = normals;
        mesh.uv = uv;
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
    }

    private static Mesh LoadOrCreateMesh(string assetPath)
    {
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (m == null)
        {
            m = new Mesh { name = Path.GetFileNameWithoutExtension(assetPath) };
            AssetDatabase.CreateAsset(m, assetPath);
        }

        return m;
    }

    private static float[] OceanLines(float from, float to, params float[] stepAt)
    {
        // stepAt: pairs (boundary, step): from 'from' to boundary[0] use step[0], etc.
        var lines = new List<float> { from };
        float x = from;
        for (int s = 0; s < stepAt.Length; s += 2)
        {
            float bound = stepAt[s], step = stepAt[s + 1];
            while (x + step < bound - 1e-3f)
            {
                x += step;
                lines.Add(x);
            }

            x = bound;
            lines.Add(x);
        }

        lines.Add(to);
        return lines.ToArray();
    }

    private static void OceanVisualMesh(float[,] h, Mesh mesh)
    {
        // x runs along the coast (4 m grid across the terrain), z runs out to sea (1 m near the shore)
        float[] xs = OceanLines(-1500f, 2100f, -700f, 400f, -120f, 100f, -40f, 20f, 0f, 8f, 640f, 4f, 680f, 20f, 800f, 100f, 1400f, 300f);
        float[] zs = OceanLines(-1500f, 140f, -700f, 400f, -300f, 150f, -80f, 50f, -20f, 15f, 60f, 5f, 135f, 1f);
        int nx = xs.Length, nz = zs.Length;
        var verts = new Vector3[nx * nz];
        var uv0 = new Vector2[nx * nz];
        var uv1 = new Vector2[nx * nz];
        var bed = new float[nx * nz];
        for (int c = 0; c < nx; c++)
        {
            float phase = 0f;
            float prevK = 0f, prevZ = 0f;
            for (int r = 0; r < nz; r++)
            {
                float x = xs[c], z = zs[r];
                float ground = Samp(h, Mathf.Clamp(x, 0f, Size), Mathf.Clamp(z, 0f, Size));
                if (z < 0f)
                {
                    ground = Samp(h, Mathf.Clamp(x, 0f, Size), 0f) - Mathf.Min(8f, -z * 0.05f);
                }

                float depth = OceanY - ground;
                float k = WaveNumber(depth);
                if (r > 0)
                {
                    phase += 0.5f * (prevK + k) * (z - prevZ);
                }

                prevK = k;
                prevZ = z;
                int id = r * nx + c;
                verts[id] = new Vector3(x, OceanY, z);
                float mask = Mathf.Clamp01((z + 60f) / 70f);
                mask = mask * mask * (3f - 2f * mask);
                uv0[id] = new Vector2(mask, k);
                uv1[id] = new Vector2(depth, phase);
                bed[id] = ground;
            }
        }

        var tris = new List<int>();
        const float inland = OceanY + 1.0f;
        for (int r = 0; r < nz - 1; r++)
        {
            for (int c = 0; c < nx - 1; c++)
            {
                int v00 = r * nx + c, v10 = v00 + 1, v01 = v00 + nx, v11 = v01 + 1;
                if (bed[v00] > inland && bed[v10] > inland && bed[v01] > inland && bed[v11] > inland)
                {
                    continue;
                }

                tris.Add(v00);
                tris.Add(v01);
                tris.Add(v11);
                tris.Add(v00);
                tris.Add(v11);
                tris.Add(v10);
            }
        }

        mesh.Clear();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = verts;
        mesh.uv = uv0;
        mesh.uv2 = uv1;
        var normals = new Vector3[verts.Length];
        for (int k = 0; k < normals.Length; k++)
        {
            normals[k] = Vector3.up;
        }

        mesh.normals = normals;
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        var bnd = mesh.bounds;
        bnd.Expand(new Vector3(0f, 6f, 0f));
        mesh.bounds = bnd;
    }

    private static Transform FindWater(string childName)
    {
        var root = GameObject.Find("Water");
        return root == null ? null : root.transform.Find(childName);
    }

    /// Builds the reservoir, river and ocean water meshes from the terrain and swaps them (and the new materials) onto the Water/* objects.
    public static string WaterMeshes(bool apply)
    {
        var log = new System.Text.StringBuilder();
        var td = Terrain.activeTerrain.terrainData;
        var raw = td.GetHeights(0, 0, N, N);
        var h = new float[N, N];
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                h[j, i] = raw[j, i] * HMax;
            }
        }

        var water = WaterInfo.Load(Scratch + "water.txt");

        // reservoir: flood fill at the dam level
        var wet = new bool[N, N];
        var lvl = new float[N, N];
        Flood(h, wet, lvl, ReservoirY, ReservoirSeed, ReservoirMinZ);
        var lake = new float[N, N];
        int lakeCells = 0;
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                lake[j, i] = wet[j, i] ? ReservoirY : float.NaN;
                lakeCells += wet[j, i] ? 1 : 0;
            }
        }

        log.AppendLine("reservoir cells " + lakeCells + " = " + (lakeCells * Cell * Cell).ToString("F0") + " m2");

        // river: the level map, only where it is really wet
        var river = new float[N, N];
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                float l = water.Level[j, i];
                river[j, i] = (!float.IsNaN(l) && l > h[j, i]) ? l : float.NaN;
            }
        }

        var lakeMesh = LoadOrCreateMesh("Assets/CatQuarium/Content/Environment/World/Meshes/LakeMesh.asset");
        var riverMesh = LoadOrCreateMesh("Assets/CatQuarium/Content/Environment/World/Meshes/RiverMesh.asset");
        var oceanVisual = LoadOrCreateMesh("Assets/CatQuarium/Content/Environment/World/Meshes/OceanVisualMesh.asset");
        RasterMesh(lake, 3, ReservoirMinZ - 1f, -1f, lakeMesh);
        RasterMesh(river, 3, 0f, OceanY + 0.14f, riverMesh);
        OceanVisualMesh(h, oceanVisual);
        log.AppendLine("lake verts " + lakeMesh.vertexCount + " tris " + lakeMesh.triangles.Length / 3);
        log.AppendLine("river verts " + riverMesh.vertexCount + " tris " + riverMesh.triangles.Length / 3);
        log.AppendLine("ocean verts " + oceanVisual.vertexCount + " tris " + oceanVisual.triangles.Length / 3);

        EditorUtility.SetDirty(lakeMesh);
        EditorUtility.SetDirty(riverMesh);
        EditorUtility.SetDirty(oceanVisual);
        AssetDatabase.SaveAssets();

        if (!apply)
        {
            return log + "meshes built (scene untouched)";
        }

        var matLake = AssetDatabase.LoadAssetAtPath<Material>(WaterDir + "Materials/Water_Reservoir.mat");
        var matRiver = AssetDatabase.LoadAssetAtPath<Material>(WaterDir + "Materials/Water_River.mat");
        var matOcean = AssetDatabase.LoadAssetAtPath<Material>(WaterDir + "Materials/Water_Ocean.mat");
        var tLake = FindWater("Lake");
        var tRiver = FindWater("River");
        var tOcean = FindWater("Ocean");
        if (tLake == null || tRiver == null || tOcean == null || matLake == null || matRiver == null || matOcean == null)
        {
            return log + "scene objects or materials missing";
        }

        Undo.RecordObject(tLake.GetComponent<MeshRenderer>(), "Reserve water");
        tLake.GetComponent<MeshRenderer>().sharedMaterial = matLake;
        tLake.GetComponent<MeshFilter>().sharedMesh = lakeMesh;
        tLake.GetComponent<MeshCollider>().sharedMesh = lakeMesh;
        tRiver.GetComponent<MeshRenderer>().sharedMaterial = matRiver;
        tRiver.GetComponent<MeshFilter>().sharedMesh = riverMesh;
        tRiver.GetComponent<MeshCollider>().sharedMesh = riverMesh;

        // the ocean keeps its flat collider mesh; a child draws the waves
        tOcean.GetComponent<MeshRenderer>().enabled = false;
        var vis = tOcean.Find("Visual");
        if (vis == null)
        {
            var go = new GameObject("Visual");
            go.transform.SetParent(tOcean, false);
            go.layer = tOcean.gameObject.layer;
            go.AddComponent<MeshFilter>();
            var mrv = go.AddComponent<MeshRenderer>();
            mrv.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mrv.receiveShadows = false;
            vis = go.transform;
        }

        vis.GetComponent<MeshFilter>().sharedMesh = oceanVisual;
        vis.GetComponent<MeshRenderer>().sharedMaterial = matOcean;
        foreach (var tr in new[] { tLake, tRiver })
        {
            var mr = tr.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return log + "scene wired (not saved)";
    }

    // ------------------------------------------------------------------------------------------------
    // flow splines

    private static void MakeFlowSpline(Transform parent, string name, Vector2[] pts, float halfWidth, float fade, bool auto, float speed, float end)
    {
        var existing = parent.Find(name);
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
        }

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var fs = go.AddComponent<CatQuarium.Environment.World.WaterFlowSpline>();
        fs.Configure(halfWidth, fade, auto, speed, 0.22f, 1f, end, 1f);
        var container = go.GetComponent<SplineContainer>();
        var spline = new Spline();
        var t = Terrain.activeTerrain;
        foreach (var p in pts)
        {
            float y = t.SampleHeight(new Vector3(p.x, 0f, p.y)) + 1f;
            spline.Add(new BezierKnot(new Unity.Mathematics.float3(p.x, y, p.y)), TangentMode.AutoSmooth);
        }

        container.Spline = spline;
    }

    /// Creates the flow splines under Water/FlowSplines (EditorOnly) and bakes the flow map from them.
    public static string FlowSplines()
    {
        var root = GameObject.Find("Water");
        if (root == null)
        {
            return "no Water root";
        }

        var holder = root.transform.Find("FlowSplines");
        if (holder == null)
        {
            var g = new GameObject("FlowSplines");
            g.transform.SetParent(root.transform, false);
            holder = g.transform;
        }

        holder.gameObject.tag = "EditorOnly";
        MakeFlowSpline(holder, "Reservoir_Bay", new[] { new Vector2(160, 338), new Vector2(176, 312), new Vector2(192, 290), new Vector2(200, 270) },
            40f, 12f, false, 0.12f, 0f);
        MakeFlowSpline(holder, "Reservoir_East", new[] { new Vector2(238, 334), new Vector2(224, 312), new Vector2(208, 290), new Vector2(200, 270) },
            28f, 10f, false, 0.12f, 0f);
        MakeFlowSpline(holder, "Reservoir_Main", new[] { new Vector2(205, 322), new Vector2(200, 298), new Vector2(200, 270) },
            44f, 12f, false, 0.14f, 0f);
        var riverPts = new List<Vector2>(WaterPath);
        MakeFlowSpline(holder, "River", riverPts.ToArray(), 11f, 5f, true, 0.3f, 30f);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return CatQuarium.Editor.Water.FlowMapBaker.Bake();
    }

    // ------------------------------------------------------------------------------------------------
    // vegetation: prefab wrappers and palette

    private const string ReserveDir = "Assets/CatQuarium/Content/Environment/World/Reserve/";
    private const string KitDir = "Assets/CatQuarium/Content/Environment/World/Stylized Nature MegaKit/";

    // terrain tree prototypes (index = position): mesh name, trunk collider radius (0 = none)
    private static readonly string[] TreeMesh =
    {
        "Pine_1", "Pine_3", "Pine_5", "GiantPine_1", "GiantPine_3", "CommonTree_1", "CommonTree_3", "CommonTree_5",
        "TallThick_1", "TallThick_3", "Birch_1", "Birch_3", "Birch_5", "CherryBlossom_1", "CherryBlossom_3",
        "TwistedTree_1", "TwistedTree_3", "DeadTree_1", "DeadTree_3",
        "Bush_Common", "Bush_Common_Flowers", "Bush_Large", "Bush_Large_Flowers", "Bush_Long_1",
        "Rock_Big_1", "Rock_Big_2", "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3", "Rock_Medium_4",
        "Rock_Medium_1_NC", "Rock_Medium_2_NC", "Rock_Medium_3_NC", "Rock_Big_1_NC"
    };

    private static readonly float[] TreeTrunk =
    {
        0.30f, 0.30f, 0.30f, 0.65f, 0.65f, 0.35f, 0.35f, 0.35f, 0.6f, 0.6f, 0.22f, 0.22f, 0.22f, 0.45f, 0.45f,
        0.45f, 0.45f, 0.35f, 0.35f, 0f, 0f, 0f, 0f, 0f, -1f, -1f, -1f, -1f, -1f, -1f, 0f, 0f, 0f, 0f
    };

    private const int TPine = 0, TGiant = 3, TCommon = 5, TTall = 8, TBirch = 10, TCherry = 13, TTwisted = 15, TDead = 17, TBush = 19, TRock = 24, TRockNc = 30;

    private static readonly string[] DetailMesh =
    {
        "Grass_Common_Short", "Grass_Common_Tall", "Grass_Wide_Short", "Grass_Wispy_Tall", "Grass_Wheat", "Clover_1",
        "Flower_1_Group", "Flower_2_Group", "Flower_3_Group", "Flower_4_Group", "Flower_7_Group",
        "Fern_1", "Fern_2", "Plant_1", "Plant_3", "Mushroom_Common", "Mushroom_RedCap",
        "Pebble_Round_1", "Pebble_Square_1", "Pebble_Round_3"
    };

    // width scale range, height scale range per detail prototype
    private static readonly float[][] DetailScale =
    {
        new[] { 0.9f, 1.6f, 0.9f, 1.4f }, new[] { 0.9f, 1.5f, 1.0f, 1.8f }, new[] { 0.9f, 1.5f, 0.9f, 1.4f }, new[] { 0.9f, 1.4f, 1.0f, 1.6f },
        new[] { 0.9f, 1.5f, 1.0f, 1.6f }, new[] { 0.9f, 1.6f, 0.8f, 1.2f },
        new[] { 0.8f, 1.3f, 0.8f, 1.4f }, new[] { 0.8f, 1.3f, 0.8f, 1.4f }, new[] { 0.8f, 1.3f, 0.8f, 1.4f }, new[] { 0.8f, 1.3f, 0.8f, 1.4f },
        new[] { 0.8f, 1.3f, 0.8f, 1.4f },
        new[] { 0.35f, 0.6f, 0.4f, 0.7f }, new[] { 0.35f, 0.6f, 0.4f, 0.7f }, new[] { 0.8f, 1.4f, 0.8f, 1.4f }, new[] { 0.8f, 1.4f, 0.8f, 1.4f },
        new[] { 1.0f, 1.8f, 1.0f, 1.8f }, new[] { 1.0f, 1.8f, 1.0f, 1.8f },
        new[] { 0.55f, 1.2f, 0.55f, 1.2f }, new[] { 0.55f, 1.2f, 0.55f, 1.2f }, new[] { 0.55f, 1.2f, 0.55f, 1.2f }
    };

    private static GameObject LoadKit(string name)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(KitDir + "Meshes/" + name.Replace("_NC", string.Empty) + ".fbx");
    }

    /// Builds the terrain tree and detail prefabs (wrappers around the MegaKit meshes) and enables GPU instancing on the kit materials.
    public static string VegPrefabs()
    {
        var log = new System.Text.StringBuilder();
        string treeDir = ReserveDir + "Prefabs/Trees/";
        string detailDir = ReserveDir + "Prefabs/Details/";
        Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", treeDir)));
        Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..", detailDir)));

        for (int i = 0; i < TreeMesh.Length; i++)
        {
            var fbx = LoadKit(TreeMesh[i]);
            if (fbx == null)
            {
                log.AppendLine("MISSING " + TreeMesh[i]);
                continue;
            }

            // terrain trees read the renderer from the prefab root, so the wrapper is flat (mesh, materials and collider on the root)
            var root = new GameObject("RT_" + TreeMesh[i]);
            var srcFilter = fbx.GetComponentInChildren<MeshFilter>();
            root.AddComponent<MeshFilter>().sharedMesh = srcFilter.sharedMesh;
            root.AddComponent<MeshRenderer>().sharedMaterials = fbx.GetComponentInChildren<MeshRenderer>().sharedMaterials;
            var b = srcFilter.sharedMesh.bounds;
            float trunk = TreeTrunk[i];
            if (trunk > 0f)
            {
                float height = Mathf.Min(b.size.y * 0.5f, 4f);
                var cap = root.AddComponent<CapsuleCollider>();
                cap.radius = trunk;
                cap.height = Mathf.Max(height, trunk * 2f + 0.1f);
                cap.center = new Vector3(0f, cap.height * 0.5f, 0f);
            }
            else if (trunk < 0f)
            {
                // rocks: a squat capsule that follows the rock's footprint
                var cap = root.AddComponent<CapsuleCollider>();
                float r = Mathf.Min(b.size.x, b.size.z) * 0.42f;
                cap.radius = r;
                cap.height = Mathf.Max(b.size.y * 0.9f, r * 2f);
                cap.center = new Vector3(b.center.x, cap.height * 0.5f, b.center.z);
            }

            PrefabUtility.SaveAsPrefabAsset(root, treeDir + root.name + ".prefab");
            UnityEngine.Object.DestroyImmediate(root);
        }

        foreach (string n in DetailMesh)
        {
            var fbx = LoadKit(n);
            if (fbx == null)
            {
                log.AppendLine("MISSING " + n);
                continue;
            }

            var go = new GameObject("RD_" + n);
            var mf = fbx.GetComponentInChildren<MeshFilter>();
            var mr = fbx.GetComponentInChildren<MeshRenderer>();
            go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mr.sharedMaterials;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            PrefabUtility.SaveAsPrefabAsset(go, detailDir + go.name + ".prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }

        // GPU instancing on every kit material (one flag; the shader graphs are untouched)
        int flipped = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { KitDir + "Materials" }))
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (!mat.enableInstancing)
            {
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
                flipped++;
            }
        }

        AssetDatabase.SaveAssets();
        log.AppendLine("prefabs written; instancing enabled on " + flipped + " materials");
        return log.ToString();
    }

    // ------------------------------------------------------------------------------------------------
    // vegetation scatter

    private sealed class VegContext
    {
        public float[,] H;
        public float[,] Slope;
        public float[,] WetDist;
        public float[,] WetLvl;
        public float[,] TrailEdge;
        public float[,] DamDist;
        public float[,] Forest;
    }

    private static VegContext BuildVegContext(float[,] h, WaterInfo water)
    {
        var ctx = new VegContext { H = h };
        WetField(h, water, out ctx.WetDist, out ctx.WetLvl);
        ctx.Slope = new float[N, N];
        ctx.Forest = new float[N, N];
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                float x = i * Cell, z = j * Cell;
                ctx.Slope[j, i] = SlopeDeg(h, x, z);
                ctx.Forest[j, i] = ForestField(x, z, h[j, i], ctx.Slope[j, i]);
            }
        }

        var trails = LoadTrails(out _);
        ctx.TrailEdge = new float[N, N];
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                ctx.TrailEdge[j, i] = 1e6f;
            }
        }

        foreach (var t in trails)
        {
            t.Field(40f, out var d, out _);
            float half = t.A[0];
            for (int j = 0; j < N; j++)
            {
                for (int i = 0; i < N; i++)
                {
                    ctx.TrailEdge[j, i] = Mathf.Min(ctx.TrailEdge[j, i], d[j, i] - half);
                }
            }
        }

        Poly.Make(DamCrest).Field(30f, out ctx.DamDist, out _);
        return ctx;
    }

    private static int PickWeighted(System.Random rng, params float[] w)
    {
        float sum = 0f;
        foreach (float v in w)
        {
            sum += v;
        }

        float r = (float)rng.NextDouble() * sum;
        for (int k = 0; k < w.Length; k++)
        {
            r -= w[k];
            if (r <= 0f)
            {
                return k;
            }
        }

        return w.Length - 1;
    }

    // bush prototypes by look: Large (green) and the NormalTree-leaf ones are common, the twisted-leaf Bush_Common (maroon) is rare
    private static int PickBush(System.Random rng)
    {
        return new[] { 2, 2, 3, 4, 1, 1, 4, 0 }[rng.Next(8)];
    }

    private static TreeInstance MakeTree(System.Random rng, float x, float z, int proto, float sMin, float sMax)
    {
        float sc = Mathf.Lerp(sMin, sMax, (float)rng.NextDouble());
        float stretch = Mathf.Lerp(0.92f, 1.1f, (float)rng.NextDouble());
        return new TreeInstance
        {
            position = new Vector3(x / Size, 0f, z / Size),
            prototypeIndex = proto,
            widthScale = sc,
            heightScale = sc * stretch,
            rotation = (float)rng.NextDouble() * Mathf.PI * 2f,
            color = new Color32(255, 255, 255, 255),
            lightmapColor = new Color32(255, 255, 255, 255)
        };
    }

    private static List<TreeInstance> ScatterTrees(VegContext c, System.Text.StringBuilder log)
    {
        var rng = new System.Random(20260216);
        var list = new List<TreeInstance>();
        var grid = new Dictionary<int, List<Vector2>>();
        const float hash = 6f;
        Func<float, float, float, bool> free = (x, z, r) =>
        {
            int gx = (int)(x / hash), gz = (int)(z / hash);
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (grid.TryGetValue((gz + dz) * 1000 + gx + dx, out var l))
                    {
                        foreach (var p in l)
                        {
                            if ((p.x - x) * (p.x - x) + (p.y - z) * (p.y - z) < r * r)
                            {
                                return false;
                            }
                        }
                    }
                }
            }

            return true;
        };
        Action<float, float> reserve = (x, z) =>
        {
            int key = (int)(z / hash) * 1000 + (int)(x / hash);
            if (!grid.TryGetValue(key, out var l))
            {
                l = new List<Vector2>();
                grid[key] = l;
            }

            l.Add(new Vector2(x, z));
        };

        int counts = 0, forest = 0, meadow = 0, riparian = 0, high = 0, bushes = 0, rocks = 0;
        const float cellT = 5f;
        for (float gz = 0f; gz < Size; gz += cellT)
        {
            for (float gx = 0f; gx < Size; gx += cellT)
            {
                float x = gx + (float)rng.NextDouble() * cellT, z = gz + (float)rng.NextDouble() * cellT;
                if (x < 4f || z < 4f || x > Size - 4f || z > Size - 4f || EditWeight(x, z) < 0.2f)
                {
                    continue;
                }

                int ci = Mathf.Clamp(Mathf.RoundToInt(x / Cell), 0, N - 1), cj = Mathf.Clamp(Mathf.RoundToInt(z / Cell), 0, N - 1);
                float hh = c.H[cj, ci], slope = c.Slope[cj, ci], dw = c.WetDist[cj, ci], dtr = c.TrailEdge[cj, ci], F = c.Forest[cj, ci];
                bool sea = c.WetLvl[cj, ci] < OceanY + 0.5f && dw < 70f;
                if (dw < 5.5f || dtr < 3f || c.DamDist[cj, ci] < 16f || hh < OceanY + 3f || slope > 38f)
                {
                    continue;
                }

                float n1 = Fbm(x / 40f, z / 40f, 601, 3), n2 = Fbm(x / 22f, z / 22f, 607, 2);
                float pick = (float)rng.NextDouble();
                if (F > 0.12f && pick < F * 0.55f && free(x, z, 4.2f))
                {
                    int proto;
                    float lo = 0.8f, hi = 1.25f;
                    if (hh < 27f)
                    {
                        proto = PickWeighted(rng, 2f, 5f, 3f) == 0 ? TBirch + rng.Next(3) : PickWeighted(rng, 3f, 1f) == 0 ? TCommon + rng.Next(3) : TCherry + rng.Next(2);
                    }
                    else if (hh < 34f)
                    {
                        int g = PickWeighted(rng, 40f, 4f, 34f, 6f, 16f);
                        proto = g == 0 ? TCommon + rng.Next(3) : g == 1 ? TTall + rng.Next(2) : g == 2 ? TPine + rng.Next(3) : g == 3 ? TBirch + rng.Next(3) : TGiant + rng.Next(2);
                    }
                    else if (hh < 46f)
                    {
                        int g = PickWeighted(rng, 58f, 27f, 3f, 12f);
                        proto = g == 0 ? TPine + rng.Next(3) : g == 1 ? TGiant + rng.Next(2) : g == 2 ? TTall + rng.Next(2) : TCommon + rng.Next(3);
                    }
                    else
                    {
                        int g = PickWeighted(rng, 45f, 25f, 20f, 10f);
                        proto = g == 0 ? TPine + rng.Next(3) : g == 1 ? TTwisted + rng.Next(2) : g == 2 ? TDead + rng.Next(2) : TGiant + rng.Next(2);
                        lo = 0.65f;
                        hi = 0.95f;
                    }

                    list.Add(MakeTree(rng, x, z, proto, lo, hi));
                    reserve(x, z);
                    forest++;
                    continue;
                }

                if (!sea && F < 0.12f && dw > 6.5f && dw < 34f && pick < 0.4f * Sm(0.3f, 0.55f, n1) && free(x, z, 6f) && hh < 40f)
                {
                    int g = PickWeighted(rng, 24f, 9f, 44f, 23f);
                    int proto = g == 0 ? TBirch + rng.Next(3) : g == 1 ? TCherry + rng.Next(2) : g == 2 ? TCommon + rng.Next(3) : TGiant + rng.Next(2);
                    list.Add(MakeTree(rng, x, z, proto, 0.85f, 1.2f));
                    reserve(x, z);
                    riparian++;
                    continue;
                }

                if (hh > 44f && slope < 30f && F < 0.3f && pick < 0.1f && free(x, z, 8f))
                {
                    list.Add(MakeTree(rng, x, z, rng.Next(2) == 0 ? TTwisted + rng.Next(2) : TDead + rng.Next(2), 0.7f, 1.0f));
                    reserve(x, z);
                    high++;
                    continue;
                }

                if (!sea && F < 0.12f && hh > 16.5f && slope < 25f && pick < 0.1f * Sm(0.4f, 0.65f, n2) && free(x, z, 9f))
                {
                    int g = PickWeighted(rng, 50f, 27f, 7f, 16f);
                    int proto = g == 0 ? TCommon + rng.Next(3) : g == 1 ? TBirch + rng.Next(3) : g == 2 ? TCherry + rng.Next(2) : TGiant + rng.Next(2);
                    list.Add(MakeTree(rng, x, z, proto, 0.85f, 1.2f));
                    reserve(x, z);
                    meadow++;
                }
            }
        }

        // bushes along forest edges, in meadows and by the water; small rocks anywhere dry
        const float cellB = 4f;
        for (float gz = 0f; gz < Size; gz += cellB)
        {
            for (float gx = 0f; gx < Size; gx += cellB)
            {
                float x = gx + (float)rng.NextDouble() * cellB, z = gz + (float)rng.NextDouble() * cellB;
                if (x < 3f || z < 3f || x > Size - 3f || z > Size - 3f || EditWeight(x, z) < 0.2f)
                {
                    continue;
                }

                int ci = Mathf.Clamp(Mathf.RoundToInt(x / Cell), 0, N - 1), cj = Mathf.Clamp(Mathf.RoundToInt(z / Cell), 0, N - 1);
                float hh = c.H[cj, ci], slope = c.Slope[cj, ci], dw = c.WetDist[cj, ci], dtr = c.TrailEdge[cj, ci], F = c.Forest[cj, ci];
                bool sea = c.WetLvl[cj, ci] < OceanY + 0.5f && dw < 70f;
                if (dw < 3.5f || dtr < 1.8f || c.DamDist[cj, ci] < 14f || hh < OceanY + 4f || slope > 34f)
                {
                    continue;
                }

                float n = Fbm(x / 18f, z / 18f, 613, 2);
                float edge = Sm(0.03f, 0.2f, F) * (1f - Sm(0.35f, 0.7f, F));
                float prob = edge * 0.45f + (F < 0.05f ? 0.04f : 0f) + (!sea && dw < 20f ? 0.12f : 0f);
                if (rng.NextDouble() < prob * Sm(0.3f, 0.6f, n) && free(x, z, 2.5f))
                {
                    list.Add(MakeTree(rng, x, z, TBush + PickBush(rng), 0.8f, 1.3f));
                    reserve(x, z);
                    bushes++;
                    continue;
                }

                double pr = rng.NextDouble();
                float rockProb = (slope > 20f ? 0.03f : 0.008f) + (hh > 44f ? 0.03f : 0f);
                if (dw > 6f && pr < rockProb && free(x, z, 5f))
                {
                    int proto = pr < rockProb * 0.2f ? TRock + rng.Next(2) : TRock + 2 + rng.Next(4);
                    list.Add(MakeTree(rng, x, z, proto, 0.7f, 1.4f));
                    reserve(x, z);
                    rocks++;
                }
            }
        }

        // riprap, spillway boulders and a few big stones along the reservoir shore, without colliders (the water edge must stay castable)
        var dam = Poly.Make(DamCrest);
        for (float sd = 6f; sd < dam.Len - 6f; sd += 4.5f)
        {
            Vector2 p = dam.Pos(sd), t = dam.Tan(sd), nrm = new Vector2(-t.y, t.x);
            if (nrm.y < 0f)
            {
                nrm = -nrm;
            }

            for (float off = 3.6f; off < 12f; off += 0.6f)
            {
                Vector2 q = p + nrm * off;
                float gh = Samp(c.H, q.x, q.y);
                if (gh < ReservoirY + 0.4f && gh > ReservoirY - 0.2f)
                {
                    float jx = (float)(rng.NextDouble() - 0.5) * 1.5f;
                    list.Add(MakeTree(rng, q.x + jx, q.y, TRockNc + rng.Next(4), 0.55f, 0.9f));
                    break;
                }
            }
        }

        log.AppendLine("trees: forest " + forest + ", riparian " + riparian + ", high " + high + ", meadow " + meadow + ", bushes " + bushes
            + ", rocks " + rocks + ", total " + list.Count);
        counts = list.Count;
        return list;
    }

    private static void ScatterDetails(TerrainData td, VegContext c, System.Text.StringBuilder log)
    {
        int res = td.detailResolution;
        var layers = new int[DetailMesh.Length][,];
        for (int k = 0; k < layers.Length; k++)
        {
            layers[k] = new int[res, res];
        }

        var totals = new long[DetailMesh.Length];
        float cell = Size / res;
        for (int j = 0; j < res; j++)
        {
            for (int i = 0; i < res; i++)
            {
                float x = (i + 0.5f) * cell, z = (j + 0.5f) * cell;
                if (EditWeight(x, z) < 0.2f)
                {
                    continue;
                }

                int ci = Mathf.Clamp(Mathf.RoundToInt(x / Cell), 0, N - 1), cj = Mathf.Clamp(Mathf.RoundToInt(z / Cell), 0, N - 1);
                float hh = c.H[cj, ci], slope = c.Slope[cj, ci], dw = c.WetDist[cj, ci], dtr = c.TrailEdge[cj, ci], F = c.Forest[cj, ci];
                bool sea = c.WetLvl[cj, ci] < OceanY + 0.5f && dw < 70f;
                float ha = hh - c.WetLvl[cj, ci];
                if (dw < 0.6f || dtr < 0.8f || slope > 36f || c.DamDist[cj, ci] < 3.5f)
                {
                    continue;
                }

                float rnd = Hash(i, j, 77);
                float meadow = (sea ? 0f : 1f) * (1f - Sm(0.3f, 0.75f, F)) * Sm(16f, 17.5f, hh) * (1f - Sm(28f, 36f, slope));
                float n1 = VNoise(x / 9f, z / 9f, 701), n2 = Fbm(x / 14f, z / 14f, 703, 2), n3 = Fbm(x / 11f, z / 11f, 709, 2), n4 = Fbm(x / 16f, z / 16f, 711, 2);
                float wet = 1f - Sm(8f, 30f, dw);
                float beach = sea && ha > 1.2f && ha < 6.5f ? 1f : 0f;

                Action<int, float, int> put = (layer, dens, max) =>
                {
                    int cnt = (int)(Mathf.Clamp01(dens) * max + Hash(i, j, 90 + layer));
                    if (cnt > 0)
                    {
                        layers[layer][j, i] = Mathf.Min(cnt, max);
                        totals[layer] += cnt;
                    }
                };

                put(0, meadow * (0.3f + 0.4f * n1), 2);
                put(1, meadow * Sm(0.5f, 0.72f, n2), 1);
                put(2, meadow * Sm(0.55f, 0.78f, n3), 1);
                put(3, meadow * wet * Sm(0.35f, 0.62f, n4), 2);
                put(4, Mathf.Max(beach * 0.8f * Sm(0.35f, 0.6f, n2), meadow * Sm(0.72f, 0.88f, n3) * 0.7f), 2);
                put(5, meadow * Sm(0.62f, 0.82f, n4) * 0.9f, 1);
                for (int f = 0; f < 5; f++)
                {
                    float nf = VNoise(x / 6.5f, z / 6.5f, 720 + f * 11);
                    put(6 + f, meadow * Sm(0.76f + 0.01f * f, 0.86f, nf) * (f == 4 ? 0.5f + 0.5f * wet : 1f), 1);
                }

                float understory = Sm(0.1f, 0.4f, F);
                put(11, understory * Sm(0.55f, 0.8f, n2) * 0.3f, 1);
                put(12, understory * Sm(0.6f, 0.85f, n3) * 0.3f, 1);
                put(13, (sea ? 0f : 1f) * (1f - Sm(3f, 16f, dw)) * Sm(0.5f, 0.75f, n4) * 0.5f, 1);
                put(14, Sm(0.03f, 0.15f, F) * (1f - Sm(0.3f, 0.5f, F)) * Sm(0.6f, 0.8f, n3) * 0.4f, 1);
                put(15, Sm(0.3f, 0.6f, F) * 0.025f, 1);
                put(16, Sm(0.3f, 0.6f, F) * 0.02f, 1);
                float pebbles = sea ? (ha < 2.5f ? 0.05f : 0f) : (dw < 4f ? 0.08f : 0f) + (dtr < 1.6f ? 0.03f : 0f);
                put(17, pebbles, 1);
                put(18, pebbles * 0.7f, 1);
                put(19, pebbles * 0.5f, 1);
            }
        }

        for (int k = 0; k < layers.Length; k++)
        {
            td.SetDetailLayer(0, 0, k, layers[k]);
            log.AppendLine("detail " + DetailMesh[k] + ": " + totals[k]);
        }
    }

    /// Prints the scatter inputs at a point (debug).
    public static string VegDebug(float x, float z)
    {
        var td = Terrain.activeTerrain.terrainData;
        var raw = td.GetHeights(0, 0, N, N);
        var h = new float[N, N];
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                h[j, i] = raw[j, i] * HMax;
            }
        }

        var c = BuildVegContext(h, WaterInfo.Load(Scratch + "water.txt"));
        int ci = Mathf.RoundToInt(x / Cell), cj = Mathf.RoundToInt(z / Cell);
        return "h=" + c.H[cj, ci] + " slope=" + c.Slope[cj, ci] + " wetDist=" + c.WetDist[cj, ci] + " lvl=" + c.WetLvl[cj, ci] + " trailEdge="
            + c.TrailEdge[cj, ci] + " dam=" + c.DamDist[cj, ci] + " forest=" + c.Forest[cj, ci] + " edit=" + EditWeight(x, z);
    }

    /// Sets the tree and detail palettes on the terrain and scatters the reserve's vegetation (city rect untouched).
    public static string Vegetation(bool apply)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var log = new System.Text.StringBuilder();
        var terrain = Terrain.activeTerrain;
        var td = terrain.terrainData;
        var raw = td.GetHeights(0, 0, N, N);
        var h = new float[N, N];
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                h[j, i] = raw[j, i] * HMax;
            }
        }

        var water = WaterInfo.Load(Scratch + "water.txt");
        var ctx = BuildVegContext(h, water);
        log.AppendLine("context " + sw.ElapsedMilliseconds + " ms");
        var trees = ScatterTrees(ctx, log);

        if (!apply)
        {
            return log + "dry run only";
        }

        Undo.RegisterCompleteObjectUndo(td, "Reserve vegetation");
        var protos = new TreePrototype[TreeMesh.Length];
        for (int k = 0; k < protos.Length; k++)
        {
            protos[k] = new TreePrototype
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ReserveDir + "Prefabs/Trees/RT_" + TreeMesh[k] + ".prefab"),
                bendFactor = 0f
            };
        }

        td.treePrototypes = protos;
        td.SetTreeInstances(trees.ToArray(), true);

        td.SetDetailResolution(1024, 16);
        td.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
        var dps = new DetailPrototype[DetailMesh.Length];
        for (int k = 0; k < dps.Length; k++)
        {
            var sc = DetailScale[k];
            dps[k] = new DetailPrototype
            {
                prototype = AssetDatabase.LoadAssetAtPath<GameObject>(ReserveDir + "Prefabs/Details/RD_" + DetailMesh[k] + ".prefab"),
                usePrototypeMesh = true,
                useInstancing = true,
                renderMode = DetailRenderMode.VertexLit,
                minWidth = sc[0],
                maxWidth = sc[1],
                minHeight = sc[2],
                maxHeight = sc[3],
                noiseSpread = 0.35f,
                alignToGround = k >= 11 ? 0.3f : 0f,
                positionJitter = 0.85f,
                holeEdgePadding = 0f
            };
        }

        td.detailPrototypes = dps;
        ScatterDetails(td, ctx, log);

        terrain.drawTreesAndFoliage = true;
        terrain.treeDistance = 220f;
        terrain.treeBillboardDistance = 130f;
        terrain.treeCrossFadeLength = 25f;
        terrain.treeMaximumFullLODCount = 150;
        terrain.detailObjectDistance = 45f;
        terrain.detailObjectDensity = 0.75f;
        terrain.drawInstanced = true;
        EditorUtility.SetDirty(td);
        EditorUtility.SetDirty(terrain);
        AssetDatabase.SaveAssetIfDirty(td);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return log + "vegetation applied in " + sw.ElapsedMilliseconds + " ms";
    }

    // ------------------------------------------------------------------------------------------------
    // Town outskirts. Use the saved terrain rather than rebuilding the reserve from the original snapshot.

    /// Adds planting to the gap left around town by Vegetation. Pass false to preview the counts.
    public static string TownVegetation(bool apply)
    {
        var terrain = Terrain.activeTerrain;
        var td = terrain ? terrain.terrainData : null;
        var nav = UnityEngine.Object.FindAnyObjectByType<Unity.AI.Navigation.NavMeshSurface>();
        if (EditorApplication.isPlaying || !td || !nav || AssetDatabase.GetAssetPath(td) != TerrainDir + "ReserveTerrain.asset"
            || terrain.transform.position != Vector3.zero || td.size.x != Size || td.size.z != Size)
        {
            throw new InvalidOperationException("Open FishingReserve in Edit Mode.");
        }

        var trees = td.treePrototypes;
        var details = td.detailPrototypes;
        if (trees.Length < TreeMesh.Length || details.Length < DetailMesh.Length || td.alphamapLayers < 8)
        {
            throw new InvalidOperationException("Check the reserve terrain palettes.");
        }
        for (int k = 0; k < TreeMesh.Length; k++)
        {
            if (trees[k].prefab.name != "RT_" + TreeMesh[k]) throw new InvalidOperationException("Check tree palette.");
        }
        for (int k = 0; k < DetailMesh.Length; k++)
        {
            if (details[k].prototype.name != "RD_" + DetailMesh[k]) throw new InvalidOperationException("Check detail palette.");
        }

        // The middle blocks and park are landscaped by hand. Include houses projecting past the street grid.
        var plots = new List<Bounds> { new Bounds(new Vector3(503f, 0f, 230f), new Vector3(116f, 0f, 104f)) };
        foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>())
        {
            if (!r.transform.root.name.StartsWith("PFB_House")) continue;
            var b = r.bounds;
            b.center = new Vector3(b.center.x, 0f, b.center.z);
            plots.Add(b);
        }

        // Sample the actual road splines, including the curved road that leaves town to the north.
        var verges = new List<Vector3>();
        foreach (var road in UnityEngine.Object.FindObjectsByType<CatQuarium.Environment.World.Road>())
        {
            float radius = road.Width * 0.5f + road.PavementWidth;
            foreach (var spline in road.GetComponent<SplineContainer>().Splines)
            {
                int steps = Mathf.CeilToInt(spline.GetLength());
                for (int k = 0; k <= steps && steps > 0; k++)
                {
                    var p = road.transform.TransformPoint(spline.EvaluatePosition(k / (float)steps));
                    if (p.z < CityZ0 - CityFeather || p.z > CityZ1 + CityFeather) continue;
                    verges.Add(new Vector3(p.x, radius, p.z));
                }
            }
        }

        int res = td.detailResolution;
        float cell = Size / res;
        int x0 = (int)((CityX0 - CityFeather) / cell), z0 = (int)((CityZ0 - CityFeather) / cell);
        int width = res - x0, height = Mathf.CeilToInt((CityZ1 + CityFeather) / cell) - z0;
        var clearance = new float[height, width];
        var layers = new int[13][,]; // grass through ferns, in DetailMesh order
        var changed = new bool[layers.Length];
        for (int k = 0; k < layers.Length; k++)
        {
            layers[k] = td.GetDetailLayer(x0, z0, width, height, k);
        }

        int alpha = td.alphamapResolution;
        var paint = td.GetAlphamaps(0, 0, alpha, alpha);
        var navBounds = new Bounds(nav.transform.TransformPoint(nav.center), nav.size);
        var list = new List<TreeInstance>(td.treeInstances);
        int added = 0, trunks = 0, shrubs = 0;
        float Grove(float x, float z) => Sm(0.38f, 0.66f, Fbm(x / 31f, z / 31f, 811, 3));

        for (int j = 0; j < height; j++)
        {
            for (int i = 0; i < width; i++)
            {
                float x = (x0 + i + 0.5f) * cell, z = (z0 + j + 0.5f) * cell;
                if (EditWeight(x, z) >= 0.2f) continue;
                int ax = (int)(x / Size * alpha), az = (int)(z / Size * alpha);
                if (paint[az, ax, 1] + paint[az, ax, 4] + paint[az, ax, 5] < 0.85f) continue;
                float h = td.GetInterpolatedHeight(x / Size, z / Size);
                if (h < OceanY + 1.8f || td.GetSteepness(x / Size, z / Size) > 35f) continue;

                var point = new Vector3(x, 0f, z);
                float dist = float.MaxValue;
                foreach (var b in plots) dist = Mathf.Min(dist, b.SqrDistance(point));
                float garden = Mathf.Sqrt(dist);
                if (garden < 2.6f) continue;
                float gap = garden;
                foreach (var v in verges)
                {
                    if (Mathf.Abs(x - v.x) > 17f || Mathf.Abs(z - v.z) > 17f) continue;
                    gap = Mathf.Min(gap, Mathf.Sqrt((x - v.x) * (x - v.x) + (z - v.z) * (z - v.z)) - v.y);
                }
                // The dirt track between the street and the fork is painted directly on the ground.
                if (x < 446f) gap = Mathf.Min(gap, Mathf.Abs(z - 239f) - 2.7f);
                if (gap < 1.25f) continue;
                clearance[j, i] = gap;

                float wild = Sm(3f, 20f, garden);
                float dunes = 1f - Sm(15f, 18f, h);
                float patches = Fbm(x / 14f, z / 14f, 703, 2);
                float cover = Sm(1.25f, 4f, gap) * Sm(2.6f, 8f, garden);
                // Break up the meadow, with wider clearings on the slope facing the sea.
                float breaks = Sm(0.42f, 0.78f, VNoise(x / 15f, z / 15f, 715));
                float grass = cover * (0.3f + 0.7f * wild) * (1f - 0.75f * dunes);
                grass *= 1f - breaks * Mathf.Lerp(0.78f, 0.4f, Sm(148f, 185f, z));
                float grove = Grove(x, z);
                float meadow = grass * (1f - 0.5f * grove);

                void Plant(int k, float density)
                {
                    int n = (int)(density + Hash(x0 + i, z0 + j, 90 + k));
                    if (n <= layers[k][j, i]) return;
                    added += n - layers[k][j, i];
                    changed[k] = true;
                    layers[k][j, i] = n;
                }

                Plant(0, grass * (0.64f + 0.8f * VNoise(x / 9f, z / 9f, 701)));
                Plant(1, meadow * Sm(0.5f, 0.72f, patches));
                Plant(2, meadow * Sm(0.55f, 0.78f, Fbm(x / 11f, z / 11f, 709, 2)));
                Plant(4, cover * dunes * Sm(0.4f, 0.65f, patches));
                Plant(5, meadow * Sm(0.62f, 0.82f, Fbm(x / 16f, z / 16f, 711, 2)) * 0.8f);
                for (int f = 0; f < 5; f++)
                {
                    float blooms = VNoise(x / 6.5f, z / 6.5f, 720 + f * 11);
                    Plant(6 + f, meadow * Sm(0.74f, 0.89f, blooms));
                }
                if (gap > 2.5f && h > 19f)
                {
                    Plant(11, grass * grove * Sm(0.54f, 0.8f, patches) * 0.22f);
                    Plant(12, grass * grove * Sm(0.58f, 0.76f, 1f - patches) * 0.3f);
                }
            }
        }

        // Separate trunks from the baked pedestrian area. Small flowering bushes soften the edge of the lawns.
        var rng = new System.Random(4267);
        void Place(float x, float z, bool tree, int prototype = -1)
        {
            if (x > Size - (tree ? 4f : 2f) || z >= (z0 + height) * cell) return;
            float gap = clearance[(int)(z / cell) - z0, (int)(x / cell) - x0];
            if (gap < (tree ? 5.8f : 3f)) return;
            float h = td.GetInterpolatedHeight(x / Size, z / Size);
            if (h < (tree ? 17f : 15.5f)) return;
            var p = new Vector3(x, navBounds.center.y, z);
            if (tree && navBounds.SqrDistance(p) < 4f) return;
            if (prototype < 0)
            {
                float grove = Grove(x, z);
                float chance = tree ? 0.10f + 0.58f * grove : 0.07f + 0.19f * grove;
                if (rng.NextDouble() > chance) return;
                if (tree)
                {
                    int pick = PickWeighted(rng, 45, 30, 15, 10);
                    prototype = pick == 0 ? TCommon + rng.Next(3) : pick == 1 ? TPine + rng.Next(3)
                        : pick == 2 ? TBirch + rng.Next(3) : TCherry;
                }
                else prototype = TBush + PickBush(rng);
            }

            bool small = !tree && (gap < 7f || navBounds.Contains(p));
            var plant = MakeTree(rng, x, z, prototype, small ? 0.4f : 0.73f, small ? 0.62f : 1.12f);
            plant.position.y = h / td.size.y;
            // Draw all random values before testing existing instances so a repeat uses the same candidates.
            if (EditWeight(x, z) >= 0.2f) return;
            float spacing = tree ? 5.4f : 2f;
            foreach (var other in list)
            {
                Vector3 d = (other.position - plant.position) * Size;
                if (d.x * d.x + d.z * d.z < spacing * spacing) return;
            }
            list.Add(plant);
            if (tree) trunks++;
            else shrubs++;
        }

        void Scatter(bool tree, float step)
        {
            for (float row = z0 * cell; row < CityZ1 + CityFeather; row += step)
            {
                for (float col = x0 * cell; col < Size; col += step)
                {
                    Place(col + (float)rng.NextDouble() * step, row + (float)rng.NextDouble() * step, tree);
                }
            }
        }

        Scatter(true, 5.4f);
        // Stagger two broadleaf trees either side of the gate track, keeping the signpost visible.
        Place(414f, 249f, true, TCommon + 1);
        Place(418.5f, 229.5f, true, TCommon);
        Scatter(false, 3.6f);
        if (apply && trunks + shrubs + added > 0)
        {
            Undo.RegisterCompleteObjectUndo(td, "Plant town outskirts");
            if (trunks + shrubs > 0) td.SetTreeInstances(list.ToArray(), false);
            for (int k = 0; k < layers.Length; k++)
            {
                if (changed[k]) td.SetDetailLayer(x0, z0, k, layers[k]);
            }
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssetIfDirty(td);
            terrain.Flush();
            SceneView.RepaintAll();
        }
        return $"{(apply ? "Added" : "Preview")}: {trunks} trees, {shrubs} bushes, {added} details.";
    }

    // ------------------------------------------------------------------------------------------------
    // splat paint

    private static readonly Vector2 ReservoirSeed = new Vector2(195f, 297f);
    private const float ReservoirMinZ = 262f; // keeps the flood fill from running down the spillway chute

    /// Patchy forest density 0..1 (altitude window, slope, large clumps, clearing around the gate). Shared by paint and scatter.
    public static float ForestField(float x, float z, float h, float slopeDeg)
    {
        float alt = Sm(27f, 33f, h) * (1f - Sm(50f, 56f, h));
        float clump = Sm(0.44f, 0.60f, Fbm(x / 55f, z / 55f, 301, 4));
        float grove = Sm(0.62f, 0.72f, Fbm(x / 38f, z / 38f, 311, 3)) * Sm(15.5f, 19f, h) * (1f - Sm(26f, 30f, h));
        float f = Mathf.Max(alt * clump, grove * 0.85f);
        float steep = 1f - Sm(34f, 44f, slopeDeg);
        float toGate = Mathf.Sqrt((x - Gate.x) * (x - Gate.x) + (z - Gate.y) * (z - Gate.y));
        return f * steep * Sm(28f, 75f, toGate);
    }

    private static float SlopeDeg(float[,] h, float x, float z)
    {
        float d = Cell * 1.5f;
        float gx = (Samp(h, x + d, z) - Samp(h, x - d, z)) / (2f * d);
        float gz = (Samp(h, x, z + d) - Samp(h, x, z - d)) / (2f * d);
        return Mathf.Atan(Mathf.Sqrt(gx * gx + gz * gz)) * Mathf.Rad2Deg;
    }

    private static void Flood(float[,] h, bool[,] wet, float[,] lvl, float level, Vector2 seed, float minZ)
    {
        int si = Mathf.RoundToInt(seed.x / Cell), sj = Mathf.RoundToInt(seed.y / Cell);
        var q = new Queue<int>();
        q.Enqueue(sj * N + si);
        wet[sj, si] = true;
        lvl[sj, si] = level;
        while (q.Count > 0)
        {
            int c = q.Dequeue();
            int ci = c % N, cj = c / N;
            for (int k = 0; k < 4; k++)
            {
                int ni = ci + (k == 0 ? 1 : k == 1 ? -1 : 0), nj = cj + (k == 2 ? 1 : k == 3 ? -1 : 0);
                if (ni < 0 || nj < 0 || ni >= N || nj >= N || wet[nj, ni] || h[nj, ni] >= level || nj * Cell < minZ)
                {
                    continue;
                }

                wet[nj, ni] = true;
                lvl[nj, ni] = level;
                q.Enqueue(nj * N + ni);
            }
        }
    }

    /// Distance (m) to the nearest water surface and that water's level. Reservoir and sea by flood fill, river from its level map.
    private static void WetField(float[,] h, WaterInfo water, out float[,] dist, out float[,] lvl)
    {
        var wet = new bool[N, N];
        lvl = new float[N, N];
        Flood(h, wet, lvl, ReservoirY, ReservoirSeed, ReservoirMinZ);
        Flood(h, wet, lvl, OceanY, new Vector2(300f, 5f), 0f);
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                float l = water.Level[j, i];
                if (!wet[j, i] && !float.IsNaN(l) && l > h[j, i])
                {
                    wet[j, i] = true;
                    lvl[j, i] = l;
                }
            }
        }

        dist = new float[N, N];
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                dist[j, i] = wet[j, i] ? 0f : 1e6f;
            }
        }

        float[] dx = { -1, 0, -1, 1 };
        float[] dz = { 0, -1, -1, -1 };
        for (int pass = 0; pass < 2; pass++)
        {
            int j0 = pass == 0 ? 0 : N - 1, j1 = pass == 0 ? N : -1, js = pass == 0 ? 1 : -1;
            for (int j = j0; j != j1; j += js)
            {
                for (int i = pass == 0 ? 0 : N - 1; i != (pass == 0 ? N : -1); i += js)
                {
                    for (int k = 0; k < 4; k++)
                    {
                        int ni = i + (int)dx[k] * js, nj = j + (int)dz[k] * js;
                        if (ni < 0 || nj < 0 || ni >= N || nj >= N)
                        {
                            continue;
                        }

                        float cand = dist[nj, ni] + ((k < 2) ? Cell : Cell * 1.4142f);
                        if (cand < dist[j, i])
                        {
                            dist[j, i] = cand;
                            lvl[j, i] = lvl[nj, ni];
                        }
                    }
                }
            }
        }
    }

    /// Adds the four new terrain layers to the terrain and paints the whole splat map for the reserve (city rect untouched).
    public static string Splat(bool apply)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var log = new System.Text.StringBuilder();
        var terrain = Terrain.activeTerrain;
        var td = terrain.terrainData;
        var raw = td.GetHeights(0, 0, N, N);
        var h = new float[N, N];
        for (int j = 0; j < N; j++)
        {
            for (int i = 0; i < N; i++)
            {
                h[j, i] = raw[j, i] * HMax;
            }
        }

        var water = WaterInfo.Load(Scratch + "water.txt");
        WetField(h, water, out var wetDist, out var wetLvl);

        // layer set: the original four stay in their original order, the new four are appended
        var cur = td.terrainLayers;
        var layers = new TerrainLayer[8];
        for (int k = 0; k < 4; k++)
        {
            layers[k] = cur[k];
        }

        string[] added = { "Meadow", "ForestFloor", "Cliff", "Trail" };
        for (int k = 0; k < 4; k++)
        {
            layers[4 + k] = AssetDatabase.LoadAssetAtPath<TerrainLayer>(TerrainDir + added[k] + ".terrainlayer");
        }

        int iSand = -1, iRock = -1;
        for (int k = 0; k < 4; k++)
        {
            string nm = layers[k].name;
            iSand = nm == "Sand" ? k : iSand;
            iRock = nm == "Rock" ? k : iRock;
            log.AppendLine("orig layer " + k + " = " + nm);
        }

        const int iMeadow = 4, iForest = 5, iCliff = 6, iTrail = 7;
        if (iSand < 0 || iRock < 0 || layers[4] == null || layers[7] == null)
        {
            return log + "missing layers";
        }

        // original splat
        int a = td.alphamapResolution;
        var ob = File.ReadAllBytes(Snap + "alpha.f32");
        var orig = new float[a, a, 4];
        Buffer.BlockCopy(ob, 0, orig, 0, ob.Length);

        // trail and dam distance fields
        var trails = LoadTrails(out var trailNames);
        var tField = new float[trails.Length][,];
        for (int k = 0; k < trails.Length; k++)
        {
            trails[k].Field(10f, out tField[k], out _);
        }

        Poly.Make(DamCrest).Field(16f, out var damDist, out _);

        var result = new float[a, a, 8];
        var w = new float[8];
        float cellA = Size / a;
        float maxCityDiff = 0f;
        var counts = new int[8];
        var prev = new Color32[a * a];
        Color32[] pal =
        {
            new Color32(225, 200, 140, 255), new Color32(120, 200, 90, 255), new Color32(130, 130, 135, 255),
            new Color32(150, 110, 70, 255), new Color32(110, 190, 70, 255), new Color32(25, 80, 35, 255),
            new Color32(90, 70, 60, 255), new Color32(220, 120, 40, 255)
        };

        for (int j = 0; j < a; j++)
        {
            for (int i = 0; i < a; i++)
            {
                float x = (i + 0.5f) * cellA, z = (j + 0.5f) * cellA;
                float ew = EditWeight(x, z);
                if (ew <= 0f)
                {
                    for (int k = 0; k < 4; k++)
                    {
                        result[j, i, k] = orig[j, i, k];
                    }

                    prev[j * a + i] = pal[1];
                    continue;
                }

                float hh = Samp(h, x, z);
                float slope = SlopeDeg(h, x, z);
                float n1 = Fbm(x / 30f, z / 30f, 401, 3);
                float n2 = Fbm(x / 6f, z / 6f, 411, 2);
                float dw = Samp(wetDist, x, z);
                float lv = wetLvl[Mathf.Clamp(Mathf.RoundToInt(z / Cell), 0, N - 1), Mathf.Clamp(Mathf.RoundToInt(x / Cell), 0, N - 1)];
                float ha = hh - lv;
                bool sea = lv < OceanY + 0.5f;

                for (int k = 0; k < 8; k++)
                {
                    w[k] = 0f;
                }

                w[iMeadow] = 1f;
                Action<int, float> paint = (layer, amount) =>
                {
                    amount = Mathf.Clamp01(amount);
                    for (int k = 0; k < 8; k++)
                    {
                        w[k] *= 1f - amount;
                    }

                    w[layer] += amount;
                };

                float forest = ForestField(x, z, hh, slope);
                paint(iForest, Sm(0.1f, 0.5f, forest) * 0.95f);
                paint(iRock, Sm(30f, 38f, slope + (n1 - 0.5f) * 6f) * 0.9f);
                paint(iRock, Sm(50f, 58f, hh + (n2 - 0.5f) * 6f) * 0.7f * (1f - forest));
                paint(iCliff, Sm(40f, 50f, slope + (n1 - 0.5f) * 6f));

                // shores and beach
                if (sea)
                {
                    float beach = (1f - Sm(22f, 34f, dw + (n1 - 0.5f) * 14f)) * (1f - Sm(5f, 9f, ha));
                    paint(iSand, beach);
                }
                else
                {
                    float bank = (1f - Sm(0.5f, 3.5f, dw + (n2 - 0.5f) * 2.5f)) * (slope < 28f ? 1f : 0.3f);
                    paint(iSand, bank * 0.7f);
                }

                if (dw < 0.4f)
                {
                    paint(iSand, 1f);
                    if (!sea)
                    {
                        // river and reservoir beds: gravel patches, mud where the water is deep
                        paint(iRock, Sm(0.38f, 0.62f, n1 + (n2 - 0.5f) * 0.3f) * 0.85f);
                        paint(iTrail, Sm(2f, 5f, -ha) * 0.8f);
                    }
                }

                // dam: riprap on the water side, gravel crest
                float dd = Samp(damDist, x, z);
                if (dd < 12f && dw < 14f && hh > ReservoirY - 2f && hh < CrestY + 0.3f && !sea)
                {
                    paint(iRock, (1f - Sm(5f, 11f, dd)) * Sm(0f, 3f, dw) * 0.85f);
                }

                if (dd < 3.4f && hh > CrestY - 0.8f)
                {
                    paint(iTrail, 1f - Sm(2.3f, 3.4f, dd));
                }

                // trails on top (never underwater)
                for (int k = 0; k < trails.Length; k++)
                {
                    float dT = Samp(tField[k], x, z);
                    float half = trails[k].A[0];
                    float t = 1f - Sm(half * 0.6f, half * 1.35f, dT + (n2 - 0.5f) * 0.8f);
                    if (dw > 0.4f)
                    {
                        paint(iTrail, t);
                    }
                }

                float sum = 0f;
                for (int k = 0; k < 8; k++)
                {
                    sum += w[k];
                }

                int best = 0;
                for (int k = 0; k < 8; k++)
                {
                    float nw = w[k] / sum;
                    float o = k < 4 ? orig[j, i, k] : 0f;
                    result[j, i, k] = Mathf.Lerp(o, nw, ew);
                    if (result[j, i, k] > result[j, i, best])
                    {
                        best = k;
                    }
                }

                counts[best]++;
                prev[j * a + i] = pal[best];
            }
        }

        // check: the city rectangle must equal the original splat exactly
        for (int j = 0; j < a; j++)
        {
            for (int i = 0; i < a; i++)
            {
                float x = (i + 0.5f) * cellA, z = (j + 0.5f) * cellA;
                if (EditWeight(x, z) > 0f)
                {
                    continue;
                }

                for (int k = 0; k < 8; k++)
                {
                    float o = k < 4 ? orig[j, i, k] : 0f;
                    maxCityDiff = Mathf.Max(maxCityDiff, Mathf.Abs(o - result[j, i, k]));
                }
            }
        }

        log.AppendLine("dominant cells per layer: " + string.Join(", ", counts));
        log.AppendLine("max splat diff inside city rect: " + maxCityDiff);

        var tex = new Texture2D(a, a, TextureFormat.RGBA32, false);
        tex.SetPixels32(prev);
        File.WriteAllBytes(Scratch + "prev_splat.png", tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        if (apply)
        {
            Undo.RegisterCompleteObjectUndo(td, "Reserve splat");
            td.terrainLayers = layers;
            td.SetAlphamaps(0, 0, result);
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssetIfDirty(td);
        }

        return log + "splat done in " + sw.ElapsedMilliseconds + " ms, applied=" + apply;
    }

    // ------------------------------------------------------------------------------------------------
    // preview

    private static void Render(float[,] h, WaterInfo water, string path, float x0, float z0, float size, int px, bool slopeMode)
    {
        var tex = new Texture2D(px, px, TextureFormat.RGBA32, false);
        var pix = new Color32[px * px];
        var light = new Vector3(-0.6f, 0.7f, 0.5f).normalized;
        for (int v = 0; v < px; v++)
        {
            float z = z0 + (v + 0.5f) / px * size;
            for (int u = 0; u < px; u++)
            {
                float x = x0 + (u + 0.5f) / px * size;
                float y = Samp(h, x, z);
                float dx = (Samp(h, x + Cell, z) - Samp(h, x - Cell, z)) / (2f * Cell);
                float dz = (Samp(h, x, z + Cell) - Samp(h, x, z - Cell)) / (2f * Cell);
                float slopeDeg = Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
                var nrm = new Vector3(-dx, 1f, -dz).normalized;
                float shade = Mathf.Clamp01(Vector3.Dot(nrm, light) * 0.8f + 0.3f);
                Color c;
                float wl = float.NaN;
                {
                    int ii = Mathf.Clamp(Mathf.RoundToInt(x / Cell), 0, N - 1), jj = Mathf.Clamp(Mathf.RoundToInt(z / Cell), 0, N - 1);
                    wl = water.Level[jj, ii];
                }

                if (slopeMode)
                {
                    if (slopeDeg < 12f) { c = new Color(0.55f, 0.85f, 0.5f); }
                    else if (slopeDeg < 22f) { c = new Color(0.95f, 0.95f, 0.45f); }
                    else if (slopeDeg < 32f) { c = new Color(0.95f, 0.65f, 0.3f); }
                    else if (slopeDeg < 45f) { c = new Color(0.9f, 0.3f, 0.25f); }
                    else { c = new Color(0.7f, 0.1f, 0.7f); }
                    c *= 0.65f + 0.35f * shade;
                }
                else
                {
                    if (y < OceanY) { c = Color.Lerp(new Color(0.05f, 0.2f, 0.45f), new Color(0.2f, 0.5f, 0.75f), y / OceanY); }
                    else if (y < 14f) { c = new Color(0.85f, 0.8f, 0.55f); }
                    else if (y < 30f) { c = Color.Lerp(new Color(0.35f, 0.65f, 0.3f), new Color(0.6f, 0.75f, 0.35f), (y - 14f) / 16f); }
                    else { c = Color.Lerp(new Color(0.6f, 0.55f, 0.35f), new Color(0.95f, 0.95f, 0.95f), (y - 30f) / 30f); }
                    c *= shade;
                    if (Mathf.Abs(y % 5f) < 0.1f * size / 600f + 0.04f) { c *= 0.75f; }
                }

                if (!float.IsNaN(wl) && y < wl + 0.01f)
                {
                    c = Color.Lerp(c, new Color(0.15f, 0.5f, 0.95f), 0.75f);
                }

                c.a = 1f;
                pix[v * px + u] = c;
            }
        }

        // reservoir flood (cells under the level inside the basin)
        // overlays
        var sdf = BasinSdf();
        for (int v = 0; v < px; v++)
        {
            float z = z0 + (v + 0.5f) / px * size;
            for (int u = 0; u < px; u++)
            {
                float x = x0 + (u + 0.5f) / px * size;
                if (x < 60f || x > 360f || z < 200f || z > 460f)
                {
                    continue;
                }

                int ii = Mathf.Clamp(Mathf.RoundToInt(x / Cell), 0, N - 1), jj = Mathf.Clamp(Mathf.RoundToInt(z / Cell), 0, N - 1);
                if (sdf[jj, ii] < 1f && Samp(h, x, z) < ReservoirY)
                {
                    pix[v * px + u] = Color32.Lerp(pix[v * px + u], new Color32(40, 130, 240, 255), 0.75f);
                }
            }
        }

        void Line(Vector2[] pts, Color32 col)
        {
            var poly = Poly.Make(pts);
            for (int k = 0; k < poly.P.Length; k++)
            {
                int u = Mathf.RoundToInt((poly.P[k].x - x0) / size * px);
                int v = Mathf.RoundToInt((poly.P[k].y - z0) / size * px);
                for (int du = -1; du <= 1; du++)
                {
                    for (int dv = -1; dv <= 1; dv++)
                    {
                        int uu = u + du, vv = v + dv;
                        if (uu >= 0 && uu < px && vv >= 0 && vv < px)
                        {
                            pix[vv * px + uu] = col;
                        }
                    }
                }
            }
        }

        if (_trailPolys == null)
        {
            _trailPolys = LoadTrails(out _trailNames);
        }

        foreach (var tp in _trailPolys)
        {
            Line(tp.P, new Color32(255, 80, 20, 255));
        }

        Line(DamCrest, new Color32(255, 255, 0, 255));
        Line(WaterPath, new Color32(0, 255, 255, 255));

        // grid every 50 m
        for (float g = 0f; g <= Size; g += 50f)
        {
            bool major = Mathf.Approximately(g % 100f, 0f);
            int pu = Mathf.RoundToInt((g - x0) / size * px);
            int pv = Mathf.RoundToInt((g - z0) / size * px);
            for (int k = 0; k < px; k++)
            {
                if (pu >= 0 && pu < px && (major || k % 4 == 0)) { pix[k * px + pu] = new Color32(0, 0, 0, 255); }
                if (pv >= 0 && pv < px && (major || k % 4 == 0)) { pix[pv * px + k] = new Color32(0, 0, 0, 255); }
            }
        }

        tex.SetPixels32(pix);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }
}

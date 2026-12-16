using System.Collections.Generic;
using CatQuarium.Environment.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

namespace CatQuarium.Editor.Water
{
    /// Bakes the reserve flow map from the <see cref="WaterFlowSpline"/> objects in the open scene: flow runs along each
    /// spline, its speed follows the slope of the water surface underneath, steep drops leave foam that trails off
    /// downstream, and a spline's last stretch can spread out and fade for an estuary.
    public static class FlowMapBaker
    {
        private const float SampleStep = 1f;
        private const int WaterLayerMask = 1 << 4;

        [MenuItem("Cat-Quarium/Water/Bake Flow Map From Splines")]
        private static void BakeMenu()
        {
            if (!EditorUtility.DisplayDialog("Bake flow map", "This replaces the flow map, including anything painted by hand, with the one "
                + "computed from the flow splines. Continue?", "Bake", "Cancel"))
            {
                return;
            }

            string report = Bake();
            Debug.Log(report);
        }

        /// Bakes every flow spline in the open scene into the flow map asset. Returns a short report.
        public static string Bake()
        {
            var splines = Object.FindObjectsByType<WaterFlowSpline>(FindObjectsInactive.Exclude);
            if (splines.Length == 0)
            {
                return "No WaterFlowSpline objects in the open scene; flow map left as it is.";
            }

            // reservoirs first, the river last, so the river's flow wins where they overlap
            System.Array.Sort(splines, (a, b) => string.CompareOrdinal(a.name, b.name));
            Physics.SyncTransforms();
            var pixels = FlowMapCodec.Blank();
            var flow = new Vector2[pixels.Length];
            var foam = new float[pixels.Length];
            int res = FlowMapCodec.Resolution;
            float px = FlowMapCodec.WorldSize / res;
            var log = new System.Text.StringBuilder();
            foreach (var fs in splines)
            {
                var line = Sample(fs, out float[] speeds, out float[] foams, out float[] widths, log);
                if (line.Count < 2)
                {
                    continue;
                }

                Rasterize(fs, line, speeds, foams, widths, flow, foam, res, px);
            }

            Soften(flow, foam, res, 3);
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = FlowMapCodec.Encode(flow[i], foam[i]);
            }

            FlowMapAsset.Save(pixels);
            return log + "Flow map baked from " + splines.Length + " spline(s) to " + FlowMapAsset.Path;
        }

        private static List<Vector2> Sample(WaterFlowSpline fs, out float[] speeds, out float[] foams, out float[] widths, System.Text.StringBuilder log)
        {
            var container = fs.GetComponent<SplineContainer>();
            var points = new List<Vector2>();
            float length = container.CalculateLength();
            int n = Mathf.Max(2, Mathf.CeilToInt(length / SampleStep) + 1);
            var level = new float[n];
            float lastLevel = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                Vector3 p = container.EvaluatePosition(t);
                points.Add(new Vector2(p.x, p.z));
                if (Physics.Raycast(new Vector3(p.x, 120f, p.z), Vector3.down, out var hit, 200f, WaterLayerMask, QueryTriggerInteraction.Collide))
                {
                    lastLevel = hit.point.y;
                }

                level[i] = lastLevel;
            }

            float step = length / (n - 1);
            var slope = new float[n];
            for (int i = 0; i < n; i++)
            {
                int a = Mathf.Max(0, i - 3), b = Mathf.Min(n - 1, i + 3);
                slope[i] = Mathf.Max(0f, (level[a] - level[b]) / Mathf.Max((b - a) * step, 0.01f));
            }

            slope = Smooth(slope, 4);
            speeds = new float[n];
            foams = new float[n];
            widths = new float[n];
            float run = 0f;
            for (int i = 0; i < n; i++)
            {
                float s = fs.AutoSpeed ? Mathf.Lerp(fs.MinSpeed, fs.MaxSpeed, Smooth01(0.004f, 0.10f, slope[i])) : fs.Speed;
                float w = fs.HalfWidth;
                if (fs.EndFade > 0f)
                {
                    float into = Mathf.Clamp01((i * step - (length - fs.EndFade)) / fs.EndFade);
                    s *= 1f - Smooth01(0f, 1f, into);
                    w *= 1f + 1.6f * into;
                }

                float drop = Smooth01(0.07f, 0.22f, slope[i]);
                run = Mathf.Max(drop, run * Mathf.Pow(0.93f, step));
                speeds[i] = s;
                widths[i] = w;
                foams[i] = Mathf.Clamp01(run * fs.FoamScale);
            }

            log.AppendLine(fs.name + ": " + length.ToString("F0") + " m, level " + level[0].ToString("F1") + " -> " + level[n - 1].ToString("F1"));
            return points;
        }

        private static void Rasterize(WaterFlowSpline fs, List<Vector2> line, float[] speeds, float[] foams, float[] widths, Vector2[] flow, float[] foam,
            int res, float px)
        {
            int n = line.Count;
            var bestD2 = new float[res * res];
            var bestSeg = new int[res * res];
            var bestT = new float[res * res];
            for (int i = 0; i < bestD2.Length; i++)
            {
                bestD2[i] = float.MaxValue;
                bestSeg[i] = -1;
            }

            float maxW = 0f;
            for (int i = 0; i < n; i++)
            {
                maxW = Mathf.Max(maxW, widths[i]);
            }

            float reach = maxW + fs.EdgeFade;
            for (int k = 0; k < n - 1; k++)
            {
                Vector2 a = line[k], b = line[k + 1], seg = b - a;
                float l2 = Mathf.Max(seg.sqrMagnitude, 1e-6f);
                int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - reach) / px));
                int x1 = Mathf.Min(res - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + reach) / px));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - reach) / px));
                int y1 = Mathf.Min(res - 1, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + reach) / px));
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        Vector2 p = FlowMapCodec.PixelToWorld(x, y);
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, seg) / l2);
                        float d2 = (a + seg * t - p).sqrMagnitude;
                        int id = y * res + x;
                        if (d2 < bestD2[id])
                        {
                            bestD2[id] = d2;
                            bestSeg[id] = k;
                            bestT[id] = t;
                        }
                    }
                }
            }

            for (int id = 0; id < bestD2.Length; id++)
            {
                int k = bestSeg[id];
                if (k < 0)
                {
                    continue;
                }

                float t = bestT[id];
                float d = Mathf.Sqrt(bestD2[id]);
                float w = Mathf.Lerp(widths[k], widths[k + 1], t);
                float weight = 1f - Smooth01(w, w + fs.EdgeFade, d);
                if (weight <= 0f)
                {
                    continue;
                }

                Vector2 dir = (line[k + 1] - line[k]).normalized;
                float friction = Mathf.Lerp(0.45f, 1f, 1f - Smooth01(0.3f, 1f, d / Mathf.Max(w, 0.01f)));
                Vector2 v = dir * (Mathf.Lerp(speeds[k], speeds[k + 1], t) * friction);
                flow[id] = Vector2.Lerp(flow[id], v, weight);
                float f = Mathf.Lerp(foams[k], foams[k + 1], t) * weight * (1f - Smooth01(0.6f, 1f, d / Mathf.Max(w, 0.01f)));
                foam[id] = Mathf.Max(foam[id], f);
            }
        }

        /// Two box-blur passes of the given radius (pixels), so the seams between nearest-segment cells disappear.
        private static void Soften(Vector2[] flow, float[] foam, int res, int radius)
        {
            var tmpF = new Vector2[flow.Length];
            var tmpB = new float[foam.Length];
            for (int pass = 0; pass < 2; pass++)
            {
                for (int axis = 0; axis < 2; axis++)
                {
                    for (int y = 0; y < res; y++)
                    {
                        for (int x = 0; x < res; x++)
                        {
                            Vector2 sum = Vector2.zero;
                            float fsum = 0f;
                            int cnt = 0;
                            for (int k = -radius; k <= radius; k++)
                            {
                                int xx = axis == 0 ? Mathf.Clamp(x + k, 0, res - 1) : x;
                                int yy = axis == 1 ? Mathf.Clamp(y + k, 0, res - 1) : y;
                                sum += flow[yy * res + xx];
                                fsum += foam[yy * res + xx];
                                cnt++;
                            }

                            tmpF[y * res + x] = sum / cnt;
                            tmpB[y * res + x] = fsum / cnt;
                        }
                    }

                    System.Array.Copy(tmpF, flow, flow.Length);
                    System.Array.Copy(tmpB, foam, foam.Length);
                }
            }
        }

        private static float[] Smooth(float[] src, int radius)
        {
            var dst = new float[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                float sum = 0f;
                int cnt = 0;
                for (int k = -radius; k <= radius; k++)
                {
                    int j = i + k;
                    if (j >= 0 && j < src.Length)
                    {
                        sum += src[j];
                        cnt++;
                    }
                }

                dst[i] = sum / cnt;
            }

            return dst;
        }

        private static float Smooth01(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
    }
}

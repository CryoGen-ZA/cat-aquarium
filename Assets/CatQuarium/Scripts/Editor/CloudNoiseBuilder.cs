using System.IO;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Editor
{
    /// Writes the two tiling 3D noise textures the sky shader builds its clouds from.
    /// <remarks>
    /// The textures are derived from fixed seeds, so running this again gives the same result. Existing assets are
    /// overwritten in place, which keeps the materials pointing at them.
    /// </remarks>
    internal static class CloudNoiseBuilder
    {
        private const string Folder = "Assets/CatQuarium/Content/Environment/Sky/Textures";
        private const int ShapeSize = 64;
        private const int DetailSize = 32;

        [MenuItem("Cat-Quarium/Generate Cloud Noise")]
        internal static void Generate()
        {
            Directory.CreateDirectory(Folder);
            Save(BuildShape(), Folder + "/CloudShape.asset");
            Save(BuildDetail(), Folder + "/CloudDetail.asset");
            AssetDatabase.SaveAssets();
            Debug.Log("Cloud noise textures written to " + Folder);
        }

        /// R is Perlin noise carved by Worley noise (the body of a cloud); G, B and A are Worley noise at three
        /// growing frequencies, which the shader mixes into billows.
        private static Texture3D BuildShape()
        {
            return Build(ShapeSize, (p) =>
            {
                float worley = Worley(p, 4, 1) * 0.625f + Worley(p, 8, 2) * 0.25f + Worley(p, 16, 3) * 0.125f;
                float perlin = PerlinFbm(p);
                float body = Mathf.Lerp(worley, 1f, perlin);
                return new Color(body, Worley(p, 4, 4), Worley(p, 8, 5), Worley(p, 16, 6));
            });
        }

        /// Worley noise at three frequencies, for the fine edges of a cloud.
        private static Texture3D BuildDetail()
        {
            return Build(DetailSize, (p) => new Color(Worley(p, 4, 7), Worley(p, 8, 8), Worley(p, 16, 9), 1f));
        }

        private static Texture3D Build(int size, System.Func<Vector3, Color> sample)
        {
            Texture3D texture = new Texture3D(size, size, size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear
            };
            Color32[] voxels = new Color32[size * size * size];
            for (int z = 0; z < size; z++)
            {
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Vector3 p = new Vector3(x, y, z) / size;
                        voxels[x + size * (y + size * z)] = sample(p);
                    }
                }
            }

            texture.SetPixels32(voxels);
            texture.Apply(true);
            return texture;
        }

        private static void Save(Texture3D fresh, string path)
        {
            Texture3D existing = AssetDatabase.LoadAssetAtPath<Texture3D>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(fresh, path);
                return;
            }

            EditorUtility.CopySerialized(fresh, existing);
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(existing);
        }

        // Nearest-feature-point distance on a lattice that wraps every `cells` cells, flipped so cell centres are bright.
        private static float Worley(Vector3 p, int cells, uint seed)
        {
            Vector3 scaled = p * cells;
            Vector3Int origin = new Vector3Int(Mathf.FloorToInt(scaled.x), Mathf.FloorToInt(scaled.y),
                Mathf.FloorToInt(scaled.z));
            float nearest = float.MaxValue;
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        Vector3Int cell = origin + new Vector3Int(dx, dy, dz);
                        uint x = (uint)Wrap(cell.x, cells);
                        uint y = (uint)Wrap(cell.y, cells);
                        uint z = (uint)Wrap(cell.z, cells);
                        Vector3 point = new Vector3(cell.x + Unit(Hash(x, y, z, seed * 3u)),
                            cell.y + Unit(Hash(x, y, z, seed * 3u + 1u)), cell.z + Unit(Hash(x, y, z, seed * 3u + 2u)));
                        nearest = Mathf.Min(nearest, (point - scaled).sqrMagnitude);
                    }
                }
            }

            return 1f - Mathf.Clamp01(Mathf.Sqrt(nearest));
        }

        private static float PerlinFbm(Vector3 p)
        {
            float sum = 0f;
            float amplitude = 0.5f;
            int period = 4;
            for (int octave = 0; octave < 4; octave++)
            {
                sum += Perlin(p, period, (uint)(20 + octave)) * amplitude;
                amplitude *= 0.5f;
                period *= 2;
            }

            return Mathf.Clamp01(sum / 0.9375f);
        }

        // Gradient noise that tiles every `period` cells, from 0 to 1.
        private static float Perlin(Vector3 p, int period, uint seed)
        {
            Vector3 scaled = p * period;
            Vector3Int origin = new Vector3Int(Mathf.FloorToInt(scaled.x), Mathf.FloorToInt(scaled.y),
                Mathf.FloorToInt(scaled.z));
            Vector3 local = scaled - origin;
            Vector3 fade = new Vector3(Fade(local.x), Fade(local.y), Fade(local.z));

            float[] corners = new float[8];
            for (int i = 0; i < 8; i++)
            {
                Vector3Int offset = new Vector3Int(i & 1, (i >> 1) & 1, (i >> 2) & 1);
                Vector3Int cell = origin + offset;
                uint hash = Hash((uint)Wrap(cell.x, period), (uint)Wrap(cell.y, period), (uint)Wrap(cell.z, period),
                    seed);
                Vector3 gradient = new Vector3(Unit(hash) * 2f - 1f, Unit(hash * 747796405u + 1u) * 2f - 1f,
                    Unit(hash * 2891336453u + 7u) * 2f - 1f).normalized;
                corners[i] = Vector3.Dot(gradient, local - (Vector3)offset);
            }

            float x00 = Mathf.Lerp(corners[0], corners[1], fade.x);
            float x10 = Mathf.Lerp(corners[2], corners[3], fade.x);
            float x01 = Mathf.Lerp(corners[4], corners[5], fade.x);
            float x11 = Mathf.Lerp(corners[6], corners[7], fade.x);
            float value = Mathf.Lerp(Mathf.Lerp(x00, x10, fade.y), Mathf.Lerp(x01, x11, fade.y), fade.z);
            return Mathf.Clamp01(value * 0.8f + 0.5f);
        }

        private static float Fade(float t)
        {
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        private static int Wrap(int value, int range)
        {
            return ((value % range) + range) % range;
        }

        private static float Unit(uint hash)
        {
            return (hash & 0xFFFFFFu) / (float)0x1000000;
        }

        private static uint Hash(uint x, uint y, uint z, uint seed)
        {
            uint h = seed * 0x9e3779b9u ^ (x * 0x8da6b343u) ^ (y * 0xd8163841u) ^ (z * 0xcb1ab31fu);
            h ^= h >> 16;
            h *= 0x7feb352du;
            h ^= h >> 15;
            h *= 0x846ca68bu;
            h ^= h >> 16;
            return h;
        }
    }
}

// Editor-only authoring tool. Run with unity command script run --file AgentScripts/Reserve/ReserveRim.cs --entry ReserveRim.Build
// Replaces only the generated Reserve Rim group and its assets. Inspect the result before saving FishingReserve.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

public static class ReserveRim
{
    const string World = "Assets/CatQuarium/Content/Environment/World";
    const string Folder = World + "/Reserve/Rim";
    const string RootName = "Reserve Rim";
    const float Length = 52;
    const float HalfWidth = 6.26f;
    const float Spring = 3.65f;
    const int Segments = 24;

    // Local tunnel coordinates. The last nearly straight part of the road climbs and falls over the ridge.
    static readonly Vector3 Mouth = new Vector3(512.20f, 0, 522);
    static readonly Quaternion Bearing = Quaternion.Euler(0, 5.64f, 0);
    static readonly Vector3 Up = Vector3.up;
    static Terrain terrain;
    static Transform root;
    static System.Random random;
    static Material stone, lamp;
    static readonly Dictionary<Color32, int> swatches = new Dictionary<Color32, int>();
    static int rocks, pines, triangles;
    static GameObject[] flora;
    static float Range(float a, float b) => Lerp(a, b, (float)random.NextDouble());
    static float Noise(float a, float b) => PerlinNoise(130.4f + a, 270.8f + b) * 2 - 1;
    static float Fade(float a, float b, float v) => SmoothStep(0, 1, InverseLerp(a, b, v));
    static float Ground(Vector3 p) => terrain.SampleHeight(new Vector3(Clamp(p.x, 0, 600), 0, Clamp(p.z, 0, 600)));
    static Vector3 Plan(float x, float d) => Mouth + Bearing * new Vector3(x, 0, d);
    static float Grade(float d) => Ground(Plan(0, d)) + .06f;
    static Vector3 Road(float x, float y, float d) => Plan(x, d) + Up * (Grade(d) + y);

    static Transform Group(Transform parent, string name)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    static T Save<T>(T value, string filename)
        where T : Object
    {
        string path = Folder + "/" + filename;
        value.name = System.IO.Path.GetFileNameWithoutExtension(filename);
        T old = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!old)
        {
            AssetDatabase.CreateAsset(value, path);
            return value;
        }
        // Update native graphics buffers as well as the serialized assets when rebuilding.
        if (old is Mesh target && value is Mesh src)
        {
            target.Clear();
            target.indexFormat = src.indexFormat;
            target.vertices = src.vertices;
            if (src.HasVertexAttribute(VertexAttribute.TexCoord0)) target.uv = src.uv;
            target.normals = src.normals;
            target.triangles = src.triangles;
            target.RecalculateBounds();
        }
        else if (old is Texture2D palette && value is Texture2D source)
        {
            palette.SetPixels32(source.GetPixels32());
            palette.Apply();
        }
        else
            EditorUtility.CopySerialized(value, old);
        Object.DestroyImmediate(value);
        EditorUtility.SetDirty(old);
        AssetDatabase.SaveAssetIfDirty(old);
        return old;
    }

    static Color Tint(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
    static Vector2 Swatch(Color c)
    {
        c.a = 1;
        Color32 key = c;
        if (!swatches.TryGetValue(key, out int n))
        {
            n = swatches.Count;
            if (n >= 65536) throw new InvalidOperationException("Palette full");
            swatches.Add(key, n);
        }
        return new Vector2(((n % 256) + .5f) / 256, ((n / 256) + .5f) / 256);
    }

    // One lit palette for the portal and roadside fittings.
    static void FinishPalette()
    {
        var tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[65536];
        foreach (var pair in swatches)
            pixels[pair.Value] = pair.Key;
        tex.SetPixels32(pixels);
        tex.Apply();
        stone.SetTexture("_BaseMap", Save(tex, "RimPalette.asset"));
        EditorUtility.SetDirty(stone);
        AssetDatabase.SaveAssetIfDirty(stone);
    }

    // Combine the small details by section to keep renderer and material counts low.
    sealed class Surface
    {
        public readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> indices = new List<int>();

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col)
        {
            int first = v.Count;
            v.Add(a);
            v.Add(b);
            v.Add(c);
            Vector2 t = Swatch(col);
            uv.Add(t);
            uv.Add(t);
            uv.Add(t);
            indices.Add(first);
            indices.Add(first + 1);
            indices.Add(first + 2);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
        {
            Tri(a, b, c, col);
            Tri(a, c, d, col);
        }

        // The four vertices form the front face, extruded away from the viewer.
        public void Slab(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 depth, Color col)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), depth) > 0) (b, d) = (d, b);
            Quad(a, b, c, d, col);
            Quad(d + depth, c + depth, b + depth, a + depth, col);
            void Edge(Vector3 u, Vector3 w) => Quad(u, u + depth, w + depth, w, col);
            Edge(a, b);
            Edge(b, c);
            Edge(c, d);
            Edge(d, a);
        }

        public void Box(float x, float y, float d, float width, float h, float depth, Color color)
        {
            var a = Road(x - width / 2, y - h / 2, d) - Bearing * Vector3.forward * (depth / 2);
            var dx = Bearing * Vector3.right * width;
            Slab(a, a + Up * h, a + Up * h + dx, a + dx, Bearing * Vector3.forward * depth, color);
        }

        public GameObject Build(Transform parent, string name, bool solid = false, Material material = null)
        {
            var go = Group(parent, name).gameObject;
            Bounds bounds = new Bounds(v[0], Vector3.zero);
            foreach (var p in v)
                bounds.Encapsulate(p);
            go.transform.position = bounds.center;
            for (int i = 0; i < v.Count; i++)
                v[i] -= bounds.center;
            var mesh = new Mesh();
            if (v.Count >= 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetTriangles(indices, 0);
            mesh.SetUVs(0, uv);
            mesh.RecalculateNormals();
            mesh = Save(mesh, name.Replace(" ", "") + ".asset");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material ? material : stone;
            if (solid) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            triangles += indices.Count / 3;
            return go;
        }
    }

    enum Side
    {
        West,
        North,
        East
    }

    // Each peak has an along-range station, setback, prominence and half width.
    static readonly Vector4[][] Peaks = {
        new[] { new Vector4(130, 69, 40, 93), new Vector4(214, 135, 106, 142), new Vector4(268, 82, 71, 92),
                new Vector4(344, 179, 166, 181), new Vector4(383, 116, 124, 112), new Vector4(487, 110, 89, 135),
                new Vector4(549, 168, 138, 141), new Vector4(625, 131, 87, 128) },
        new[] { new Vector4(-610, 129, 119, 166), new Vector4(-471, 164, 150, 172), new Vector4(-380, 94, 86, 110),
                new Vector4(-307, 184, 180, 175), new Vector4(-233, 125, 132, 135), new Vector4(-165, 160, 104, 116),
                new Vector4(-75, 94, 99, 96), new Vector4(17, 183, 128, 176), new Vector4(74, 89, 89, 97),
                new Vector4(170, 124, 68, 147) },
        new[] { new Vector4(120, 48, 25, 71), new Vector4(195, 82, 41, 89), new Vector4(295, 72, 33, 94),
                new Vector4(370, 110, 52, 140), new Vector4(471, 86, 45, 110), new Vector4(585, 118, 76, 138) }
    };

    static float Front(Side side, float s)
    {
        float wave = Noise(s * .018f, (int)side * 3) + .3f * Noise(s * .061f, 2);
        switch (side)
        {
        case Side.North:
            return Lerp(.4f, 15 + .098f * s + 19 * wave + 18 * Sin(s * .022f), Fade(13, 65, Abs(s)));
        case Side.West:
            return Max(16, Lerp(22, 40, Fade(110, 205, s)) + 15 * wave + 6 * Sin(s * .039f));
        default:
            return Min(583, 600 - Lerp(19, 32, Fade(310, 396, s)) + 9 * wave + 4 * Sin(s * .056f));
        }
    }

    static float Relief(Side side, float s, float d)
    {
        float warped = s + 23 * Noise(.013f * s, .008f * d) + 6 * Noise(.038f * s, .027f * d);
        float height = 0;
        foreach (var p in Peaks[(int)side])
        {
            float a = (warped - p.x) / p.w, b = (d - p.y) / (p.w * .94f);
            float r = Sqrt(a * a + b * b);
            height = Max(height, p.z * Max(0, 1 - r));
        }
        float n = Noise(s * .019f + d * .007f, d * .015f);
        float ridges = 1 - Abs(Noise(warped * .032f, d * .013f));
        float rock = 10 * n + 10 * ridges + 4 * Noise(s * .075f, d * .044f) + 2 * Noise(s * .165f, d * .129f);
        float edge = Lerp(-4, 3, Fade(0, 4, d)) + Fade(4, 10, d) * (10 + 5 * n);
        float mass = edge + Fade(1, 27, d) * (rock + 9) + Fade(6, 62, d) * height;
        if (side == Side.East) mass *= .75f;
        if (side != Side.North) mass *= Lerp(.56f, 1, Fade(105, 215, s));
        return mass;
    }

    // A saddle on the far side lets the road emerge in daylight and curve behind the next spur.
    static float Bend(float d) => -0.011f * Pow(Max(0, d - 66), 2);
    static float Beyond(float d) => 42.65f + .052f * (d - 62);

    static Vector3 Point(Side side, float s, float d)
    {
        float front = Front(side, s);
        bool north = side == Side.North;
        float offset = north ? front * (1 - Fade(0, 120, d)) : front;
        Vector3 p = north ? Plan(s, offset + d) : new Vector3(offset + (side == Side.West ? -d : d), 0, s);
        p.y = Ground(p) + Relief(side, s, d);
        if (north)
        {
            float t = d + offset;
            float corridor = 1 - Fade(12, 38, Abs(s));
            float roof = Grade(Clamp(t, 0, Length)) + 11.4f + 11 * Sin(PI * Clamp01(t / Length));
            if (t < Length)
            {
                p.y = Lerp(p.y, Max(roof, p.y), corridor);
                float rim = Max(1 - Fade(.5f, 7, t), Fade(34, 50, t));
                p.y = Lerp(p.y, Grade(t < 10 ? 0 : Length) + 11.56f, rim * (1 - Fade(12, 30, Abs(s))));
            }
            float valley = 1 - Fade(12, 78, Abs(s - Bend(t)));
            float clear = valley * Fade(Length - .2f, Length + .23f, t) * (1 - Fade(116, 163, t));
            // Ease the cut into a forested saddle, with a steep lip only immediately above the exit.
            if (t > Length && Abs(s) > 15) clear *= Lerp(Fade(Length, Length + 38, t), 1, 1 - Fade(15, 52, Abs(s)));
            p.y = Lerp(p.y, (t < 62 ? Grade(t) : Beyond(t)) - .42f, clear);
            if (t > Length + 6 && Abs(s) > 12)
            {
                float bank = Fade(12, 36, Abs(s - Bend(t)));
                float y = Beyond(t) + bank * (9 + .105f * (t - Length) + 3 * Noise(s * .07f, d * .04f));
                p.y = Lerp(p.y, y, Fade(58, 84, t) * (1 - Fade(95, 158, t)) * bank * (1 - Fade(28, 75, Abs(s))));
            }
        }
        else
        {
            // Taper both headlands through the real surf, below the wading limit.
            float shore = 49 + 14 * Noise(d * .047f, (int)side) + .15f * d;
            p.y = Lerp(3, p.y, Fade(shore - 12, shore + 41, s));
            p.y = Lerp(p.y, 0, Fade(657, 800, s));
        }
        p.y = Lerp(p.y, -10, Fade(214, 324, d));
        if (north) p.y = Lerp(p.y, -10, Max(Fade(-657, -790, s), Fade(221, 324, s)));
        return p;
    }

    // These offsets retain the authored shoreline, outcrops and portal landscaping when the
    // amount of subdivision or the forest density changes. Tree scattering uses a separate seed.
    static void LayoutStream(int offset)
    {
        random = new System.Random(9126);
        for (int i = 0; i < offset; i++)
            random.NextDouble();
    }

    static Material mountain;
    static readonly HashSet<Vector2Int> occupied = new HashSet<Vector2Int>();

    static void PrepareMountain()
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "/Mountain.shader");
        if (!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("The mountain shader did not compile.");

        var cliff = AssetDatabase.LoadAssetAtPath<TerrainLayer>(World + "/Terrain/Cliff.terrainlayer");
        var meadow = AssetDatabase.LoadAssetAtPath<TerrainLayer>(World + "/Terrain/Meadow.terrainlayer");
        var material = new Material(shader);
        material.SetTexture("_BaseMap", cliff.diffuseTexture);
        material.SetTexture("_CliffNormal", cliff.normalMapTexture);
        material.SetTexture("_Meadow", meadow.diffuseTexture);
        // The green channel is the reserve's seamless fractal noise.
        material.SetTexture("_Weathering",
                            AssetDatabase.LoadAssetAtPath<Texture2D>(World + "/Water/Textures/WaterFoam.png"));
        mountain = Save(material, "Mountain.mat");
        occupied.Clear();
    }

    const int ColumnsPerSection = 68;
    const int Subdivisions = 2;
    const int Shoulder = 17;
    static readonly float[] Depths = { 0,      2,      4,   6,   8,   10,  13,  16,  20,  24,  28,  33,  38,  43,  47,
                                       50.65f, 52.45f, 55,  59,  63,  68,  74,  81,  88,  96,  104, 112, 120, 129, 138,
                                       147,    156,    165, 175, 186, 197, 208, 220, 235, 252, 272, 295, 325 };

    static float Depth(int j)
    {
        int row = j / Subdivisions;
        return Lerp(Depths[row], Depths[Min(row + 1, Depths.Length - 1)], (j % Subdivisions) / (float)Subdivisions);
    }

    // Use the same control grid for both collision limits and the refined slopes.
    static Vector3[,] ControlGrid(Side side, float first, int columns)
    {
        LayoutStream(side == Side.West ? 0 : side == Side.North ? 50935 : 119859);
        var grid = new Vector3[columns + 1, Depths.Length];
        for (int i = 0; i <= columns; i++)
            for (int j = 0; j < Depths.Length; j++)
            {
                float s = first + i * 3, d = Depths[j];
                if (side != Side.North || Abs(s) > 15)
                {
                    s += Range(-.87f, .87f);
                    if (j > 0) d += Range(-.26f, .26f) * (Depths[j] - Depths[j - 1]);
                }
                grid[i, j] = Point(side, s, d);
            }
        return grid;
    }

    // Subdivide a whole side at once so rendering sections share positions and normals at the joins.
    // Keep the buried edge, rock contacts and portal seats fixed while softening the skyline.
    static Vector3[,] Refine(Side side, float first, Vector3[,] control)
    {
        int cols = control.GetUpperBound(0) * Subdivisions, rows = control.GetUpperBound(1) * Subdivisions;
        var grid = new Vector3[cols + 1, rows + 1];
        for (int i = 0; i <= cols; i++)
            for (int j = 0; j <= rows; j++)
            {
                int x = i / Subdivisions, y = j / Subdivisions;
                int u = Min(x + 1, cols / Subdivisions), v = Min(y + 1, rows / Subdivisions);
                float fx = i / (float)Subdivisions - x, fy = j / (float)Subdivisions - y;
                grid[i, j] = Vector3.Lerp(Vector3.Lerp(control[x, y], control[u, y], fx),
                                          Vector3.Lerp(control[x, v], control[u, v], fx), fy);
            }
        var tmp = (Vector3[,])grid.Clone();
        for (int pass = 0; pass < 5; pass++)
        {
            for (int i = 1; i < cols; i++)
                for (int j = 1; j < rows; j++)
                {
                    float s = first + 3f * i / Subdivisions, d = Depth(j);
                    float weight = Fade(3, 11, d);
                    if (side == Side.North) weight *= Max(Fade(14, 35, Abs(s)), Fade(55, 70, d));
                    var across = (grid[i - 1, j] + grid[i + 1, j]) * .5f;
                    var along = (grid[i, j - 1] + grid[i, j + 1]) * .5f;
                    Vector3 p = Vector3.Lerp(grid[i, j], Vector3.Lerp(across, along, .36f), .69f * weight);
                    if (pass == 2)
                    {
                        float rib = Noise(p.x * .071f + p.y * .018f, p.z * .065f);
                        float grain = Noise(p.z * .19f + p.y * .07f, p.x * .16f);
                        float cross = s + 13 * Noise(s * .014f, d * .018f);
                        float channel = .38f - Abs(Noise(cross * .057f, d * .015f));
                        float crest = Fade(45, 155, p.y);
                        // Weathered gullies running downhill, stronger on the exposed upper rock.
                        float relief = channel * (3.2f + 16 * crest) + (1.3f + 3 * crest) * rib + .51f * grain;
                        if (side == Side.North)
                        {
                            var local = Quaternion.Inverse(Bearing) * (p - Mouth);
                            weight *= Fade(13, 28, Abs(local.x - Bend(local.z)));
                        }
                        p.y += weight * relief;
                    }
                    tmp[i, j] = p;
                }
            (tmp, grid) = (grid, tmp);
        }
        return grid;
    }

    static Vector3[,] SlopeNormals(Vector3[,] grid, Side side)
    {
        int cols = grid.GetUpperBound(0), rows = grid.GetUpperBound(1);
        var normals = new Vector3[cols + 1, rows + 1];
        for (int i = 0; i <= cols; i++)
            for (int j = 0; j <= rows; j++)
            {
                var tangent = grid[Min(cols, i + 1), j] - grid[Max(0, i - 1), j];
                var slope = grid[i, Min(rows, j + 1)] - grid[i, Max(0, j - 1)];
                var n = Vector3.Cross(slope, tangent).normalized;
                normals[i, j] = side == Side.East ? -n : n;
            }
        return normals;
    }

    // Store canopy shade and the amount of shelter from the surrounding slope in UV0.
    // Both vary continuously over the whole side, including under distant pines beyond shadow range.
    static Vector2[,] Shelter(Vector3[,] grid, Vector3[,] normals)
    {
        int cols = grid.GetUpperBound(0), rows = grid.GetUpperBound(1);
        var result = new Vector2[cols + 1, rows + 1];
        int[] offsets = { -4, 0, 4 };
        for (int i = 0; i <= cols; i++)
            for (int j = 0; j <= rows; j++)
            {
                float value = 0;
                foreach (var dx in offsets)
                    foreach (var dz in offsets)
                    {
                        if (dx == 0 && dz == 0) continue;
                        var delta = grid[Clamp(i + dx, 0, cols), Clamp(j + dz, 0, rows)] - grid[i, j];
                        value += Max(0, Vector3.Dot(delta.normalized, normals[i, j]));
                    }
                result[i, j].y = Clamp01(value * .52f);
            }
        return result;
    }

    static void MakeSlope(Transform parent, string name, Side side, float first, Vector3[,] grid, Vector3[,] normals,
                          Vector2[,] shade, int start, int end, bool cliff)
    {
        var positions = new List<Vector3>();
        var directions = new List<Vector3>();
        var exposure = new List<Vector2>();
        var indices = new List<int>();
        int from = cliff ? 0 : Shoulder * Subdivisions;
        int to = cliff ? Shoulder * Subdivisions : grid.GetUpperBound(1);
        int stride = to - from + 1;
        for (int i = start; i <= end; i++)
            for (int j = from; j <= to; j++)
            {
                int a = positions.Count;
                positions.Add(grid[i, j]);
                directions.Add(normals[i, j]);
                exposure.Add(shade[i, j]);
                if (i == end || j == to) continue;
                float s = first + 3f * i / Subdivisions;
                if (side == Side.North && j >= 15 * Subdivisions && j < 16 * Subdivisions && s >= -9 && s < 9) continue;
                int b = a + 1, c = a + stride, d = c + 1;
                if (side == Side.East) (b, c) = (c, b);
                indices.Add(a);
                indices.Add(b);
                indices.Add(c);
                indices.Add(c);
                indices.Add(b);
                indices.Add(d);
            }

        // Rock fill between the wing walls and the mountain above the arch.
        if (side == Side.North && cliff)
        {
            for (int i = start; i < end; i++)
            {
                float s = first + 3f * i / Subdivisions;
                if ((s >= -12 && s < 12) || s < -42 || s >= 45) continue;
                Vector3 a = grid[i, 0], b = grid[i + 1, 0];
                var lowA = a;
                lowA.y = Ground(a) - 6;
                var lowB = b;
                lowB.y = Ground(b) - 6;
                int k = positions.Count;
                positions.AddRange(new[] { lowA, a, b, lowB });
                var normal = Bearing * Vector3.back;
                directions.AddRange(new[] { normal, normal, normal, normal });
                exposure.AddRange(new[] { Vector2.zero, shade[i, 0], shade[i + 1, 0], Vector2.zero });
                indices.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
        }

        var tr = parent.Find(name);
        if (!tr) tr = Group(parent, name);
        var bounds = new Bounds(positions[0], Vector3.zero);
        foreach (var p in positions)
            bounds.Encapsulate(p);
        tr.position = bounds.center;
        for (int i = 0; i < positions.Count; i++)
            positions[i] -= bounds.center;
        var m = new Mesh();
        m.SetVertices(positions);
        m.SetNormals(directions);
        m.SetUVs(0, exposure);
        m.SetTriangles(indices, 0);
        if (!tr.TryGetComponent(out MeshFilter filter)) filter = tr.gameObject.AddComponent<MeshFilter>();
        if (!tr.TryGetComponent(out MeshRenderer renderer)) renderer = tr.gameObject.AddComponent<MeshRenderer>();
        var collider = tr.GetComponent<MeshCollider>();
        if (collider) collider.sharedMesh = null;
        filter.sharedMesh = Save(m, name.Replace(" ", "") + ".asset");
        renderer.sharedMaterial = mountain;
        if (cliff)
        {
            if (!collider) collider = tr.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
        }
        triangles += indices.Count / 3;
    }

    static GameObject[] pinePrefabs;

    static void LoadPines()
    {
        pinePrefabs =
            Array.ConvertAll(new[] { 1, 3, 5 },
                             i =>
                             {
                                 var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                                     World + $"/Reserve/Prefabs/Trees/RT_Pine_{i}.prefab");
                                 string path = AssetDatabase.GetAssetPath(prefab.GetComponent<MeshFilter>().sharedMesh);
                                 if (!path.EndsWith($"/Stylized Nature MegaKit/Meshes/Pine_{i}.fbx"))
                                     throw new InvalidOperationException("Expected a MegaKit pine at " + path);
                                 return prefab;
                             });
    }

    static void Grove(Transform parent, string name, Side side, Vector3[,] grid, Vector3[,] normals, Vector2[,] shade,
                      int start, int end)
    {
        var previous = parent.Find(name);
        if (previous) Undo.DestroyObjectImmediate(previous.gameObject);
        var group = Group(parent, name);
        random = new System.Random(7431 + (int)side * 1301 + start);
        for (int i = start; i < end; i++)
            for (int j = 6 * Subdivisions; j < 24 * Subdivisions; j++)
            {
                var p = grid[i, j];
                if (p.y < 18 || p.y > 110 || normals[i, j].y < .57f) continue;
                if (p.z > 643 || p.z < 80 || p.x < -112 || p.x > 714) continue;
                if (side == Side.North)
                {
                    Vector3 local = Quaternion.Inverse(Bearing) * (p - Mouth);
                    if (Abs(local.x - Bend(local.z)) < 17) continue;
                }
                float grove = Noise(.038f * p.x, .038f * p.z) + .45f * Noise(.081f * p.z, .081f * p.x);
                float chance = (.093f + .14f * grove) * (1 - Fade(77, 110, p.y));
                if (Range(0, 1) >= chance) continue;

                // Sample the actual rendered triangle, including at the joins between sections.
                Vector3 b = grid[i + 1, j], c = grid[i, j + 1];
                if (Abs(Vector3.Cross(b - p, c - p).normalized.y) < .52f) continue;
                p += (b - p) * Range(.08f, .45f) + (c - p) * Range(.08f, .45f);
                var cell = new Vector2Int(RoundToInt(p.x / 2.8f), RoundToInt(p.z / 2.8f));
                if (!occupied.Add(cell)) continue;
                var source = pinePrefabs[random.Next(pinePrefabs.Length)];
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(source, group);
                var tr = tree.transform;
                tr.position = p - Up * .61f;
                tr.rotation = Quaternion.Euler(Range(-2, 2), Range(0, 360), Range(-2, 2));
                float size = Range(.82f, 1.68f) * Lerp(1, .74f, Fade(70, 107, p.y));
                tr.localScale = new Vector3(size, size * Range(.91f, 1.16f), size);
                PrefabUtility.RecordPrefabInstancePropertyModifications(tr);

                // Only the mountain surface is solid beyond the cliff limits.
                var trunk = tree.GetComponent<CapsuleCollider>();
                trunk.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(trunk);
                var lod = tree.GetComponent<LODGroup>();
                var levels = lod.GetLODs();
                levels[0].screenRelativeTransitionHeight = .38f;
                levels[1].screenRelativeTransitionHeight = .18f;
                levels[2].screenRelativeTransitionHeight = .012f;
                lod.SetLODs(levels);
                PrefabUtility.RecordPrefabInstancePropertyModifications(lod);
                float radius = size * 3.5f;
                for (int a = Max(0, i - 5); a <= Min(i + 5, grid.GetUpperBound(0)); a++)
                    for (int h = j - 4; h <= j + 4; h++)
                    {
                        float f = (grid[a, h] - p).sqrMagnitude / (radius * radius);
                        shade[a, h].x = Max(shade[a, h].x, Exp(-2.5f * f));
                    }
                pines++;
            }
        if (group.childCount == 0) Object.DestroyImmediate(group.gameObject);
    }

    static void RangeMesh(Side side, Transform parent)
    {
        float first = side == Side.North ? -792 : 21;
        int columns = side == Side.North ? 372 : 260;
        var control = ControlGrid(side, first, columns);
        if (!parent.Find(side + " Cliff Limit")) CliffLimit(side, parent, first, control);
        var grid = Refine(side, first, control);
        var normals = SlopeNormals(grid, side);
        var shade = Shelter(grid, normals);
        for (int col = 0; col < columns; col += ColumnsPerSection)
        {
            string key = side + " " + (col / ColumnsPerSection + 1);
            Grove(parent, key + " Pines", side, grid, normals, shade, col * Subdivisions,
                  Min(col + ColumnsPerSection, columns) * Subdivisions);
        }
        for (int col = 0; col < columns; col += ColumnsPerSection)
        {
            string key = side + " " + (col / ColumnsPerSection + 1);
            int start = col * Subdivisions, end = Min(col + ColumnsPerSection, columns) * Subdivisions;
            MakeSlope(parent, key + " Cliffs", side, first, grid, normals, shade, start, end, true);
            MakeSlope(parent, key + " Peaks", side, first, grid, normals, shade, start, end, false);
        }
    }

    // Repaint the slopes in place without rebuilding any rocks, barriers, portal pieces or roads.
    public static string RefreshLandscape()
    {
        var scene = EditorSceneManager.GetActiveScene();
        terrain = Terrain.activeTerrain;
        if (Application.isPlaying || scene.name != "FishingReserve" || !terrain || !GameObject.Find(RootName))
            throw new InvalidOperationException("Open FishingReserve and its existing Reserve Rim in Edit Mode.");
        root = GameObject.Find(RootName).transform;
        LoadPines();
        PrepareMountain();
        pines = triangles = 0;
        foreach (Side side in Enum.GetValues(typeof(Side)))
        {
            var section = root.Find(side == Side.East ? "East Bluffs" : side + " Range");
            for (int k = section.childCount - 1; k >= 0; k--)
            {
                var child = section.GetChild(k);
                if (child.name.EndsWith(" Firs")) Undo.DestroyObjectImmediate(child.gameObject);
            }
            RangeMesh(side, section);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        Physics.SyncTransforms();
        return $"{pines} MegaKit pines, {triangles} mountain triangles";
    }

    // A jumping CharacterController can scale steep triangles by landing on successive facets.
    // Follow the first rise of the rock, with a clear arch over both pavements and the road.
    static void CliffLimit(Side side, Transform parent, float first, Vector3[,] grid)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        Vector3 Edge(int i)
        {
            float station = first + 3 * i;
            float setback = side == Side.North ? Fade(13, 35, Abs(station)) : 1;
            return Vector3.Lerp(grid[i, 0], grid[i, 2], .81f * setback);
        }
        for (int i = 0; i < grid.GetLength(0) - 1; i++)
        {
            float station = first + 3 * i;
            var a = Edge(i);
            var b = Edge(i + 1);
            if (side != Side.East) (a, b) = (b, a);
            a.y = b.y = side == Side.North && station >= -9 && station < 9 ? Grade(0) + 9.6f : -5;
            int n = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(new Vector3(b.x, 270, b.z));
            vertices.Add(new Vector3(a.x, 270, a.z));
            indices.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
        }
        var wall = Group(parent, side + " Cliff Limit").gameObject;
        wall.layer = LayerMask.NameToLayer("Ignore Raycast");
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(indices, 0);
        wall.AddComponent<MeshCollider>().sharedMesh = Save(mesh, side + "CliffLimit.asset");
    }

    // Use the reserve's own granite outcrops in the foreground. The MeshCollider fits each silhouette.
    static void Rock(Transform parent, Vector3 p, float w, float h, float depth, float yaw, bool solid)
    {
        var prefab = flora[Range(0, 1) < .52f ? 24 : 25];
        var source = prefab.GetComponentInChildren<MeshFilter>();
        Mesh mesh = source.sharedMesh;
        var tr = Group(parent, "Outcrop");
        tr.rotation = Quaternion.Euler(Range(-11, 11), yaw, Range(-13, 13));
        var size = mesh.bounds.size;
        tr.localScale = new Vector3(w / size.x, h / size.y, depth / size.z);
        tr.position = p - tr.TransformVector(mesh.bounds.center);
        tr.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        tr.gameObject.AddComponent<MeshRenderer>().sharedMaterial = source.GetComponent<Renderer>().sharedMaterial;
        if (solid) tr.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        rocks++;
    }

    static void Outcrops(Side side, Transform parent)
    {
        bool north = side == Side.North;
        for (float s = north ? -555 : 74; s < (north ? 125 : 575); s += Range(7, 21))
        {
            if (north && Abs(s) < 21) continue;
            int count = (int)Range(1, 4);
            for (int k = 0; k < count; k++)
            {
                float at = s + Range(-5, 5);
                float d = k == 0 ? Range(2, 6) : Range(-3, 2);
                Vector3 p = north ? Plan(at, Front(side, at) + d)
                                  : new Vector3(Front(side, at) + (side == Side.West ? -d : d), 0, at);
                float size = k == 0 ? Range(6, 15) : Range(2, 7);
                p.y = Ground(p) + size * Range(.01f, .20f);
                Rock(parent, p, size * Range(.85f, 1.32f), size * Range(.6f, 1.4f), size, Range(0, 360), true);
            }
        }
        if (north) return;
        float sign = side == Side.West ? 1 : -1;
        float x = sign > 0 ? 0 : 600;
        // Broken points extending through the swash, then two groups of separated sea stacks.
        void Stack(float u, float z, float w, float h, float depth, bool solid)
        {
            Rock(parent, new Vector3(x + sign * u, 11.2f + .24f * h, z), w, h, depth, Range(-25, 25), solid);
        }
        Stack(11, 105, 29, 23, 25, true);
        Stack(19, 94, 19, 15, 24, true);
        Stack(12, 81, 25, 17, 19, true);
        Stack(6, 68, 19, 11, 24, true);
        Stack(22, 74, 12, 7, 18, true);
        for (int i = 0; i < 26; i++)
        {
            float z = Range(68, 131), w = Range(1, 6);
            Vector3 p = new Vector3(x + sign * (Range(23, 34) - .012f * Pow(z - 102, 2)), 0, z);
            p.y = Ground(p) + .1f * w;
            Rock(parent, p, w, w * Range(.5f, 1.15f), w * .9f, Range(0, 360), w > 1.65f);
        }
        for (int i = 0; i < 3; i++)
        {
            float u = Range(-43, -12) - i * 24, z = Range(-12, 41);
            Stack(u, z, Range(10, 19), Range(17, 37), Range(11, 21), false);
            for (int k = 0; k < 5; k++)
                Stack(u + Range(-15, 15), z + Range(-12, 12), Range(6, 17), Range(5, 17), Range(6, 14), false);
        }
    }

    // Near the cliff foot use the same wind-animated, LOD-equipped pines as the painted forest.
    static void Plant(Transform group, int index, Vector3 p, float size)
    {
        var item = (GameObject)PrefabUtility.InstantiatePrefab(flora[index], group);
        item.transform.position = p - Up * .22f;
        item.transform.rotation = Quaternion.Euler(0, Range(0, 360), 0);
        item.transform.localScale = Vector3.one * size;
        PrefabUtility.RecordPrefabInstancePropertyModifications(item.transform);
    }

    static void Footslopes()
    {
        var group = Group(root, "Forest Edge");
        Physics.SyncTransforms();
        foreach (Side side in Enum.GetValues(typeof(Side)))
        {
            bool north = side == Side.North;
            for (float s = north ? -500 : 138; s < (north ? 60 : 532); s += Range(18, 46))
            {
                if (north && Abs(s) < 25) continue;
                for (int i = 0; i < 3; i++)
                {
                    float station = s + Range(-8, 8);
                    float fromCliff = Range(2, 7);
                    float edge = Front(side, station);
                    Vector3 p = north ? Plan(station, edge - fromCliff)
                                      : new Vector3(edge + (side == Side.West ? fromCliff : -fromCliff), 0, station);
                    if (p.x < 9 || p.x > 592 || p.z > 576 || (p.x > 420 && p.x < 572 && p.z < 317)) continue;
                    p.y = Ground(p);
                    if (Physics.CheckSphere(p + Up * 1.7f, 1.15f, 1, QueryTriggerInteraction.Ignore)) continue;
                    bool bush = i == 1;
                    Plant(group, bush ? 21 : (int)Range(0, 3), p, Range(.93f, 1.6f));
                }
            }
        }
        for (int side = -1; side <= 1; side += 2)
        {
            Plant(group, 2, Road(side * 11.7f, 0, -6), 1.34f);
            Plant(group, 19, Road(side * 10.3f, 0, -4.1f), 1.4f);
            Plant(group, 21, Road(side * 12.1f, 0, -6.65f), 1.3f);
            for (int i = 0; i < 11; i++)
            {
                float d = Range(71, 108);
                Vector3 p = Plan(Bend(d) + side * Range(8.7f, 13), d);
                p.y = Beyond(d) - .55f;
                Plant(group, i % 3, p, Range(1.07f, 1.92f));
            }
        }
    }

    static void Block(Transform parent, string name, Vector3 center, Vector3 size, float yaw)
    {
        var t = Group(parent, name);
        t.position = center;
        t.rotation = Quaternion.Euler(0, yaw, 0);
        t.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
        t.gameObject.AddComponent<BoxCollider>().size = size;
    }

    static Vector3 Arch(int i, float d, float extra = 0)
    {
        float a = PI * i / Segments;
        return Road(-(HalfWidth + extra) * Cos(a), Spring + (5.3f + extra) * Sin(a), d);
    }

    // Stone headwalls, raised voussoirs and a round enamel mountain badge over the keystone.
    static void Portal(Transform parent, bool north)
    {
        var facade = new Surface();
        var relief = new Surface();
        float d = north ? Length : 0;
        float sign = north ? -1 : 1;
        var back = Bearing * Vector3.forward * sign;
        var right = Bearing * Vector3.right;
        var baseColor = Tint(0x706f68);
        var trim = Tint(0xd3c6ab);
        var dark = Tint(0x45494b);
        var ochre = Tint(0xf3ae39);
        Vector3 Pt(float x, float y, float z = 0) => Road(x, y, d) + back * z;
        const float top = 11.65f;
        for (int i = 0; i < Segments; i++)
        {
            Vector3 a = Arch(i, d), b = Arch(i + 1, d);
            Vector3 c = b + Up * (Grade(d) + top - b.y), f = a + Up * (Grade(d) + top - a.y);
            facade.Slab(a, b, c, f, back * 1.9f, baseColor);
            Vector3 oa = Arch(i, d, .94f), ob = Arch(i + 1, d, .94f);
            float depth = Range(.29f, .41f);
            relief.Slab(Vector3.Lerp(a, b, .025f) - back * depth, Vector3.Lerp(b, a, .025f) - back * depth,
                        Vector3.Lerp(ob, oa, .025f) - back * depth, Vector3.Lerp(oa, ob, .025f) - back * depth,
                        back * (depth + .04f), trim * Range(.88f, 1.05f));
        }
        for (int side = -1; side <= 1; side += 2)
        {
            float edge = side * HalfWidth;
            void Stone(Surface mesh, float x1, float x2, float y1, float y2, float z, float thickness, Color color)
            {
                mesh.Slab(Pt(x1, y1, z), Pt(x1, y2, z), Pt(x2, y2, z), Pt(x2, y1, z), back * thickness, color);
            }
            Stone(facade, edge, side * 13, -3, top, 0, 2, baseColor);
            Stone(relief, edge, side * 7.21f, -2, Spring, -.36f, .42f, trim);
            Stone(relief, edge, side * 7.47f, Spring - .29f, Spring + .05f, -.55f, .59f, trim);
            Stone(relief, edge, side * 7.43f, -2, .97f, -.56f, .61f, dark);
            Stone(relief, side * 9.72f, side * 11.1f, -2, top, -.42f, .5f, Tint(0x888479));
            Stone(relief, side * 9.51f, side * 11.31f, 10.76f, 11.57f, -.62f, .68f, trim);
            Stone(relief, side * 9.43f, side * 11.39f, -2, 1.57f, -.63f, .7f, dark);
            Stone(relief, side * 6.39f, side * 7.07f, 1.24f, 3.08f, -.49f, .17f, Tint(0x262d33));
            for (int i = 0; i < 3; i++)
            {
                float y = 1.3f + i * .53f;
                relief.Slab(Pt(side * 6.41f, y, -.515f), Pt(side * 6.41f, y + .29f, -.515f),
                            Pt(side * 7.05f, y + .52f, -.515f), Pt(side * 7.05f, y + .23f, -.515f), back * .04f, ochre);
            }
            // Splayed wing walls seat the portal in the cut.
            Vector3 end = Pt(17 * side, 0, -5.5f), start = Pt(11.8f * side, 0, .8f);
            Vector3 width = right * side * 1.35f;
            facade.Slab(start - Up * 4, start + Up * 10.8f, end + Up * 2.4f, end - Up * 4, width, baseColor);
            facade.Slab(start + Up * 10.8f, start + Up * 11.1f, end + Up * 2.7f, end + Up * 2.4f, width, trim);
            for (int i = 0; i < 4; i++)
            {
                var p = Plan(side * (20.8f + Range(0, 5)), d + sign * Range(-3, 3));
                p.y = Ground(p) + Range(.1f, 1.8f);
                Rock(parent, p, Range(6, 10), Range(6, 14), Range(7, 12), Range(0, 360), true);
            }
        }
        relief.Slab(Pt(-13.23f, 11.4f, -.66f), Pt(-13.23f, 11.97f, -.66f), Pt(13.23f, 11.97f, -.66f),
                    Pt(13.23f, 11.4f, -.66f), back * 2.85f, trim);
        relief.Slab(Pt(-9.7f, 11, -.1f), Pt(-9.7f, 11.32f, -.1f), Pt(9.7f, 11.32f, -.1f), Pt(9.7f, 11, -.1f),
                    back * .15f, dark);

        var center = Pt(0, 10.64f, -.78f);
        void Disc(float radius, float z, Color color)
        {
            Vector3 o = center + back * z;
            Vector3 P(int i) => o + (right * Cos(i * PI / 16) + Up * Sin(i * PI / 16)) * radius;
            for (int i = 0; i < 32; i++)
                relief.Tri(o, P(i + 1), P(i), color);
        }
        Disc(1.24f, 0, ochre);
        Disc(1.11f, -.025f, Tint(0x184741));
        Vector3 Logo(float x, float y) => center + right * x + Up * y - back * .05f;
        relief.Tri(Logo(-.87f, -.39f), Logo(-.27f, .58f), Logo(.37f, -.39f), trim);
        relief.Tri(Logo(-.1f, -.39f), Logo(.41f, .34f), Logo(.9f, -.39f), trim);
        string label = north ? "Outer" : "Reserve";
        facade.Build(parent, label + " Portal", true);
        relief.Build(parent, label + " Stonework");
    }

    static void Lining(Transform parent)
    {
        var vault = new Surface();
        var ribs = new Surface();
        var lights = new Surface();
        for (int i = 0; i < 26; i++)
        {
            float d = i * 2, e = d + 2;
            var col = Tint(0x55585b) * (i % 2 == 0 ? 1 : .97f);
            for (int k = 0; k < Segments; k++)
            {
                vault.Quad(Arch(k, d), Arch(k + 1, d), Arch(k + 1, e), Arch(k, e), col);
                if (i % 4 == 0)
                    ribs.Slab(Arch(k, d), Arch(k + 1, d), Arch(k + 1, d, -.16f), Arch(k, d, -.16f),
                              Road(0, 0, d + .33f) - Road(0, 0, d), Tint(0x797970));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                void Band(Surface mesh, float x, float y, float h, Color c)
                {
                    Vector3 a = Road(x * side, y, d), b = Road(x * side, y, e);
                    if (side > 0) (a, b) = (b, a);
                    mesh.Quad(a, a + h * Up, b + h * Up, b, c);
                }
                Band(vault, HalfWidth, -2, Spring + 2, Tint(0x8a887c));
                // The service duct covers the terrain verge along the wall.
                const float duct = 5.72f;
                Vector3 a = Road(side * duct, 1.14f, d), b = Road(side * duct, 1.14f, e);
                vault.Slab(a - Up * 2, a, b, b - Up * 2, Bearing * Vector3.right * side * .56f, Tint(0x414952));
                Band(ribs, duct - .016f, .86f, .17f, Tint(0xffb43d));
                if (i % 4 == 0) ribs.Box(side * (HalfWidth - .09f), .98f, d + .17f, .19f, 5.37f, .34f, Tint(0x686966));
                if (i % 3 == 1)
                {
                    ribs.Box(side * (HalfWidth - .11f), 3.15f, d + 1, .29f, .44f, 1.6f, Tint(0x272e33));
                    lights.Box(side * (HalfWidth - .29f), 3.13f, d + 1, .13f, .23f, 1.36f, Tint(0xffffff));
                    lights.Box(side * (duct - .07f), .95f, d + 1, .15f, .16f, .28f, Tint(0xffffff));
                }
            }
        }
        vault.Build(parent, "Tunnel Lining", true);
        ribs.Build(parent, "Tunnel Ribs");
        lights.Build(parent, "Tunnel Lamps", false, lamp);
        for (int i = 0; i < 4; i++)
        {
            var tr = Group(parent, "Warm pool");
            tr.position = Road(0, 6.6f, 6 + i * 13);
            var light = tr.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 12;
            light.intensity = 22;
            light.color = Tint(0xffdb9e);
            light.shadows = LightShadows.None;
            var bracket = new Surface();
            bracket.Box(0, 8.74f, 6 + i * 13, 1.68f, .52f, 1.08f, Tint(0x333538));
            bracket.Build(tr, "Ceiling Bracket " + i);
            var bulb = new Surface();
            bulb.Box(0, 8.44f, 6 + i * 13, 1.41f, .15f, .83f, Tint(0xffffff));
            bulb.Build(tr, "Ceiling Panel " + i, false, lamp);
        }
    }

    static void Gate(Transform parent)
    {
        const float d = 40;
        var steel = Tint(0x39404a);
        var red = Tint(0xd43727);
        var white = Tint(0xfff6de);
        var gate = new Surface();
        for (int side = -1; side <= 1; side += 2)
        {
            foreach (float x in new[] { .09f, 3.76f, 6.05f })
            {
                gate.Box(side * x, 1, d, .16f, 3.3f, .22f, steel);
                gate.Box(side * x, 2.7f, d, .22f, .13f, .28f, white);
                gate.Box(side * x, 0, d, .32f, 1.17f, .38f, steel);
            }
            for (int i = 0; i < 27; i++)
                gate.Box(side * (.13f + i * .25f), 1.35f, d, .056f, 2.16f, .065f, steel);
            foreach (float y in new[] { .32f, 2.41f })
                gate.Box(side * 3.4f, y, d, 6.78f, .13f, .15f, steel);
            for (int i = 0; i < 12; i++)
                gate.Box(side * (i + .5f) * .562f, 1.18f, d - .14f, .562f, .35f, .097f, i % 2 == 0 ? white : red);
            float sx = side * 1.91f;
            void Disc(float radius, float z, Color color)
            {
                var center = Road(sx, 1.84f, z);
                Vector3 P(int i) => center + Bearing * new Vector3(Cos(i * PI / 14), Sin(i * PI / 14), 0) * radius;
                for (int i = 0; i < 28; i++)
                    gate.Tri(center, P(i + 1), P(i), color);
            }
            Disc(.499f, d - .2f, white);
            Disc(.444f, d - .22f, red);
            gate.Box(sx, 1.84f, d - .24f, .64f, .17f, .025f, white);
        }
        gate.Build(parent, "Pass Gates");
        Block(parent, "Road closure", Road(0, 3, d), new Vector3(14.6f, 10, 1.1f), 5.64f);
    }

    static void RoadBeyond(Transform parent)
    {
        var road = new Surface();
        Vector3 Verge(float x, float d, float elevation)
        {
            var p = Plan(Bend(d) + x, d);
            p.y = Max(Ground(p) + .075f, Beyond(d)) + elevation;
            return p;
        }
        for (int i = 0; i < 83; i++)
        {
            float d = 62 + i;
            void Strip(float x0, float x1, float h, Color c)
            {
                road.Quad(Verge(x0, d, h), Verge(x0, d + 1, h), Verge(x1, d + 1, h), Verge(x1, d, h), c);
            }
            Strip(-3.5f, 3.5f, 0, Tint(0x3b3940));
            Strip(-6.5f, -3.5f, .12f, Tint(0xaba79e));
            Strip(3.5f, 6.5f, .12f, Tint(0xaba79e));
            if (i % 4 < 2) Strip(-.075f, .075f, .023f, Tint(0xfaf5db));
        }
        road.Build(parent, "Road Beyond Pass");
    }

    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        terrain = Terrain.activeTerrain;
        if (Application.isPlaying || scene.name != "FishingReserve" || !terrain ||
            terrain.transform.position != Vector3.zero || terrain.terrainData.size != new Vector3(600, 60, 600))
            throw new InvalidOperationException("Open FishingReserve with its original terrain in Edit Mode.");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(World + "/Reserve", "Rim");
        var old = GameObject.Find(RootName);
        var prototypes = terrain.terrainData.treePrototypes;
        flora = Array.ConvertAll(prototypes, p => p.prefab);
        if (flora.Length < 26 || flora[24].name != "RT_Rock_Big_1" || flora[25].name != "RT_Rock_Big_2")
            throw new InvalidOperationException(
                "Reserve tree palette has changed. Check the outcrop and tree prototypes.");
        LoadPines();
        PrepareMountain();
        swatches.Clear();
        rocks = pines = triangles = 0;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        stone = new Material(lit);
        stone.SetFloat("_Smoothness", .07f);
        stone = Save(stone, "Ridgeline.mat");
        lamp = new Material(lit);
        lamp.EnableKeyword("_EMISSION");
        lamp.SetColor("_EmissionColor", new Color(3, 2.1f, 1.15f));
        lamp = Save(lamp, "Lantern.mat");

        root = new GameObject(RootName).transform;
        try
        {
            foreach (Side side in Enum.GetValues(typeof(Side)))
            {
                var section = Group(root, side == Side.East ? "East Bluffs" : side + " Range");
                RangeMesh(side, section);
                LayoutStream(side == Side.West ? 49745 : side == Side.North ? 118803 : 175381);
                Outcrops(side, Group(section, "Talus"));
            }
            LayoutStream(176605);
            var pass = Group(root, "North Pass");
            Portal(pass, false);
            Portal(pass, true);
            Lining(pass);
            Gate(pass);
            RoadBeyond(pass);
            FinishPalette();

            if (old) old.SetActive(false);
            Footslopes();
        }
        catch
        {
            if (old) old.SetActive(true);
            Object.DestroyImmediate(root.gameObject);
            throw;
        }
        if (old)
        {
            old.SetActive(true);
            Undo.DestroyObjectImmediate(old);
        }
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Build reserve rim");
        EditorSceneManager.MarkSceneDirty(scene);
        Physics.SyncTransforms();
        return $"{rocks} outcrops, {pines} MegaKit pines, {triangles} generated triangles, {swatches.Count} colours";
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.SceneManagement;

// Dumps the open scene's map for export_map_blender.py. Positions are written Z-up, as Blender has them.
public static class ExportMap
{
    private const int TerrainPoints = 513;
    private const int TerrainTexture = 2048;

    [Serializable]
    private class Dump
    {
        public List<Item> objects = new List<Item>();
        public List<Mat> materials = new List<Mat>();
    }

    [Serializable]
    private class Item
    {
        public string name;
        public string group;
        public List<float> vertices = new List<float>();
        public List<float> normals = new List<float>();
        public List<float> uvs = new List<float>();
        public List<Part> parts = new List<Part>();
    }

    [Serializable]
    private class Part
    {
        public string material;
        public List<int> triangles = new List<int>();
    }

    [Serializable]
    private class Mat
    {
        public string name;
        public float[] color = { 1f, 1f, 1f, 1f };
        public float[] emission = new float[3];
        public float smoothness;
        public float metallic;
        public bool transparent;
        public string texture = "";
        public float[] tiling = { 1f, 1f };
        public float[] offset = new float[2];
    }

    public static string Run(string folder)
    {
        Directory.CreateDirectory(folder);
        Dump dump = new Dump();
        Dictionary<string, Item> items = new Dictionary<string, Item>();
        Dictionary<string, int> counts = new Dictionary<string, int>();
        Dictionary<Material, string> materials = new Dictionary<Material, string>();
        List<string> skipped = new List<string>();

        Item ItemFor(string group, string name)
        {
            if (!items.TryGetValue(name, out Item item))
            {
                item = new Item { name = name, group = group };
                items.Add(name, item);
                dump.objects.Add(item);
            }

            return item;
        }

        string Numbered(string name)
        {
            counts.TryGetValue(name, out int count);
            counts[name] = ++count;
            return $"{name} {count:00}";
        }

        void Add(Transform from, string group, string name)
        {
            foreach (MeshRenderer renderer in from.GetComponentsInChildren<MeshRenderer>())
            {
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                if (!renderer.enabled || filter == null || filter.sharedMesh == null || IsShopkeeper(renderer)) continue;

                Append(ItemFor(group, name), filter.sharedMesh, renderer, materials, dump, folder);
            }
        }

        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (!root.activeInHierarchy) continue;

            switch (root.name)
            {
                case "Town":
                    foreach (Transform child in root.transform)
                    {
                        if (child.name.StartsWith("Fence")) Add(child, "Streets", "Fence");
                        else if (child.name == "ReserveGate") Add(child, "Streets", child.name);
                        else Add(child, "Buildings", child.name);
                    }

                    break;
                case "Streets":
                    foreach (Transform child in root.transform)
                    {
                        string kind = Regex.Replace(child.name, @" \(\d+\)$", "");
                        bool single = kind is "StreetLamp" or "Tree" or "Bench" or "Bin" or "ParkedCar";
                        Add(child, "Streets", single ? Numbered(kind) : kind);
                    }

                    break;
                case "BicycleStand":
                case "ShopSign":
                    Add(root.transform, "Streets", root.name);
                    break;
                case "Water":
                    foreach (Transform child in root.transform) Add(child, "Landscape", child.name);
                    break;
                default:
                    if (root.GetComponentInChildren<MeshRenderer>() != null) skipped.Add(root.name);
                    break;
            }
        }

        AddTerrain(Terrain.activeTerrain, ItemFor("Landscape", "Terrain"), dump, folder);
        File.WriteAllText(Path.Combine(folder, "map.json"), JsonConvert.SerializeObject(dump));

        string groups = string.Join(", ", dump.objects.GroupBy(o => o.group).Select(g => $"{g.Key} {g.Count()}"));
        long triangles = dump.objects.Sum(o => o.parts.Sum(p => (long)p.triangles.Count / 3));
        return $"{groups}; {triangles} triangles, {dump.materials.Count} materials; skipped {string.Join(", ", skipped)}";
    }

    // The cats behind the shop counters are characters, not part of the map.
    private static bool IsShopkeeper(Renderer renderer)
    {
        Transform body = renderer.transform.parent;
        return body != null && body.name == "Body" && body.parent != null && body.parent.parent != null &&
               body.parent.parent.name == "Interior";
    }

    private static Vector3 ZUp(Vector3 v)
    {
        return new Vector3(v.x, v.z, v.y);
    }

    private static void Put(List<float> list, Vector3 v)
    {
        list.Add(v.x);
        list.Add(v.y);
        list.Add(v.z);
    }

    private static void Append(Item item, Mesh mesh, MeshRenderer renderer, Dictionary<Material, string> materials,
        Dump dump, string folder)
    {
        Matrix4x4 world = renderer.transform.localToWorldMatrix;
        // Shop linings sit exactly on the outside walls, which renders black in Blender, so pull them in 5 mm a side.
        if (renderer.name == "InteriorKit")
        {
            Vector3 centre = renderer.bounds.center;
            Vector3 size = renderer.bounds.size;
            Vector3 shrink = new Vector3((size.x - 0.01f) / size.x, 1f, (size.z - 0.01f) / size.z);
            world = Matrix4x4.Translate(centre) * Matrix4x4.Scale(shrink) * Matrix4x4.Translate(-centre) * world;
        }

        Matrix4x4 forNormals = world.inverse.transpose;
        // Swapping Y and Z mirrors the mesh, so triangles turn round, unless the object is itself mirrored.
        bool reverse = world.determinant > 0f;
        int first = item.vertices.Count / 3;
        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = mesh.normals;
        Vector2[] uvs = mesh.uv;
        for (int i = 0; i < vertices.Length; i++)
        {
            Put(item.vertices, ZUp(world.MultiplyPoint3x4(vertices[i])));
            Put(item.normals, ZUp(forNormals.MultiplyVector(normals.Length > i ? normals[i] : Vector3.up).normalized));
            Vector2 uv = uvs.Length > i ? uvs[i] : Vector2.zero;
            item.uvs.Add(uv.x);
            item.uvs.Add(uv.y);
        }

        Material[] used = renderer.sharedMaterials;
        for (int sub = 0; sub < mesh.subMeshCount && sub < used.Length; sub++)
        {
            if (used[sub] == null || mesh.GetTopology(sub) != MeshTopology.Triangles) continue;

            string name = Register(used[sub], materials, dump, folder);
            Part part = item.parts.Find(each => each.material == name);
            if (part == null)
            {
                part = new Part { material = name };
                item.parts.Add(part);
            }

            int[] triangles = mesh.GetTriangles(sub);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                part.triangles.Add(first + triangles[i]);
                part.triangles.Add(first + triangles[i + (reverse ? 2 : 1)]);
                part.triangles.Add(first + triangles[i + (reverse ? 1 : 2)]);
            }
        }
    }

    private static string Register(Material material, Dictionary<Material, string> materials, Dump dump, string folder)
    {
        if (materials.TryGetValue(material, out string name)) return name;

        name = material.name;
        for (int i = 2; materials.ContainsValue(name); i++) name = $"{material.name} {i}";
        materials.Add(material, name);

        Mat mat = new Mat { name = name };
        if (material.HasProperty("_BaseColor"))
        {
            Color color = material.GetColor("_BaseColor");
            mat.color = new[] { color.r, color.g, color.b, color.a };
        }

        if (material.IsKeywordEnabled("_EMISSION"))
        {
            Color glow = material.GetColor("_EmissionColor");
            mat.emission = new[] { glow.r, glow.g, glow.b };
        }

        if (material.HasProperty("_Smoothness")) mat.smoothness = material.GetFloat("_Smoothness");
        if (material.HasProperty("_Metallic")) mat.metallic = material.GetFloat("_Metallic");
        mat.transparent = material.HasProperty("_Surface") && material.GetFloat("_Surface") > 0.5f;
        Texture texture = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : null;
        if (texture != null)
        {
            mat.texture = texture.name + ".png";
            Vector2 tiling = material.GetTextureScale("_BaseMap");
            Vector2 offset = material.GetTextureOffset("_BaseMap");
            mat.tiling = new[] { tiling.x, tiling.y };
            mat.offset = new[] { offset.x, offset.y };
            Texture2D copy = Readable(texture);
            File.WriteAllBytes(Path.Combine(folder, mat.texture), copy.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(copy);
        }

        dump.materials.Add(mat);
        return name;
    }

    private static Texture2D Readable(Texture texture)
    {
        RenderTexture target = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32,
            RenderTextureReadWrite.sRGB);
        Graphics.Blit(texture, target);
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = target;
        Texture2D copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
        copy.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
        copy.Apply();
        RenderTexture.active = before;
        RenderTexture.ReleaseTemporary(target);
        return copy;
    }

    private static void AddTerrain(Terrain terrain, Item item, Dump dump, string folder)
    {
        TerrainData data = terrain.terrainData;
        Vector3 origin = terrain.transform.position;
        Vector3 size = data.size;
        for (int z = 0; z < TerrainPoints; z++)
        {
            for (int x = 0; x < TerrainPoints; x++)
            {
                float u = x / (TerrainPoints - 1f);
                float v = z / (TerrainPoints - 1f);
                Vector3 point = origin + new Vector3(u * size.x, data.GetInterpolatedHeight(u, v), v * size.z);
                Put(item.vertices, ZUp(point));
                Put(item.normals, ZUp(data.GetInterpolatedNormal(u, v)));
                item.uvs.Add(u);
                item.uvs.Add(v);
            }
        }

        Part part = new Part { material = "Terrain" };
        item.parts.Add(part);
        int holes = data.holesResolution;
        for (int z = 0; z < TerrainPoints - 1; z++)
        {
            for (int x = 0; x < TerrainPoints - 1; x++)
            {
                if (data.IsHole((int)((x + 0.5f) / (TerrainPoints - 1) * holes),
                        (int)((z + 0.5f) / (TerrainPoints - 1) * holes))) continue;

                int a = z * TerrainPoints + x;
                int b = a + TerrainPoints;
                part.triangles.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b });
            }
        }

        dump.materials.Add(new Mat { name = "Terrain", texture = "TerrainPaint.png" });
        BakePaint(data, Path.Combine(folder, "TerrainPaint.png"));
    }

    // The painted layers as one picture of the whole terrain.
    private static void BakePaint(TerrainData data, string path)
    {
        float[,,] weights = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
        TerrainLayer[] layers = data.terrainLayers;
        Texture2D[] textures = layers.Select(layer => Readable(layer.diffuseTexture)).ToArray();
        float metres = data.size.x / TerrainTexture;
        // Each layer is averaged down to about the size one of its tiles has in the picture, so it does not speckle.
        Color[][] tiles = new Color[layers.Length][];
        int[] sizes = new int[layers.Length];
        for (int i = 0; i < layers.Length; i++)
        {
            int side = Mathf.Clamp(Mathf.RoundToInt(layers[i].tileSize.x / metres), 1, textures[i].width);
            sizes[i] = side;
            tiles[i] = Shrink(textures[i], side);
        }

        Color32[] pixels = new Color32[TerrainTexture * TerrainTexture];
        for (int y = 0; y < TerrainTexture; y++)
        {
            for (int x = 0; x < TerrainTexture; x++)
            {
                float u = (x + 0.5f) / TerrainTexture;
                float v = (y + 0.5f) / TerrainTexture;
                float ax = u * (data.alphamapWidth - 1);
                float ay = v * (data.alphamapHeight - 1);
                int x0 = (int)ax;
                int y0 = (int)ay;
                int x1 = Mathf.Min(x0 + 1, data.alphamapWidth - 1);
                int y1 = Mathf.Min(y0 + 1, data.alphamapHeight - 1);
                Color sum = Color.black;
                for (int i = 0; i < layers.Length; i++)
                {
                    float weight = Mathf.Lerp(Mathf.Lerp(weights[y0, x0, i], weights[y0, x1, i], ax - x0),
                        Mathf.Lerp(weights[y1, x0, i], weights[y1, x1, i], ax - x0), ay - y0);
                    if (weight <= 0f) continue;

                    float tu = Mathf.Repeat((u * data.size.x + layers[i].tileOffset.x) / layers[i].tileSize.x, 1f);
                    float tv = Mathf.Repeat((v * data.size.z + layers[i].tileOffset.y) / layers[i].tileSize.y, 1f);
                    sum += tiles[i][(int)(tv * sizes[i]) * sizes[i] + (int)(tu * sizes[i])] * weight;
                }

                sum.a = 1f;
                pixels[y * TerrainTexture + x] = sum;
            }
        }

        Texture2D paint = new Texture2D(TerrainTexture, TerrainTexture, TextureFormat.RGBA32, false);
        paint.SetPixels32(pixels);
        File.WriteAllBytes(path, paint.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(paint);
        foreach (Texture2D texture in textures) UnityEngine.Object.DestroyImmediate(texture);
    }

    private static Color[] Shrink(Texture2D texture, int side)
    {
        Color[] source = texture.GetPixels();
        Color[] result = new Color[side * side];
        int[] count = new int[side * side];
        for (int y = 0; y < texture.height; y++)
        {
            for (int x = 0; x < texture.width; x++)
            {
                int at = y * side / texture.height * side + x * side / texture.width;
                result[at] += source[y * texture.width + x];
                count[at]++;
            }
        }

        for (int i = 0; i < result.Length; i++) result[i] /= count[i];
        return result;
    }
}

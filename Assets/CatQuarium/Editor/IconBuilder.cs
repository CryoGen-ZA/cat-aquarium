using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Draws placeholder icons from a description of their colour at each point.
    internal static class IconBuilder
    {
        private const string Folder = Root + "/Generated";
        private const int Samples = 4;

        /// <summary>
        /// Draws an icon and imports it as a sprite.
        /// </summary>
        /// <param name="name">File name without an ending.</param>
        /// <param name="size">Width and height in pixels.</param>
        /// <param name="shade">
        /// The colour at a point of a square running from -1 to 1; clear outside the shape. Sampled several times a
        /// pixel to smooth edges.
        /// </param>
        internal static Sprite Draw(string name, int size, Func<Vector2, Color> shade)
        {
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color sum = Color.clear;
                for (int s = 0; s < Samples * Samples; s++)
                {
                    float x = (i % size + (s % Samples + 0.5f) / Samples) / size;
                    float y = (i / size + (s / Samples + 0.5f) / Samples) / size;
                    Color sample = shade(new Vector2(x, y) * 2f - Vector2.one);
                    // Weighted by coverage, so clear samples do not darken the edge.
                    sum += new Color(sample.r * sample.a, sample.g * sample.a, sample.b * sample.a, sample.a);
                }

                pixels[i] = sum.a > 0f
                    ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a / (Samples * Samples))
                    : Color.clear;
            }

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            string path = $"{Folder}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}

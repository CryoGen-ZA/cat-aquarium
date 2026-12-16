using System.IO;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Editor.Water
{
    /// Reads and writes the reserve flow map PNG with the import settings the water shader needs.
    public static class FlowMapAsset
    {
        public const string Path = "Assets/CatQuarium/Content/Environment/World/Water/ReserveFlowMap.png";

        /// Pixels of the flow map, or a blank map if the file does not exist yet.
        public static Color32[] Load()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
            if (tex == null || tex.width != FlowMapCodec.Resolution || tex.height != FlowMapCodec.Resolution || !tex.isReadable)
            {
                return FlowMapCodec.Blank();
            }

            return tex.GetPixels32();
        }

        /// Writes the pixels to the PNG, (re)imports it and returns the texture asset.
        public static Texture2D Save(Color32[] pixels)
        {
            string full = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", Path));
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full));
            var tex = new Texture2D(FlowMapCodec.Resolution, FlowMapCodec.Resolution, TextureFormat.RGBA32, false, true);
            tex.SetPixels32(pixels);
            File.WriteAllBytes(full, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(Path);
            bool changed = imp.sRGBTexture || imp.mipmapEnabled || !imp.isReadable || imp.wrapMode != TextureWrapMode.Clamp
                || imp.textureCompression != TextureImporterCompression.Uncompressed || imp.alphaIsTransparency;
            if (changed)
            {
                imp.textureType = TextureImporterType.Default;
                imp.sRGBTexture = false;
                imp.mipmapEnabled = false;
                imp.isReadable = true;
                imp.alphaIsTransparency = false;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.filterMode = FilterMode.Bilinear;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
        }
    }
}

using CatQuarium.Cleaning;
using CatQuarium.Equipment;
using FishNet.Object;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Creates the patches of grime and the object that holds the shop's dirt.
    internal static class DirtBuilder
    {
        private const string PrefabPath = Root + "/Generated/DirtSpot.prefab";
        private const int Looks = 3;

        internal static void Build(DirtSO config, EquipmentSO mop)
        {
            if (config.Mop == null)
            {
                Set(config, "mop", mop);
            }

            // A scene object, so FishNet spawns it with the session.
            ShopDirt dirt = new GameObject("ShopDirt", typeof(NetworkObject)).AddComponent<ShopDirt>();
            Set(dirt, "config", config);
            Set(dirt, "spotPrefab", CreateSpotPrefab(config));
        }

        private static DirtSpot CreateSpotPrefab(DirtSO config)
        {
            Material[] looks = new Material[Looks];
            for (int i = 0; i < looks.Length; i++)
            {
                looks[i] = CreateGrimeMaterial($"Grime{i + 1}", config.Colour, i);
            }

            GameObject root = new GameObject("DirtSpot");
            // To be aimed at, without getting in the way of anything.
            BoxCollider touch = root.AddComponent<BoxCollider>();
            touch.isTrigger = true;
            touch.center = new Vector3(0f, 0.02f, 0f);
            touch.size = new Vector3(1f, 0.04f, 1f);

            Transform face = CreateProp("Grime", PrimitiveType.Quad, root.transform, looks[0]);
            face.localEulerAngles = new Vector3(90f, 0f, 0f);
            MeshRenderer picture = face.GetComponent<MeshRenderer>();
            picture.shadowCastingMode = ShadowCastingMode.Off;
            DirtSpot spot = root.AddComponent<DirtSpot>();
            Set(spot, "picture", picture);
            SetArray(spot, "looks", looks);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<DirtSpot>();
        }

        private static Material CreateGrimeMaterial(string name, Color colour, int look)
        {
            Sprite grime = IconBuilder.Draw(name, 128, point => Shade(point, look));
            Material material = CreateTransparentMaterial(name, colour, 0f);
            material.SetTexture("_BaseMap", grime.texture);
            return material;
        }

        /// A smear with a ragged, fading edge and uneven darkness, with specks of dirt around it.
        private static Color Shade(Vector2 point, int look)
        {
            // Moves to another part of the noise, so that every look has its own shape.
            Vector2 offset = new Vector2(11.3f, 7.9f) * (look + 1);
            float ragged = Noise(point * 2.5f + offset);
            float mottle = Noise(point * 5f + offset * 2f);

            float edge = 0.3f + 0.65f * ragged;
            float smear = Mathf.Clamp01((edge - point.magnitude) / 0.25f);
            float alpha = smear * Mathf.Lerp(0.35f, 1f, mottle);

            bool speck = Noise(point * 11f + offset * 3f) > 0.79f && point.magnitude < 0.85f;
            if (speck)
            {
                alpha = Mathf.Max(alpha, 0.65f);
            }

            float light = Mathf.Lerp(0.55f, 1f, Noise(point * 3.5f - offset));
            return new Color(light, light, light, alpha);
        }

        private static float Noise(Vector2 at)
        {
            return Mathf.PerlinNoise(at.x, at.y);
        }
    }
}

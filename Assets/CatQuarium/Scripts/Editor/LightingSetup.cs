using System.Collections.Generic;
using CatQuarium.Shop.Upgrades;
using FishNet.Object;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatQuarium.Editor
{
    /// Makes the open scene ready for its bounce light to be baked into probes.
    internal static class LightingSetup
    {
        private const string SettingsPath = "Assets/CatQuarium/Content/Environment/World/Config/Lighting.lighting";
        // Anything smaller bounces too little light to be worth the bake time.
        private const float SmallestContributor = 0.4f;
        private const float ProbeMargin = 2f;
        private const string ProbesName = "TownProbes";

        internal static void Prepare()
        {
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                // Direct light and shadows stay live; only the bounce is baked.
                light.lightmapBakeType = LightmapBakeType.Mixed;
            }

            // Walls an upgrade takes down are left out, or the probes where they stood would stay dark once they are gone.
            List<GameObject> barriers = new List<GameObject>();
            foreach (UpgradeGate gate in Object.FindObjectsByType<UpgradeGate>())
            {
                gate.GetBarriers(barriers);
            }

            // A flag left on one from earlier would still put it in the bake.
            foreach (GameObject barrier in barriers)
            {
                foreach (MeshRenderer renderer in barrier.GetComponentsInChildren<MeshRenderer>(true))
                {
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,
                        GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) & ~StaticEditorFlags.ContributeGI);
                }
            }

            Bounds town = default;
            bool any = false;
            foreach (MeshRenderer renderer in Object.FindObjectsByType<MeshRenderer>())
            {
                if (!Contributes(renderer) || IsPartOf(renderer.transform, barriers)) continue;

                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,
                    GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) | StaticEditorFlags.ContributeGI);
                renderer.receiveGI = ReceiveGI.LightProbes;
                if (any)
                {
                    town.Encapsulate(renderer.bounds);
                }
                else
                {
                    town = renderer.bounds;
                    any = true;
                }
            }

            // The ground bounces light too, but takes its own from the probes rather than from a lightmap.
            foreach (Terrain terrain in Object.FindObjectsByType<Terrain>())
            {
                SerializedObject serialized = new SerializedObject(terrain);
                serialized.FindProperty("m_ScaleInLightmap").floatValue = 0f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            town.Expand(ProbeMargin * 2f);
            GameObject existing = GameObject.Find(ProbesName);
            ProbeVolume probes = existing != null
                ? existing.GetComponent<ProbeVolume>()
                : new GameObject(ProbesName).AddComponent<ProbeVolume>();
            probes.transform.position = town.center;
            probes.mode = ProbeVolume.Mode.Local;
            probes.size = town.size;

            AssignSettings();
        }

        private static bool IsPartOf(Transform part, List<GameObject> wholes)
        {
            foreach (GameObject whole in wholes)
            {
                if (part.IsChildOf(whole.transform)) return true;
            }

            return false;
        }

        private static bool Contributes(MeshRenderer renderer)
        {
            if (!renderer.enabled || renderer.GetComponent<MeshFilter>() == null) return false;
            // Text, and whatever moves or is switched at runtime.
            if (renderer.GetComponent<TextMesh>() != null) return false;
            if (renderer.GetComponentInParent<NetworkObject>() != null) return false;

            Material material = renderer.sharedMaterial;
            if (material == null || material.renderQueue >= (int)RenderQueue.Transparent) return false;

            Vector3 size = renderer.bounds.size;
            return Mathf.Max(size.x, size.y, size.z) >= SmallestContributor;
        }

        private static void AssignSettings()
        {
            LightingSettings settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsPath);
            if (settings == null)
            {
                settings = new LightingSettings { name = "Lighting" };
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }

            // The compute GPU baker, which the bake also sets; the OpenCL one would need drivers that are not guaranteed.
            settings.lightmapper = LightingSettings.Lightmapper.UnityComputeGPU;
            settings.bakedGI = true;
            settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
            settings.directSampleCount = 32;
            settings.indirectSampleCount = 1024;
            settings.environmentSampleCount = 512;
            // The rooms are lit by one small lamp each, and too few samples leaves cloudy patches on their walls.
            settings.lightProbeSampleCountMultiplier = 32;
            EditorUtility.SetDirty(settings);
            Lightmapping.lightingSettings = settings;
        }
    }
}

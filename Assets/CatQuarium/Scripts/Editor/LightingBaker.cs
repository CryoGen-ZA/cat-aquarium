using CatQuarium.Environment.Day;
using CatQuarium.Environment.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CatQuarium.Editor
{
    /// Bakes the town's bounce light once for each of <see cref="LightingScenarios"/>.
    internal static class LightingBaker
    {
        private const string ScenesFolder = "Assets/CatQuarium/Content/Scenes";
        private const string ScenePath = ScenesFolder + "/FishingReserve.unity";
        private const string SetFolder = ScenesFolder + "/FishingReserve";
        private const string SetPath = SetFolder + "/FishingReserve Baking Set.asset";
        // The sun is below the horizon, and the lamps lit, from this point of the day.
        private const float NightStarts = 2f / 3f;

        [MenuItem("Cat-Quarium/Bake Lighting")]
        internal static void Bake()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Scene scene = EditorSceneManager.OpenScene(ScenePath);
            LightingSetup.Prepare();
            DayLighting lighting = Object.FindAnyObjectByType<DayLighting>();
            StreetLamps lamps = Object.FindAnyObjectByType<StreetLamps>();
            Light sun = RenderSettings.sun;
            // The main menu shows the scene as saved, so it is put back afterwards.
            (Quaternion facing, Color colour, float strength) = (sun.transform.rotation, sun.color, sun.intensity);
            (Color sky, Color equator, Color ground) = (RenderSettings.ambientSkyColor,
                RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor);
            ProbeVolumeBakingSet set = LoadOrCreateSet(scene);
            ProbeReferenceVolume.instance.SetActiveBakingSet(set);
            // Chosen on every bake: a reopened scene can fall back to the older GPU baker, which needs OpenCL.
            Lightmapping.lightingSettings.lightmapper = LightingSettings.Lightmapper.UnityComputeGPU;

            // Midday last, as what the scene keeps from its latest bake should be daytime.
            foreach (int index in new[] { 0, 2, 3, 1 })
            {
                (string name, float progress) = LightingScenarios.All[index];
                lighting.ApplyLights(progress);
                lamps.Switch(progress >= NightStarts);
                ProbeReferenceVolume.instance.lightingScenario = name;
                if (!Lightmapping.Bake())
                {
                    Debug.LogError($"Baking the {name} lighting failed. See the messages above.");
                    break;
                }
            }

            // Back to how the scene was saved: the day cycle lights it from there.
            lighting.ApplyLights(0f);
            lamps.Switch(false);
            sun.transform.rotation = facing;
            sun.color = colour;
            sun.intensity = strength;
            sun.enabled = true;
            RenderSettings.sun = sun;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            foreach (Light light in Object.FindObjectsByType<Light>())
            {
                if (light != sun && light.type == LightType.Directional)
                {
                    light.enabled = false;
                }
            }

            ProbeReferenceVolume.instance.lightingScenario = LightingScenarios.All[0].Name;
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        private static ProbeVolumeBakingSet LoadOrCreateSet(Scene scene)
        {
            ProbeVolumeBakingSet set = AssetDatabase.LoadAssetAtPath<ProbeVolumeBakingSet>(SetPath);
            if (set == null)
            {
                if (!AssetDatabase.IsValidFolder(SetFolder))
                {
                    AssetDatabase.CreateFolder(ScenesFolder, "FishingReserve");
                }

                set = ScriptableObject.CreateInstance<ProbeVolumeBakingSet>();
                AssetDatabase.CreateAsset(set, SetPath);
                set.TryAddScene(AssetDatabase.AssetPathToGUID(scene.path));
            }

            // The town is about 170 x 15 x 115 m: at 1 m that was over 300,000 probes for each of four scenarios.
            set.minDistanceBetweenProbes = 2f;
            set.simplificationLevels = 3;
            // Lets sky and ambient light follow the clock smoothly instead of only through the bakes.
            set.skyOcclusion = true;
            set.skyOcclusionBakingSamples = 512;
            foreach ((string name, float _) in LightingScenarios.All)
            {
                set.TryAddScenario(name);
            }

            EditorUtility.SetDirty(set);
            return set;
        }
    }
}

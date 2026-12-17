using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using CatQuarium.Environment.Day;
using CatQuarium.Player;

/// Fixed viewpoints for profiling runs. Run through `unity command script run` while hosting a game in Play Mode.
public static class Perf
{
    private struct View
    {
        public string Id;
        public float X, Z, Lift;
        public float TX, TZ, TargetAbove;
        public float Clock;
    }

    // Clock seconds: day is 720 s, morning 300, afternoon 300, night from 600.
    private const float Midday = 240f;
    private const float Night = 700f;

    private static readonly View[] Views =
    {
        new View { Id = "S0", X = 485, Z = 239, Lift = 0f, TX = 485, TZ = 300, TargetAbove = 250, Clock = Midday },
        new View { Id = "S1", X = 330, Z = 330, Lift = 12f, TX = 150, TZ = 110, TargetAbove = -20, Clock = Midday },
        new View { Id = "S1b", X = 330, Z = 330, Lift = 12f, TX = 330, TZ = 520, TargetAbove = 0, Clock = Midday },
        new View { Id = "S2", X = 385, Z = 233, Lift = 0f, TX = 300, TZ = 225, TargetAbove = 3, Clock = Midday },
        new View { Id = "S3", X = 225, Z = 120, Lift = 0f, TX = 190, TZ = 60, TargetAbove = 0, Clock = Midday },
        new View { Id = "S4", X = 468, Z = 180, Lift = 0f, TX = 500, TZ = 250, TargetAbove = 3, Clock = Midday },
        new View { Id = "S5", X = 468, Z = 180, Lift = 0f, TX = 500, TZ = 250, TargetAbove = 3, Clock = Night },
    };

    /// Moves the local player to a viewpoint, aims the camera, and sets the clock. Host only.
    public static string Goto(string id)
    {
        View v = Views.First(x => x.Id == id);
        Terrain terrain = Terrain.activeTerrain;
        var player = Object.FindAnyObjectByType<FirstPersonController>(FindObjectsInactive.Include);
        var characterController = player.GetComponent<CharacterController>();
        player.enabled = false;
        if (characterController)
        {
            characterController.enabled = false;
        }

        float ground = terrain.SampleHeight(new Vector3(v.X, 0, v.Z)) + terrain.transform.position.y;
        Vector3 feet = new Vector3(v.X, ground + 0.05f + v.Lift, v.Z);
        player.transform.position = feet;
        Camera cam = player.GetComponentInChildren<Camera>(true);
        Vector3 target = new Vector3(v.TX, terrain.SampleHeight(new Vector3(v.TX, 0, v.TZ)) + v.TargetAbove, v.TZ);
        Vector3 flat = new Vector3(target.x - feet.x, 0, target.z - feet.z);
        player.transform.rotation = Quaternion.LookRotation(flat.sqrMagnitude > 0.01f ? flat : Vector3.forward);
        cam.transform.rotation = Quaternion.LookRotation(target - cam.transform.position);

        var day = Object.FindAnyObjectByType<DayCycle>();
        day.Restore(1, v.Clock);
        return $"{id} feet={feet:F1} cam={cam.transform.position:F1} fwd={cam.transform.forward:F2} clock={v.Clock}";
    }

    /// Camera, terrain and render facts for the report header.
    public static string Info()
    {
        var sb = new StringBuilder();
        Camera cam = Camera.main;
        sb.AppendLine($"cam {cam.pixelWidth}x{cam.pixelHeight} far={cam.farClipPlane} fov={cam.fieldOfView}");
        sb.AppendLine($"gpu={SystemInfo.graphicsDeviceName} api={SystemInfo.graphicsDeviceType} vram={SystemInfo.graphicsMemorySize}MB");
        sb.AppendLine($"cpu={SystemInfo.processorModel} x{SystemInfo.processorCount}");
        sb.AppendLine($"vsync={QualitySettings.vSyncCount} targetFps={Application.targetFrameRate} timeScale={Time.timeScale}");
        return sb.ToString();
    }

    // Values read from the scene before any experiment; Reset puts them back. Everything here lives on scene objects or
    // on a Volume created at runtime, so it is gone when Play Mode stops. No asset is written.
    private const float DetailDistance = 157f;
    private const float DetailDensity = 0.75f;
    private const float TreeDistance = 220f;
    private const float BasemapDistance = 1000f;
    private const int CarTriangles = 50000;

    /// Applies one named experiment, or "reset" to undo them all.
    public static string Exp(string name)
    {
        Terrain terrain = Terrain.activeTerrain;
        Reset(terrain);
        switch (name)
        {
            case "reset": break;
            case "ssao_off": Ssao(v => v.intensity = 0f); break;
            case "ssao_depth": Ssao(v => v.depthSource = ScreenSpaceAmbientOcclusionDepthSource.Depth); break;
            case "ssao_depth_half":
                Ssao(v =>
                {
                    v.depthSource = ScreenSpaceAmbientOcclusionDepthSource.Depth;
                    v.downsample = true;
                    v.blurQuality = ScreenSpaceAmbientOcclusionBlurQuality.Medium;
                });
                break;
            case "ssao_dn_half": Ssao(v => v.downsample = true); break;
            case "ssao_after_opaque":
                Ssao(v =>
                {
                    v.depthSource = ScreenSpaceAmbientOcclusionDepthSource.Depth;
                    v.afterOpaque = true;
                });
                break;
            case "ssao_depth_prime":
                Ssao(v => v.depthSource = ScreenSpaceAmbientOcclusionDepthSource.Depth);
                Prime(DepthPrimingMode.Forced);
                break;
            case "ssao_off_prime":
                Ssao(v => v.intensity = 0f);
                Prime(DepthPrimingMode.Forced);
                break;
            case "details_off": terrain.detailObjectDistance = 0f; break;
            case "details_80": terrain.detailObjectDistance = 80f; break;
            case "details_50": terrain.detailObjectDistance = 50f; break;
            case "density_50": terrain.detailObjectDensity = 0.5f; break;
            case "trees_off": terrain.treeDistance = 0f; break;
            case "trees_150": terrain.treeDistance = 150f; break;
            case "trees_120": terrain.treeDistance = 120f; break;
            case "heightmap_off": terrain.drawHeightmap = false; break;
            case "basemap_150": terrain.basemapDistance = 150f; break;
            case "terrain_vegetation_off": terrain.drawTreesAndFoliage = false; break;
            case "cars_off": SetCars(false, UnityEngine.Rendering.ShadowCastingMode.On); break;
            case "cars_noshadow": SetCars(true, UnityEngine.Rendering.ShadowCastingMode.Off); break;
            case "shadows_off": RenderSettings.sun.shadows = LightShadows.None; break;
            case "sun_hard": RenderSettings.sun.shadows = LightShadows.Hard; break;
            case "combo_safe":
                Ssao(v => v.depthSource = ScreenSpaceAmbientOcclusionDepthSource.Depth);
                terrain.detailObjectDistance = 80f;
                terrain.treeDistance = 150f;
                terrain.basemapDistance = 150f;
                break;
            default: return "unknown experiment " + name;
        }

        return $"exp={name} detail={terrain.detailObjectDistance}/{terrain.detailObjectDensity} trees={terrain.treeDistance} basemap={terrain.basemapDistance} heightmap={terrain.drawHeightmap} veg={terrain.drawTreesAndFoliage} sun={RenderSettings.sun.shadows} ssaoVolume={GameObject.Find("PerfVolume") != null}";
    }

    private static void Reset(Terrain terrain)
    {
        terrain.detailObjectDistance = DetailDistance;
        terrain.detailObjectDensity = DetailDensity;
        terrain.treeDistance = TreeDistance;
        terrain.basemapDistance = BasemapDistance;
        terrain.drawHeightmap = true;
        terrain.drawTreesAndFoliage = true;
        RenderSettings.sun.shadows = LightShadows.Soft;
        SetCars(true, UnityEngine.Rendering.ShadowCastingMode.On);
        Prime(DepthPrimingMode.Disabled);
        GameObject volume = GameObject.Find("PerfVolume");
        if (volume != null)
        {
            Object.Destroy(volume.GetComponent<Volume>().profile);
            Object.Destroy(volume);
        }
    }

    private static void Ssao(System.Action<ScreenSpaceAmbientOcclusionVolumeOverride> change)
    {
        var go = new GameObject("PerfVolume");
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1000f;
        volume.weight = 1f;
        volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var copy = volume.profile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true);
        // Start from what the project's volume resolves to, so only the named change differs.
        // From the default profile, not the live stack: the stack still holds a Volume that was just destroyed.
        VolumeManager.instance.globalDefaultProfile.TryGet(out ScreenSpaceAmbientOcclusionVolumeOverride current);
        foreach (var property in typeof(ScreenSpaceAmbientOcclusionVolumeOverride).GetProperties(
                     System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance
                     | System.Reflection.BindingFlags.DeclaredOnly))
        {
            if (property.CanRead && property.CanWrite)
            {
                property.SetValue(copy, property.GetValue(current));
            }
        }

        change(copy);
    }

    // Changes the live renderer object only; the renderer data asset is not written.
    private static void Prime(DepthPrimingMode mode)
    {
        var renderer = UniversalRenderPipeline.asset.scriptableRenderer as UniversalRenderer;
        renderer.depthPrimingMode = mode;
    }

    private static void SetCars(bool visible, UnityEngine.Rendering.ShadowCastingMode shadows)
    {
        foreach (MeshFilter filter in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            Mesh mesh = filter.sharedMesh;
            if (mesh == null) continue;

            long triangles = 0;
            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                triangles += mesh.GetIndexCount(i) / 3;
            }

            if (triangles < CarTriangles) continue;

            var renderer = filter.GetComponent<Renderer>();
            renderer.enabled = visible;
            renderer.shadowCastingMode = shadows;
        }
    }
}

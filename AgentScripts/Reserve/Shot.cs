using System.IO;
using UnityEngine;
using UnityEditor;

/// Renders one frame from a temporary camera (edit mode) to a PNG: Shot.Take(x,y,z, tx,ty,tz, fov, path).
public static class Shot
{
    /// Like Take, but y and ty are heights above the terrain at their x,z.
    public static string TakeG(float x, float y, float z, float tx, float ty, float tz, float fov, string path)
    {
        var t = Terrain.activeTerrain;
        return Take(x, t.SampleHeight(new Vector3(x, 0, z)) + y, z, tx, t.SampleHeight(new Vector3(tx, 0, tz)) + ty, tz, fov, path);
    }

    public static string Take(float x, float y, float z, float tx, float ty, float tz, float fov, string path)
    {
        var go = new GameObject("ShotCam") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 3000f;
        cam.clearFlags = CameraClearFlags.Skybox;
        go.transform.position = new Vector3(x, y, z);
        go.transform.rotation = Quaternion.LookRotation(new Vector3(tx, ty, tz) - go.transform.position);
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        var urp = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        urp.renderPostProcessing = false;
        urp.requiresDepthTexture = true;
        urp.requiresColorTexture = true;
        for (int pass = 0; pass < 4; pass++)
        {
            cam.Render();
        }

        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(go);
        return "saved " + path;
    }
}

using UnityEngine;
using UnityEditor;
public static class Cam
{
    public static string Look(float x, float y, float z, float tx, float ty, float tz)
    {
        var sv = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
        sv.orthographic = false;
        sv.cameraSettings.nearClip = 0.05f;
        var pos = new Vector3(x, y, z);
        sv.LookAt(pos, Quaternion.LookRotation(new Vector3(tx, ty, tz) - pos), 0.01f);
        sv.Repaint();
        return "ok " + pos;
    }
}

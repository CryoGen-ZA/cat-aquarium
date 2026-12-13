using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
public static class PathCheck
{
    public static string Run()
    {
        var shop = GameObject.Find("Town/Fish Shop").transform;
        Vector3 inside = shop.TransformPoint(new Vector3(-1.8f, 0f, -5.5f));
        Vector3 yard = shop.TransformPoint(new Vector3(-1.8f, 0f, -9.5f));
        var path = new NavMeshPath();
        bool a = NavMesh.SamplePosition(inside, out var h1, 1.5f, NavMesh.AllAreas);
        bool b = NavMesh.SamplePosition(yard, out var h2, 1.5f, NavMesh.AllAreas);
        bool ok = a && b && NavMesh.CalculatePath(h1.position, h2.position, NavMesh.AllAreas, path);
        // Frame the door for a picture.
        var sv = SceneView.lastActiveSceneView;
        if (sv != null) { sv.LookAt(shop.TransformPoint(new Vector3(-1.8f, 1.5f, -8f)), Quaternion.LookRotation(shop.TransformDirection(new Vector3(0.3f, -0.25f, 1f))), 7f); sv.Repaint(); }
        return "inside " + a + " yard " + b + " path " + ok + " status " + path.status;
    }
}

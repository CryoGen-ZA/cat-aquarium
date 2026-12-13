using UnityEngine;
using UnityEditor.SceneManagement;
public static class RayCheck
{
    public static string Run()
    {
        var shop = GameObject.Find("Town/Fish Shop").transform;
        Physics.SyncTransforms(); var sb = new System.Text.StringBuilder();
        foreach (float x in new[] { -4f, -2.6f, -2.2f, -1.8f, -1.4f, -1.0f, 2f })
        {
            Vector3 from = shop.TransformPoint(new Vector3(x, 1.0f, -5f));
            Vector3 to = shop.TransformPoint(new Vector3(x, 1.0f, -10f));
            bool hit = Physics.Linecast(from, to, out var h);
            sb.AppendLine("x " + x + (hit ? " blocked by " + h.collider.name + " at " + h.distance.ToString("0.00") : " clear"));
        }
        Vector3 hf = shop.TransformPoint(new Vector3(-1.8f, 3.2f, -5f)), ht = shop.TransformPoint(new Vector3(-1.8f, 3.2f, -10f));
        sb.AppendLine("above door (y3.2): " + (Physics.Linecast(hf, ht, out var hh) ? "blocked by " + hh.collider.name : "clear"));
        sb.AppendLine("scene dirty " + EditorSceneManager.GetActiveScene().isDirty);
        return sb.ToString();
    }
}

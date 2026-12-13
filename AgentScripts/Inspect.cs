using UnityEngine;
using UnityEditor.SceneManagement;
using System.Text;
public static class Inspect
{
    public static string Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine(EditorSceneManager.GetActiveScene().name + " loaded=" + EditorSceneManager.GetActiveScene().isLoaded);
        var shop = GameObject.Find("Town/Fish Shop") ?? GameObject.Find("Fish Shop");
        sb.AppendLine("shop " + (shop ? shop.transform.position + " " + shop.transform.eulerAngles : "null"));
        if (shop == null) return sb.ToString();
        foreach (Transform c in shop.transform)
        {
            sb.AppendLine(c.name + " local " + c.localPosition + " world " + c.position);
        }
        foreach (var n in new[]{"DeliveryArea","CrateRack","OrderDesk","RodRack","BreedingRoom"})
        {
            var t = FindDeep(shop.transform, n);
            if (t == null) continue;
            sb.AppendLine("== " + n + " " + t.localPosition);
            foreach (Transform c in t) sb.AppendLine("   " + c.name + " " + c.localPosition);
        }
        return sb.ToString();
    }
    static Transform FindDeep(Transform r, string n)
    {
        foreach (Transform c in r) { if (c.name == n) return c; var f = FindDeep(c, n); if (f) return f; }
        return null;
    }
}

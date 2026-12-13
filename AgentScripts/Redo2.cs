using System.Reflection;
using UnityEngine;
public static class RunInterior
{
    public static string One(string name)
    {
        var t = typeof(CatQuarium.Editor.TownBuilder);
        var themes = (System.Array)t.GetField("Themes", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        foreach (var th in themes)
        {
            var bn = (string)th.GetType().GetField("building").GetValue(th);
            if (bn == name) return (string)t.GetMethod("Interior", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new[] { th });
        }
        return "no theme";
    }
}
public static class Redo
{
    public static string Cafe()
    {
        var b = GameObject.Find("Town/Cafe").transform;
        Object.DestroyImmediate(b.Find("Interior").gameObject);
        Object.DestroyImmediate(b.Find("InteriorKit").gameObject);
        return RunInterior.One("Cafe");
    }
}

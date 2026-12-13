using UnityEngine;
using UnityEngine;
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

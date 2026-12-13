using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using CatQuarium.Shop.Stock;
public static class PlaceBin
{
    public static string Dirty() => EditorSceneManager.GetActiveScene().isDirty.ToString();

    public static string Run()
    {
        var shop = GameObject.Find("Town/Fish Shop");
        if (shop == null) return "no shop";
        if (shop.transform.Find("CrateBin") != null) return "exists";

        var root = new GameObject("CrateBin");
        Undo.RegisterCreatedObjectUndo(root, "Place crate bin");
        root.transform.SetParent(shop.transform, false);
        root.transform.localPosition = new Vector3(2.4f, 0.04f, -6.4f);
        root.AddComponent<CrateBin>();

        var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "Body";
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.4f, 0f);
        body.transform.localScale = new Vector3(0.6f, 0.4f, 0.6f);   // cylinder is 2 tall: 0.8 m

        var lid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        lid.name = "Lid";
        lid.transform.SetParent(root.transform, false);
        lid.transform.localPosition = new Vector3(0f, 0.83f, 0f);
        lid.transform.localScale = new Vector3(0.66f, 0.03f, 0.66f);
        Object.DestroyImmediate(lid.GetComponent<Collider>());

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        return "placed at " + root.transform.position;
    }
}

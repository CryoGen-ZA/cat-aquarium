using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using CatQuarium.Shop.Cleaning;

public static class BackDoor
{
    public static string Run()
    {
        var shop = GameObject.Find("Town/Fish Shop").transform;
        if (shop.Find("BackDoorLintel") != null) return "already";
        var back = shop.Find("BackWall");
        float y = back.localPosition.y, z = back.localPosition.z;
        float doorX = -1.8f, doorW = 1.2f;
        float leftEnd = doorX - doorW * 0.5f, rightStart = doorX + doorW * 0.5f;

        // The left piece keeps the original object.
        var right = (GameObject)Object.Instantiate(back.gameObject, shop);
        right.name = "BackWall";
        var lintel = (GameObject)Object.Instantiate(back.gameObject, shop);
        lintel.name = "BackDoorLintel";
        Undo.RegisterCreatedObjectUndo(right, "Back door"); Undo.RegisterCreatedObjectUndo(lintel, "Back door");

        float left0 = -6f, right1 = 6f;
        Set(back.gameObject.transform, (left0 + leftEnd) * 0.5f, y, z, leftEnd - left0, 4.5f);
        Set(right.transform, (rightStart + right1) * 0.5f, y, z, right1 - rightStart, 4.5f);
        Set(lintel.transform, doorX, 3.65f, z, doorW, 1.7f);

        // The yard.
        string mats = "Assets/CatQuarium/Content/Shop/Cleaning/Materials/";
        string gp = mats + "DustbinGreen.mat";
        var green = AssetDatabase.LoadAssetAtPath<Material>(gp);
        if (green == null)
        {
            green = new Material(AssetDatabase.LoadAssetAtPath<Material>(mats + "MopHandle.mat")) { name = "DustbinGreen" };
            var c = new Color(0.16f, 0.45f, 0.24f);
            if (green.HasProperty("_BaseColor")) green.SetColor("_BaseColor", c);
            if (green.HasProperty("_Color")) green.SetColor("_Color", c);
            AssetDatabase.CreateAsset(green, gp);
        }
        var bin = new GameObject("DustBin");
        Undo.RegisterCreatedObjectUndo(bin, "Dustbin");
        bin.transform.SetParent(shop, false);
        bin.transform.localPosition = new Vector3(-0.7f, 0f, -8.1f);
        bin.AddComponent<DustBin>();
        var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "Body"; body.transform.SetParent(bin.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.5f, 0f); body.transform.localScale = new Vector3(0.7f, 0.5f, 0.7f);
        body.GetComponent<Renderer>().sharedMaterial = green;
        var lid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        lid.name = "Lid"; lid.transform.SetParent(bin.transform, false);
        lid.transform.localPosition = new Vector3(0f, 1.02f, 0f); lid.transform.localScale = new Vector3(0.78f, 0.03f, 0.78f);
        lid.GetComponent<Renderer>().sharedMaterial = green;
        Object.DestroyImmediate(lid.GetComponent<Collider>());
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        return "door ok bin at " + bin.transform.position;
    }

    static void Set(Transform t, float x, float y, float z, float w, float h)
    {
        t.localPosition = new Vector3(x, y, z);
        t.localScale = new Vector3(w, h, t.localScale.z);
    }
}

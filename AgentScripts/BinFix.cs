using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using CatQuarium.Shop.Stock;
public static class BinFix
{
    public static string Run()
    {
        var log = "";
        var old = Object.FindAnyObjectByType<CrateBin>();
        var dust = Object.FindAnyObjectByType<CatQuarium.Shop.Cleaning.DustBin>();
        if (dust.GetComponent<CrateBin>() == null) dust.gameObject.AddComponent<CrateBin>();
        if (old != null && old.gameObject != dust.gameObject) { log += "removed " + old.name + " "; Object.DestroyImmediate(old.gameObject); }
        foreach (var c in dust.GetComponentsInChildren<Collider>()) log += "dustbin col " + c.GetType().Name + " " + c.bounds.size + " layer " + c.gameObject.layer + "; ";
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        return log;
    }
}

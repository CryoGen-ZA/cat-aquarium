using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Reflection;
public static class SceneIdFix
{
    public static string Run()
    {
        var sd = Object.FindAnyObjectByType<CatQuarium.Shop.Stock.StockDelivery>();
        var no = sd.GetComponent<FishNet.Object.NetworkObject>();
        var m = typeof(FishNet.Object.NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        m?.Invoke(no, null);
        EditorUtility.SetDirty(no);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        var so = new SerializedObject(no);
        var p = so.FindProperty("SceneId");
        return "method " + (m != null) + " SceneId " + (p != null ? p.longValue.ToString() : "n/a");
    }
}

using UnityEngine;
using UnityEditor;
using FishNet.Object;
using System.Reflection;
public static class SceneIdCheck
{
    public static string Run()
    {
        var l = Object.FindAnyObjectByType<CatQuarium.Environment.Npc.FishRequestLedger>();
        var no = l.GetComponent<NetworkObject>();
        string before = new SerializedObject(no).FindProperty("SceneId").longValue.ToString();
        foreach (var m in typeof(NetworkObject).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)) if (m.Name.Contains("Validate") || m.Name.Contains("SceneId")) before += " [" + m.Name + "]";
        typeof(NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(no, null);
        EditorUtility.SetDirty(no);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(l.gameObject.scene);
        return before + " -> " + new SerializedObject(no).FindProperty("SceneId").longValue;
    }
}

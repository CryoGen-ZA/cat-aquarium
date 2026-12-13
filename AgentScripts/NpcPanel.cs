using UnityEngine;
using UnityEditor;
using CatQuarium.Environment.Npc;
public static class NpcPanelSetup
{
    public static string Run()
    {
        string pp = "Assets/CatQuarium/Content/Player/Prefabs/Player.prefab";
        var player = PrefabUtility.LoadPrefabContents(pp);
        var req = player.GetComponentInChildren<RequestPanel>(true);
        var panel = req.GetComponent<ShopNpcPanel>();
        if (panel == null) panel = req.gameObject.AddComponent<ShopNpcPanel>();
        var src = new SerializedObject(req); var dst = new SerializedObject(panel);
        foreach (var n in new[] { "player", "document", "interactor" }) dst.FindProperty(n).objectReferenceValue = src.FindProperty(n).objectReferenceValue;
        dst.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(player, pp); PrefabUtility.UnloadPrefabContents(player);
        return "ok";
    }
}

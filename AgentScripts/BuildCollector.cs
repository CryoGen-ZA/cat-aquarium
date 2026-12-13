using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Reflection;
using FishNet.Object;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Environment.Npc;
using CatQuarium.Shop.Building;
using CatQuarium.Shop.Customers;

public static class BuildCollector
{
    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        string cfgPath = "Assets/CatQuarium/Content/Environment/Npc/Config/FishRequest.asset";
        var cfg = AssetDatabase.LoadAssetAtPath<FishRequestSO>(cfgPath);
        if (cfg == null) { cfg = ScriptableObject.CreateInstance<FishRequestSO>(); AssetDatabase.CreateAsset(cfg, cfgPath); }

        var fishing = AssetDatabase.LoadAssetAtPath<FishingSO>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:FishingSO")[0]));
        var catalog = AssetDatabase.LoadAssetAtPath<BuildCatalogSO>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:BuildCatalogSO")[0]));

        // Player HUD: the conversation screen.
        string pp = "Assets/CatQuarium/Content/Player/Prefabs/Player.prefab";
        var player = PrefabUtility.LoadPrefabContents(pp);
        var hand = player.GetComponentInChildren<HandOverPanel>(true);
        var panel = hand.GetComponent<RequestPanel>();
        if (panel == null) panel = hand.gameObject.AddComponent<RequestPanel>();
        var src = new SerializedObject(hand); var dst = new SerializedObject(panel);
        foreach (var n in new[] { "player", "document", "interactor", "bucket" })
        {
            var s = src.FindProperty(n); var d = dst.FindProperty(n);
            if (s == null || d == null) { log.AppendLine("missing field " + n + " src " + (s != null) + " dst " + (d != null)); continue; }
            d.objectReferenceValue = s.objectReferenceValue;
        }
        dst.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(player, pp); PrefabUtility.UnloadPrefabContents(player);

        // Scene: the collector.
        if (Object.FindAnyObjectByType<RequestNpc>() != null) return log + "already placed";
        var townNpc = Object.FindAnyObjectByType<CatQuarium.Environment.Npc.TownNpc>();
        var go = new GameObject("FishCollector");
        Undo.RegisterCreatedObjectUndo(go, "Fish collector");
        go.transform.position = new Vector3(493.5f, 22f, 242.5f);
        go.transform.rotation = Quaternion.identity;
        go.AddComponent<NetworkObject>();
        var npc = go.AddComponent<RequestNpc>();
        var cap = go.AddComponent<CapsuleCollider>(); cap.center = new Vector3(0, 0.8f, 0); cap.radius = 0.35f; cap.height = 1.7f;

        var body = Object.Instantiate(townNpc.transform.Find("Body").gameObject, go.transform);
        body.name = "Body"; body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity;
        foreach (var c in body.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        string matPath = "Assets/CatQuarium/Content/Environment/Npc/Materials/CollectorFur.mat";
        var fur = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (fur == null)
        {
            var template = body.transform.Find("Torso").GetComponent<Renderer>().sharedMaterial;
            fur = new Material(template) { name = "CollectorFur" };
            var col = new Color(0.86f, 0.62f, 0.2f);
            if (fur.HasProperty("_BaseColor")) fur.SetColor("_BaseColor", col);
            if (fur.HasProperty("_Color")) fur.SetColor("_Color", col);
            AssetDatabase.CreateAsset(fur, matPath);
        }
        foreach (var r in body.GetComponentsInChildren<Renderer>())
            if (r.sharedMaterial.name == "NpcFur") r.sharedMaterial = fur;
        // A tall hat, so the collector can be told from the townsfolk.
        var hat = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        hat.name = "Hat"; hat.transform.SetParent(body.transform, false);
        hat.transform.localPosition = new Vector3(0, 1.62f, 0); hat.transform.localScale = new Vector3(0.36f, 0.16f, 0.36f);
        Object.DestroyImmediate(hat.GetComponent<Collider>());
        hat.GetComponent<Renderer>().sharedMaterial = fur;

        var so = new SerializedObject(npc);
        so.FindProperty("config").objectReferenceValue = cfg;
        so.FindProperty("fishing").objectReferenceValue = fishing;
        so.FindProperty("catalog").objectReferenceValue = catalog;
        so.ApplyModifiedPropertiesWithoutUndo();

        var no = go.GetComponent<NetworkObject>();
        typeof(NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(no, null);
        EditorUtility.SetDirty(no);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        log.AppendLine("placed at " + go.transform.position + " sceneId " + new SerializedObject(no).FindProperty("SceneId").longValue);
        return log.ToString();
    }
}

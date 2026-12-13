using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Reflection;
using FishNet.Object;
using FishNet.Component.Transforming;
using CatQuarium.Environment.Npc;
using CatQuarium.Shop.Building;
using CatQuarium.Shop.Customers;

public static class BuildVisitor
{
    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var customerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CatQuarium/Content/Shop/Customers/Prefabs/Customer.prefab");
        var catalog = AssetDatabase.LoadAssetAtPath<BuildCatalogSO>("Assets/CatQuarium/Content/Shop/Building/Config/BuildCatalog.asset");
        var cfg = AssetDatabase.LoadAssetAtPath<FishRequestSO>("Assets/CatQuarium/Content/Environment/Npc/Config/FishRequest.asset");
        var fishing = AssetDatabase.LoadAssetAtPath<CatQuarium.Aquatics.Fishing.FishingSO>("Assets/CatQuarium/Content/Aquatics/Fishing/Config/Fishing.asset");
        var fur = AssetDatabase.LoadAssetAtPath<Material>("Assets/CatQuarium/Content/Environment/Npc/Materials/CollectorFur.mat");

        string path = "Assets/CatQuarium/Content/Environment/Npc/Prefabs/CollectorVisitor.prefab";
        if (!AssetDatabase.IsValidFolder("Assets/CatQuarium/Content/Environment/Npc/Prefabs"))
            AssetDatabase.CreateFolder("Assets/CatQuarium/Content/Environment/Npc", "Prefabs");

        var go = new GameObject("CollectorVisitor");
        go.AddComponent<NetworkObject>();
        var agent = go.AddComponent<NavMeshAgent>();
        var src = customerPrefab.GetComponent<NavMeshAgent>();
        agent.radius = src.radius; agent.height = src.height; agent.speed = 1.8f; agent.angularSpeed = src.angularSpeed;
        agent.acceleration = src.acceleration; agent.stoppingDistance = 0.1f; agent.enabled = false;
        var nt = go.AddComponent<NetworkTransform>();
        var from = new SerializedObject(customerPrefab.GetComponent<NetworkTransform>());
        var to = new SerializedObject(nt);
        var it = from.GetIterator(); it.Next(true);
        while (it.NextVisible(false))
        {
            if (it.propertyPath == "m_Script") continue;
            to.CopyFromSerializedProperty(it);
        }
        to.ApplyModifiedPropertiesWithoutUndo();
        var cap = go.AddComponent<CapsuleCollider>(); cap.center = new Vector3(0, 0.8f, 0); cap.radius = 0.35f; cap.height = 1.7f;
        var visitor = go.AddComponent<CollectorVisitor>();
        var body = Object.Instantiate(customerPrefab.transform.Find("Body").gameObject, go.transform);
        body.name = "Body"; body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity;
        foreach (var c in body.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        foreach (var r in body.GetComponentsInChildren<Renderer>()) r.sharedMaterial = fur;
        var hat = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        hat.name = "Hat"; hat.transform.SetParent(body.transform, false);
        hat.transform.localPosition = new Vector3(0, 1.62f, 0); hat.transform.localScale = new Vector3(0.36f, 0.16f, 0.36f);
        Object.DestroyImmediate(hat.GetComponent<Collider>());
        hat.GetComponent<Renderer>().sharedMaterial = fur;
        var vso = new SerializedObject(visitor);
        vso.FindProperty("agent").objectReferenceValue = agent;
        vso.FindProperty("catalog").objectReferenceValue = catalog;
        vso.ApplyModifiedPropertiesWithoutUndo();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);

        // Scene: remove the standing collector, add the ledger and spawner.
        var old = Object.FindAnyObjectByType<FishRequestLedger>();
        if (old != null) { log.AppendLine("removed " + old.name); Object.DestroyImmediate(old.gameObject); }
        var host = new GameObject("FishRequests");
        host.transform.position = new Vector3(493.5f, 22f, 242.5f);
        var no = host.AddComponent<NetworkObject>();
        var ledger = host.AddComponent<FishRequestLedger>();
        var spawner = host.AddComponent<CollectorSpawner>();
        var lso = new SerializedObject(ledger);
        lso.FindProperty("config").objectReferenceValue = cfg;
        lso.FindProperty("fishing").objectReferenceValue = fishing;
        lso.ApplyModifiedPropertiesWithoutUndo();
        var sso = new SerializedObject(spawner);
        sso.FindProperty("ledger").objectReferenceValue = ledger;
        sso.FindProperty("customers").objectReferenceValue = Object.FindAnyObjectByType<CustomerSpawner>();
        sso.FindProperty("prefab").objectReferenceValue = prefab.GetComponent<NetworkObject>();
        sso.ApplyModifiedPropertiesWithoutUndo();
        typeof(NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(no, null);
        EditorUtility.SetDirty(no);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        log.AppendLine("sceneId " + new SerializedObject(no).FindProperty("SceneId").longValue);
        return log.ToString();
    }
}

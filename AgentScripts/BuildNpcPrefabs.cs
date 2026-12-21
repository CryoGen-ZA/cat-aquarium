using System.Linq;
using System.Text;
using CatQuarium.Environment.Npc;
using CatQuarium.Shop.Building;
using FishNet.Component.Transforming;
using FishNet.Object;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.AI;

/// Builds the NPC prefabs from the townsfolk and shopkeepers, then makes those cats instances of them.
public static class BuildNpcPrefabs
{
    const string Dir = "Assets/CatQuarium/Content/Environment/Npc/Prefabs/";
    const string Buildings = "Assets/CatQuarium/Content/Environment/World/Buildings/PFB_";
    static readonly string[] Shops = { "Books", "Cafe", "Florist", "Hardware", "Pawn Shop", "Toys" };

    public static string Prefabs()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "Npc.prefab") != null) return "already built";

        var town = Object.FindObjectsByType<TownNpc>().First();
        var keeper = AssetDatabase.LoadAssetAtPath<GameObject>(Buildings + "Cafe.prefab").GetComponentInChildren<TalkingNpc>();
        var catalog = AssetDatabase.LoadAssetAtPath<BuildCatalogSO>("Assets/CatQuarium/Content/Shop/Building/Config/BuildCatalog.asset");

        // The base: only the cat.
        var go = new GameObject("Npc");
        var body = Object.Instantiate(town.transform.Find("Body").gameObject, go.transform);
        body.name = "Body";
        var npc = PrefabUtility.SaveAsPrefabAsset(go, Dir + "Npc.prefab");
        Object.DestroyImmediate(go);

        go = (GameObject)PrefabUtility.InstantiatePrefab(npc);
        go.name = "StandingNpc";
        Copy(keeper.GetComponent<CapsuleCollider>(), go);
        go.AddComponent<TalkingNpc>();
        Light(go.transform);
        PrefabUtility.SaveAsPrefabAsset(go, Dir + "StandingNpc.prefab");
        Object.DestroyImmediate(go);

        go = (GameObject)PrefabUtility.InstantiatePrefab(npc);
        go.name = "WanderingNpc";
        foreach (var c in town.GetComponents<Component>())
            if (!(c is Transform)) Copy(c, go);
        var so = new SerializedObject(go.GetComponent<TownNpc>());
        so.FindProperty("agent").objectReferenceValue = go.GetComponent<NavMeshAgent>();
        so.FindProperty("wanderCentre").objectReferenceValue = null;
        so.FindProperty("_addedNetworkObject").objectReferenceValue = go.GetComponent<NetworkObject>();
        so.ApplyModifiedPropertiesWithoutUndo();
        var wandering = PrefabUtility.SaveAsPrefabAsset(go, Dir + "WanderingNpc.prefab");
        Object.DestroyImmediate(go);

        go = (GameObject)PrefabUtility.InstantiatePrefab(wandering);
        go.name = "NamedWanderingNpc";
        var cap = Copy(keeper.GetComponent<CapsuleCollider>(), go) as CapsuleCollider;
        cap.isTrigger = true;
        so = new SerializedObject(go.GetComponent<TownNpc>());
        so.FindProperty("talker").objectReferenceValue = go.AddComponent<TalkingNpc>();
        so.FindProperty("catalog").objectReferenceValue = catalog;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(go, Dir + "NamedWanderingNpc.prefab");
        Object.DestroyImmediate(go);
        AssetDatabase.SaveAssets();
        return "built";
    }

    public static string Convert()
    {
        var log = new StringBuilder();
        var settings = new ConvertToPrefabInstanceSettings
        {
            objectMatchMode = ObjectMatchMode.ByHierarchy,
            componentsNotMatchedBecomesOverride = true,
            gameObjectsNotMatchedBecomesOverride = true,
            recordPropertyOverridesOfMatches = true,
        };
        using (var edit = new PrefabUtility.EditPrefabContentsScope(Dir + "StandingNpc.prefab"))
        {
            Light(edit.prefabContentsRoot.transform);
        }
        var standing = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "StandingNpc.prefab");
        foreach (string shop in Shops)
        {
            var root = PrefabUtility.LoadPrefabContents(Buildings + shop + ".prefab");
            var keeper = root.GetComponentInChildren<TalkingNpc>().gameObject;
            if (!PrefabUtility.IsPartOfPrefabInstance(keeper))
            {
                Light(keeper.transform);
                PrefabUtility.ConvertToPrefabInstance(keeper, standing, settings, InteractionMode.AutomatedAction);
                Restore(keeper);
                PrefabUtility.SaveAsPrefabAsset(root, Buildings + shop + ".prefab");
                log.AppendLine(shop + ": " + keeper.name);
            }
            PrefabUtility.UnloadPrefabContents(root);
        }

        // What the scene had set on the bodies is now in the prefab.
        var buildings = Object.FindObjectsByType<TalkingNpc>().Select(t => PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject)).ToArray();
        PrefabUtility.RemoveUnusedOverrides(buildings, InteractionMode.AutomatedAction);

        var wandering = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "WanderingNpc.prefab");
        int moved = 0;
        foreach (var cat in Object.FindObjectsByType<TownNpc>())
        {
            if (PrefabUtility.IsPartOfPrefabInstance(cat.gameObject)) continue;
            PrefabUtility.ConvertToPrefabInstance(cat.gameObject, wandering, settings, InteractionMode.AutomatedAction);
            cat.name = "TownNpc";
            moved++;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        return log + "townsfolk: " + moved;
    }

    /// Converting renames the cat, and mixes up its ears, as both have the same name.
    public static string RestoreKeepers()
    {
        foreach (string shop in Shops)
        {
            using var edit = new PrefabUtility.EditPrefabContentsScope(Buildings + shop + ".prefab");
            Restore(edit.prefabContentsRoot.GetComponentInChildren<TalkingNpc>().gameObject);
        }
        foreach (var cat in Object.FindObjectsByType<TownNpc>())
        {
            cat.name = "TownNpc";
            PrefabUtility.RecordPrefabInstancePropertyModifications(cat.gameObject);
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        return "restored";
    }

    static void Restore(GameObject keeper)
    {
        keeper.name = keeper.GetComponent<TalkingNpc>().Config.Character.DisplayName;
        PrefabUtility.RecordPrefabInstancePropertyModifications(keeper);
        var fur = keeper.transform.Find("Body/Torso").GetComponent<Renderer>().sharedMaterial;
        foreach (var r in keeper.GetComponentsInChildren<Renderer>())
        {
            if (r.sharedMaterial.name != "NpcFur") continue;
            r.sharedMaterial = fur;
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
    }

    // Standing still, they cast baked light and are lit by probes, as LightingSetup does for the shops around them.
    static void Light(Transform npc)
    {
        foreach (string part in new[] { "Torso", "Head" })
        {
            var renderer = npc.Find("Body/" + part).GetComponent<MeshRenderer>();
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.ContributeGI);
            renderer.receiveGI = ReceiveGI.LightProbes;
        }
    }

    static Component Copy(Component source, GameObject target)
    {
        ComponentUtility.CopyComponent(source);
        var made = target.GetComponent(source.GetType());
        if (made == null) made = target.AddComponent(source.GetType());
        ComponentUtility.PasteComponentValues(made);
        return made;
    }
}

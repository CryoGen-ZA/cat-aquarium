using UnityEngine;
using UnityEditor;
using CatQuarium.Aquatics.Tanks;

// Lets the feeding bottle's flakes float and live long enough to be seen doing it.
public static class FlakeFloatWire
{
    public static string Run()
    {
        const string path = "Assets/CatQuarium/Content/Aquatics/Tanks/Prefabs/FeedingBottle.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        var system = root.GetComponentInChildren<ParticleSystem>(true);
        if (!system.TryGetComponent(out FlakeFloat _)) system.gameObject.AddComponent<FlakeFloat>();

        var main = system.main;
        main.startLifetime = 5f;
        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 1f, 0f, 0f), new Keyframe(0.85f, 1f, 0f, 0f), new Keyframe(1f, 0f)));

        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return "ok";
    }
}

using UnityEngine;
using UnityEditor;
using CatQuarium.Aquatics.Fishing;
public static class BuildLoach
{
    public static string Run()
    {
        string path = "Assets/CatQuarium/Content/Aquatics/Fishing/Config/Fish/MoonlitLoach.asset";
        var fish = AssetDatabase.LoadAssetAtPath<FishSO>(path);
        if (fish == null) { fish = ScriptableObject.CreateInstance<FishSO>(); AssetDatabase.CreateAsset(fish, path); }
        var guppy = AssetDatabase.LoadAssetAtPath<FishSO>("Assets/CatQuarium/Content/Aquatics/Fishing/Config/Fish/Guppy.asset");
        var so = new SerializedObject(fish);
        so.FindProperty("displayName").stringValue = "Moonlit Loach";
        so.FindProperty("water").enumValueIndex = new SerializedObject(guppy).FindProperty("water").enumValueIndex;
        so.FindProperty("rarity").enumValueIndex = (int)FishRarity.Rare;
        so.FindProperty("maxRodLevel").intValue = 0;
        so.FindProperty("rarityWeight").floatValue = 0.5f;
        so.FindProperty("strength").floatValue = 1.2f;
        so.FindProperty("defaultPrice").intValue = 2000;
        so.FindProperty("tankSpace").intValue = 2;
        so.FindProperty("size").floatValue = 0.8f;
        so.FindProperty("colour").colorValue = new Color(0.55f, 0.7f, 0.95f);
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(fish);
        var cfg = AssetDatabase.LoadAssetAtPath<FishingSO>("Assets/CatQuarium/Content/Aquatics/Fishing/Config/Fishing.asset");
        var c = new SerializedObject(cfg);
        var list = c.FindProperty("fish");
        for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == fish) return "already listed";
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = fish;
        c.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        return "added, water " + fish.Water + " count " + cfg.Fish.Count;
    }
}

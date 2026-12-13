using UnityEngine;
using UnityEditor;
using System.Text;
using CatQuarium.Aquatics.Fishing;
public static class FishList
{
    public static string Run()
    {
        var sb = new StringBuilder();
        foreach (var g in AssetDatabase.FindAssets("t:FishSO"))
        {
            var f = AssetDatabase.LoadAssetAtPath<FishSO>(AssetDatabase.GUIDToAssetPath(g));
            sb.AppendLine(f.name + " | " + f.DisplayName + " | " + f.Water + " | " + f.Rarity + " | weight " + f.RarityWeight + " | price " + f.DefaultPrice + " | space " + f.TankSpace + " | model " + f.HasModel);
        }
        return sb.ToString();
    }
}

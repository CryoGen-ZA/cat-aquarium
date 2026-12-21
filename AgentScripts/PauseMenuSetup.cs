using System.Linq;
using CatQuarium.Player.Menu;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

// Adds the pause menu to the player prefab's HUD, beside the player menu, with the same player and document and the
// Pause action. Safe to run again.
public static class PauseMenuSetup
{
    private const string PrefabPath = "Assets/CatQuarium/Content/Player/Prefabs/Player.prefab";
    private const string ActionsPath = "Assets/InputSystem_Actions.inputactions";

    public static string Run()
    {
        InputActionReference pause = AssetDatabase.LoadAllAssetsAtPath(ActionsPath).OfType<InputActionReference>()
            .FirstOrDefault(r => r.action != null && r.action.name == "Pause" && r.action.actionMap.name == "Player");
        if (pause == null) return "No reference to Player/Pause in the input actions.";

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            PlayerMenuPanel menu = root.GetComponentInChildren<PlayerMenuPanel>(true);
            if (menu == null) return "The player prefab has no PlayerMenuPanel.";

            GameObject hud = menu.gameObject;
            PauseMenu pauseMenu = hud.GetComponent<PauseMenu>() ?? hud.AddComponent<PauseMenu>();
            SerializedObject from = new SerializedObject(menu);
            SerializedObject to = new SerializedObject(pauseMenu);
            to.FindProperty("player").objectReferenceValue = from.FindProperty("player").objectReferenceValue;
            to.FindProperty("document").objectReferenceValue = from.FindProperty("document").objectReferenceValue;
            to.FindProperty("pause").objectReferenceValue = pause;
            to.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            return $"PauseMenu on {hud.name}: player={to.FindProperty("player").objectReferenceValue}, "
                + $"document={to.FindProperty("document").objectReferenceValue}, pause={pause.name}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

using System.Text;
using FishNet.Managing;
using FishNet.Managing.Transporting;
using FishNet.Transporting.FishyEOSPlugin;
using FishNet.Transporting.Multipass;
using FishNet.Transporting.Tugboat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Puts a Multipass holding the existing Tugboat and a new FishyEOS on the scene's NetworkManager, and makes it the
// transport FishNet uses. Safe to run again.
public static class CoopTransports
{
    public static string Run()
    {
        StringBuilder log = new StringBuilder();
        NetworkManager network = Object.FindAnyObjectByType<NetworkManager>();
        if (network == null) return "No NetworkManager in the open scene.";

        GameObject host = network.gameObject;
        Tugboat tugboat = host.GetComponent<Tugboat>();
        if (tugboat == null) return "The NetworkManager has no Tugboat.";

        FishyEOS eos = host.GetComponent<FishyEOS>() ?? Undo.AddComponent<FishyEOS>(host);
        Multipass multipass = host.GetComponent<Multipass>() ?? Undo.AddComponent<Multipass>(host);

        SerializedObject passes = new SerializedObject(multipass);
        SerializedProperty list = passes.FindProperty("_transports");
        list.arraySize = 2;
        list.GetArrayElementAtIndex(0).objectReferenceValue = tugboat;
        list.GetArrayElementAtIndex(1).objectReferenceValue = eos;
        passes.ApplyModifiedProperties();

        TransportManager manager = host.GetComponent<TransportManager>();
        SerializedObject transports = new SerializedObject(manager);
        transports.FindProperty("Transport").objectReferenceValue = multipass;
        transports.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(host.scene);
        bool saved = EditorSceneManager.SaveScene(host.scene);
        log.Append($"Multipass on {host.name}: [{tugboat.GetType().Name}, {eos.GetType().Name}], ");
        log.Append($"TransportManager.Transport = {manager.Transport.GetType().Name}, saved={saved}");
        return log.ToString();
    }
}

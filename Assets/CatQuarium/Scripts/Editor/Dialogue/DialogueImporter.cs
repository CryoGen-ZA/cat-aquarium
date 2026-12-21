using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using CatQuarium.Core.Dialogue;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace CatQuarium.Editor.Dialogue
{
    /// Builds a dialogue graph file into the <see cref="DialogueSO"/> the game reads, as the file's main asset.
    [ScriptedImporter(1, DialogueGraph.Extension)]
    public class DialogueImporter : ScriptedImporter
    {
        private static readonly Regex Guid = new Regex("guid: ([0-9a-f]{32})");

        // Called by Unity before importing. Speakers must be imported first, or a fresh checkout would find none.
        private static string[] GatherDependenciesFromSourceFile(string path)
        {
            HashSet<string> speakers = new HashSet<string>();
            foreach (Match match in Guid.Matches(File.ReadAllText(path)))
            {
                string asset = AssetDatabase.GUIDToAssetPath(match.Groups[1].Value);
                if (asset.EndsWith(".asset"))
                {
                    speakers.Add(asset);
                }
            }

            string[] paths = new string[speakers.Count];
            speakers.CopyTo(paths);
            return paths;
        }

        public override void OnImportAsset(AssetImportContext context)
        {
            DialogueGraph graph = GraphDatabase.LoadGraphForImporter<DialogueGraph>(context.assetPath);
            if (graph == null)
            {
                context.LogImportError($"{context.assetPath}: could not read the dialogue graph.");
                return;
            }

            DialogueCompiler compiler = new DialogueCompiler(graph);
            foreach (DialogueProblem problem in compiler.Problems)
            {
                // A file that was only just created has nothing in it to be wrong yet.
                if (problem.IsError && graph.NodeCount > 0)
                {
                    context.LogImportError($"{context.assetPath}: {problem.Message}");
                }
            }

            // An unfinished dialogue still imports, empty, so that what refers to it stays connected.
            DialogueSO dialogue = compiler.HasErrors ? DialogueSO.Create(DialogueSO.End) : compiler.Build();
            context.AddObjectToAsset("dialogue", dialogue);
            context.SetMainObject(dialogue);
        }
    }
}

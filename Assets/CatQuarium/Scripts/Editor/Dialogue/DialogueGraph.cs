using System;
using Unity.GraphToolkit.Editor;
using UnityEditor;

namespace CatQuarium.Editor.Dialogue
{
    /// The graph a dialogue is written in. Saving one builds the <see cref="Core.Dialogue.DialogueSO"/> the game reads.
    [Serializable]
    [Graph(Extension)]
    public class DialogueGraph : Graph
    {
        public const string Extension = "dialogue";

        [MenuItem("Assets/Create/Cat-Quarium/Dialogue")]
        private static void Create()
        {
            GraphDatabase.PromptInProjectBrowserToCreateNewAsset<DialogueGraph>("New Dialogue");
        }

        public override void OnGraphChanged(GraphLogger graphLogger)
        {
            foreach (DialogueProblem problem in new DialogueCompiler(this).Problems)
            {
                if (problem.IsError)
                {
                    graphLogger.LogError(problem.Message, problem.Node);
                }
                else
                {
                    graphLogger.LogWarning(problem.Message, problem.Node);
                }
            }
        }
    }
}

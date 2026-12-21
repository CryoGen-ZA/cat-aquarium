using CatQuarium.Core.Dialogue;
using UnityEngine;

namespace CatQuarium.Environment.Npc
{
    /// Who a talking NPC is and what they say.
    [CreateAssetMenu(menuName = "Cat-Quarium/Talking NPC", fileName = "TalkingNpc")]
    public class TalkingNpcSO : ScriptableObject
    {
        [SerializeField] private DialogueCharacterSO character;
        [Tooltip("The conversation held each time a player talks to them.")]
        [SerializeField] private DialogueSO dialogue;

        public DialogueCharacterSO Character => character;
        public DialogueSO Dialogue => dialogue;

        private void OnValidate()
        {
            if (character == null || dialogue == null)
            {
                Debug.LogError($"{name}: a talking NPC needs its character and a dialogue.", this);
            }
        }
    }
}

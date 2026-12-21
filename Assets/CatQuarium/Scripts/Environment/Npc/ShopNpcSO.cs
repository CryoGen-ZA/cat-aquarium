using CatQuarium.Core.Dialogue;
using UnityEngine;

namespace CatQuarium.Environment.Npc
{
    /// Who stands in a town shop and what they say.
    [CreateAssetMenu(menuName = "Cat-Quarium/Shop NPC", fileName = "ShopNpc")]
    public class ShopNpcSO : ScriptableObject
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
                Debug.LogError($"{name}: a shop NPC needs its character and a dialogue.", this);
            }
        }
    }
}

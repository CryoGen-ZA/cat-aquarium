using UnityEngine;

namespace CatQuarium.Environment.Npc
{
    /// Who stands in a town shop and what they say.
    [CreateAssetMenu(menuName = "Cat-Quarium/Shop NPC", fileName = "ShopNpc")]
    public class ShopNpcSO : ScriptableObject
    {
        [SerializeField] private string npcName = "Shopkeeper";
        [Tooltip("What they do, shown under their name.")]
        [SerializeField] private string role = "Shopkeeper";
        [Tooltip("What they say in turn each time you talk to them.")]
        [SerializeField, TextArea] private string[] lines = { "Welcome!" };

        public string NpcName => npcName;
        public string Role => role;
        public string[] Lines => lines;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(npcName) || lines == null || lines.Length == 0)
            {
                Debug.LogError($"{name}: a shop NPC needs a name and at least one line.", this);
            }
        }
    }
}

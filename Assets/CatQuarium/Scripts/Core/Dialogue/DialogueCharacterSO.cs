using UnityEngine;

namespace CatQuarium.Core.Dialogue
{
    /// Someone who speaks in dialogues: their name, role and artwork.
    [CreateAssetMenu(menuName = "Cat-Quarium/Dialogue Character", fileName = "Character")]
    public class DialogueCharacterSO : ScriptableObject
    {
        [SerializeField] private string displayName = "Cat";
        [Tooltip("What they do, shown after their name. May be empty.")]
        [SerializeField] private string role;
        [Tooltip("Shown above the dialogue box. A cat icon stands in while this is empty.")]
        [SerializeField] private Sprite portrait;

        public string DisplayName => displayName;
        public string Role => role;
        public Sprite Portrait => portrait;

        /// The name and role as shown on the dialogue box.
        public string Title => string.IsNullOrWhiteSpace(role) ? displayName : $"{displayName}, {role}";

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                Debug.LogError($"{name}: a dialogue character needs a name.", this);
            }
        }
    }
}

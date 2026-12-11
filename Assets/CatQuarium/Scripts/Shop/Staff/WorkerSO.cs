using UnityEngine;

namespace CatQuarium.Shop.Staff
{
    /// Who answers a job listing, what they ask to be paid, and how they work. Times are in seconds.
    [CreateAssetMenu(menuName = "Cat-Quarium/Worker", fileName = "Worker")]
    public class WorkerSO : ScriptableObject
    {
        [Header("Applying")]
        [Tooltip("Shortest and longest wait for a reply to a job listing.")]
        [SerializeField] private Vector2 replySeconds = new Vector2(60f, 180f);
        [Tooltip("Least and most Fins a day an applicant asks for.")]
        [SerializeField] private Vector2Int wageFins = new Vector2Int(30, 60);
        [SerializeField] private string[] names =
        {
            "Biscuit", "Mochi", "Pickles", "Juniper", "Sardine", "Waffles", "Clementine", "Gizmo", "Nori", "Pudding",
            "Marmalade", "Tofu"
        };
        [SerializeField, TextArea] private string[] messages =
        {
            "I saw your listing! I'm good with a mop and I promise not to eat the fish.",
            "Looking for steady work. I like clean glass and quiet mornings.",
            "I used to scrub boats down at the docks. A fish shop sounds much drier.",
            "Hire me and you'll never step in a paw print again.",
            "I've kept a goldfish alive for three whole years. When can I start?",
            "I'm tidy, I'm punctual, and I only nap on my break."
        };

        [Header("Working")]
        [SerializeField] private float walkSpeed = 1.8f;
        [SerializeField] private float mopSeconds = 2f;
        [SerializeField] private float cleanTankSeconds = 6f;
        [Tooltip("A tank is cleaned once its dirt reaches this, from 0 to 1.")]
        [SerializeField, Range(0.05f, 1f)] private float cleanTankAtDirt = 0.35f;

        public Vector2 ReplySeconds => replySeconds;
        public Vector2Int WageFins => wageFins;
        public string[] Names => names;
        public string[] Messages => messages;
        public float WalkSpeed => walkSpeed;
        public float MopSeconds => mopSeconds;
        public float CleanTankSeconds => cleanTankSeconds;
        public float CleanTankAtDirt => cleanTankAtDirt;

        private void OnValidate()
        {
            if (replySeconds.x < 0f || replySeconds.y < replySeconds.x || wageFins.x < 0 || wageFins.y < wageFins.x)
            {
                Debug.LogError($"{name}: replies and wages cannot be negative or backwards.", this);
            }

            if (names == null || names.Length == 0 || messages == null || messages.Length == 0)
            {
                Debug.LogError($"{name}: applicants need at least one name and one message.", this);
            }

            if (walkSpeed <= 0f || mopSeconds <= 0f || cleanTankSeconds <= 0f)
            {
                Debug.LogError($"{name}: speed and working times must be positive.", this);
            }
        }
    }
}

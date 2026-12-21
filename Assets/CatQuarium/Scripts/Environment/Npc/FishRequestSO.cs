using CatQuarium.Core.Dialogue;
using UnityEngine;

namespace CatQuarium.Environment.Npc
{
    /// What a fish-collecting townsperson asks for, how long they give you and what they pay.
    [CreateAssetMenu(menuName = "Cat-Quarium/Fish Request", fileName = "FishRequest")]
    public class FishRequestSO : ScriptableObject
    {
        [SerializeField] private DialogueCharacterSO character;
        [Tooltip("Days given to find the fish, counting from the day it is asked for: 2 means by the end of the day after "
            + "tomorrow.")]
        [SerializeField, Min(1)] private int deadlineDays = 2;
        [Tooltip("What they pay, as a multiple of the fish's normal value (which already counts its quality).")]
        [SerializeField, Min(1f)] private float rewardMultiplier = 4f;
        [Tooltip("Whole days between one request ending and the next being asked.")]
        [SerializeField, Min(0)] private int cooldownDays = 1;

        [Header("Dialogues")]
        [Tooltip("Asking for a fish. Its Accept event takes the request on.")]
        [SerializeField] private DialogueSO offer;
        [Tooltip("The request is taken on and not due yet. Its HandOver event opens the fish list.")]
        [SerializeField] private DialogueSO waiting;
        [Tooltip("Back for the fish on the day it is due. Its HandOver event opens the fish list.")]
        [SerializeField] private DialogueSO due;
        [Tooltip("There is nothing they want.")]
        [SerializeField] private DialogueSO nothingNeeded;

        [Header("Visits")]
        [Tooltip("Chance, each check while the shop is open and no request is open, that the collector turns up.")]
        [SerializeField, Range(0f, 1f)] private float visitChance = 0.04f;
        [Tooltip("Seconds between checks for a visit.")]
        [SerializeField, Min(1f)] private float checkSeconds = 10f;
        [Tooltip("How long they wait in the shop to be talked to before leaving.")]
        [SerializeField, Min(10f)] private float visitSeconds = 120f;

        public float VisitChance => visitChance;
        public float CheckSeconds => checkSeconds;
        public float VisitSeconds => visitSeconds;
        public string NpcName => character.DisplayName;
        public DialogueSO Offer => offer;
        public DialogueSO Waiting => waiting;
        public DialogueSO Due => due;
        public DialogueSO NothingNeeded => nothingNeeded;
        public int DeadlineDays => deadlineDays;
        public float RewardMultiplier => rewardMultiplier;
        public int CooldownDays => cooldownDays;

        private void OnValidate()
        {
            if (character == null || offer == null || waiting == null || due == null || nothingNeeded == null)
            {
                Debug.LogError($"{name}: needs its character and all four dialogues.", this);
            }
        }
    }
}

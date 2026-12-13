using CatQuarium.Aquatics.Fishing;
using UnityEngine;

namespace CatQuarium.Environment.Npc
{
    /// What a fish-collecting townsperson asks for, how long they give you and what they pay.
    [CreateAssetMenu(menuName = "Cat-Quarium/Fish Request", fileName = "FishRequest")]
    public class FishRequestSO : ScriptableObject
    {
        [SerializeField] private string npcName = "Old Whiskers";
        [Tooltip("Days given to find the fish, counting from the day it is asked for: 2 means by the end of the day after "
            + "tomorrow.")]
        [SerializeField, Min(1)] private int deadlineDays = 2;
        [Tooltip("What they pay, as a multiple of the fish's normal value (which already counts its quality).")]
        [SerializeField, Min(1f)] private float rewardMultiplier = 4f;
        [Tooltip("Whole days between one request ending and the next being asked.")]
        [SerializeField, Min(0)] private int cooldownDays = 1;

        [Header("Visits")]
        [Tooltip("Chance, each check while the shop is open, that the collector turns up, when there is no request open.")]
        [SerializeField, Range(0f, 1f)] private float visitChance = 0.04f;
        [Tooltip("How many times likelier a visit is while a request is open, so that it can be handed in.")]
        [SerializeField, Min(1f)] private float requestVisitBoost = 3f;
        [Tooltip("Seconds between checks for a visit.")]
        [SerializeField, Min(1f)] private float checkSeconds = 10f;
        [Tooltip("How long they wait in the shop to be talked to before leaving.")]
        [SerializeField, Min(10f)] private float visitSeconds = 120f;

        public float VisitChance => visitChance;
        public float RequestVisitBoost => requestVisitBoost;
        public float CheckSeconds => checkSeconds;
        public float VisitSeconds => visitSeconds;
        public string NpcName => npcName;
        public int DeadlineDays => deadlineDays;
        public float RewardMultiplier => rewardMultiplier;
        public int CooldownDays => cooldownDays;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(npcName))
            {
                Debug.LogError($"{name}: needs a name.", this);
            }
        }
    }
}

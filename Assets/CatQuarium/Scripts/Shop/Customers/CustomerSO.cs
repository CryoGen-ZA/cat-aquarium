using UnityEngine;

namespace CatQuarium.Shop.Customers
{
    /// Who comes shopping, how often, and how much they will put up with. Times are in seconds.
    [CreateAssetMenu(menuName = "Cat-Quarium/Customers", fileName = "Customers")]
    public class CustomerSO : ScriptableObject
    {
        [Header("Arrivals")]
        [SerializeField] private int maxAtOnce = 3;
        [Tooltip("Shortest and longest wait between arrivals while the shop is open.")]
        [SerializeField] private Vector2 arrivalSeconds = new Vector2(10f, 25f);
        [SerializeField] private float walkSpeed = 1.8f;

        [Header("Shopping")]
        [SerializeField] private int fewestWants = 1;
        [SerializeField] private int mostWants = 4;
        [Tooltip("Time spent looking at something before taking it.")]
        [SerializeField] private float browseSeconds = 2f;
        [Tooltip("At this many times the default price nobody buys. At or below the default, everybody does.")]
        [SerializeField] private float refusalPriceFactor = 2f;

        [Header("Fish service")]
        [SerializeField, Range(0f, 1f)] private float recommendationChance = 0.35f;
        [Tooltip("Net radius as a fraction of screen height.")]
        [SerializeField, Range(0.02f, 0.12f)] private float netRadius = 0.065f;
        [SerializeField] private float bagSeconds = 2.2f;
        [SerializeField] private Vector2 perfectFill = new Vector2(0.55f, 0.8f);
        [SerializeField, Min(0)] private int tipFins = 1;

        [Header("Patience")]
        [SerializeField] private float fishPatience = 90f;
        [SerializeField] private float queuePatience = 120f;
        [SerializeField] private float tillPatience = 60f;
        [Tooltip("Patience lost when handed too little change.")]
        [SerializeField] private float shortChangeSeconds = 15f;

        [Header("Paying")]
        [Tooltip("How often they pay the exact total, from 0 to 1.")]
        [SerializeField, Range(0f, 1f)] private float exactCashChance = 0.2f;

        public int MaxAtOnce => maxAtOnce;
        public Vector2 ArrivalSeconds => arrivalSeconds;
        public float WalkSpeed => walkSpeed;
        public int FewestWants => fewestWants;
        public int MostWants => mostWants;
        public float BrowseSeconds => browseSeconds;
        public float RefusalPriceFactor => refusalPriceFactor;
        public float FishPatience => fishPatience;
        public float QueuePatience => queuePatience;
        public float TillPatience => tillPatience;
        public float ShortChangeSeconds => shortChangeSeconds;
        public float ExactCashChance => exactCashChance;

        internal float RecommendationChance => recommendationChance;
        internal float NetRadius => netRadius;
        internal float BagSeconds => bagSeconds;
        internal Vector2 PerfectFill => perfectFill;
        internal int TipFins => tipFins;

        internal bool IsPerfect(float fill)
        {
            return fill >= perfectFill.x && fill <= perfectFill.y;
        }

        private void OnValidate()
        {
            if (bagSeconds <= 0f || perfectFill.x <= 0f || perfectFill.y >= 1f || perfectFill.x >= perfectFill.y
                || tipFins < 0 || netRadius <= 0f)
            {
                Debug.LogError($"{name}: check net radius, bag time, fill band and tips.", this);
            }

            if (maxAtOnce < 0 || arrivalSeconds.x < 0f || arrivalSeconds.y < arrivalSeconds.x || walkSpeed <= 0f)
            {
                Debug.LogError($"{name}: arrivals cannot be negative or backwards, and speed must be positive.", this);
            }

            if (fewestWants < 1 || mostWants < fewestWants || refusalPriceFactor <= 1f)
            {
                Debug.LogError($"{name}: wants must run from 1 or more, and the refusal factor be above 1.", this);
            }

            if (fishPatience <= 0f || queuePatience <= 0f || tillPatience <= 0f)
            {
                Debug.LogError($"{name}: patience must be positive.", this);
            }
        }
    }
}

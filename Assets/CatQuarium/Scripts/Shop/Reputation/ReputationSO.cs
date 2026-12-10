using UnityEngine;

namespace CatQuarium.Shop.Reputation
{
    /// <summary>
    /// How the shop earns its reputation, what decorations add, and what both do to customers. Ratings and reputation
    /// run from 0 to 100; bonuses are percentages.
    /// </summary>
    [CreateAssetMenu(menuName = "Cat-Quarium/Reputation", fileName = "Reputation")]
    public class ReputationSO : ScriptableObject
    {
        [Header("Reputation")]
        [SerializeField, Range(0f, 100f)] private float start = 50f;
        [Tooltip("Share of the way reputation moves towards the rating of each visit.")]
        [SerializeField, Range(0.01f, 1f)] private float pull = 0.08f;

        [Header("Rating a visit")]
        [SerializeField, Range(0f, 100f)] private float servedInFull = 100f;
        [Tooltip("For someone who paid but got next to nothing of what they wanted.")]
        [SerializeField, Range(0f, 100f)] private float servedBarely = 50f;
        [Tooltip("Left with nothing: sold out, too dear or nothing to their taste.")]
        [SerializeField, Range(0f, 100f)] private float leftEmptyHanded = 30f;
        [SerializeField, Range(0f, 100f)] private float ranOutOfPatience;
        [SerializeField, Range(0f, 100f)] private float shortChangePenalty = 15f;

        [Header("State of the store (what is left of a rating)")]
        [SerializeField, Range(0f, 1f)] private float dirtyFloor = 0.7f;
        [SerializeField, Range(0f, 1f)] private float filthyFloor = 0.4f;
        [Tooltip("With every tank of fish for sale dirty.")]
        [SerializeField, Range(0f, 1f)] private float dirtyTanks = 0.7f;

        [Header("Effects, at reputation 0, 50 and 100")]
        [Tooltip("How often customers come, and how many can be in at once.")]
        [SerializeField] private Vector3 visitors = new Vector3(0.6f, 1f, 1.5f);
        [Tooltip("How many things each wants.")]
        [SerializeField] private Vector3 wants = new Vector3(0.75f, 1f, 1.25f);
        [Tooltip("How high a price they take in their stride.")]
        [SerializeField] private Vector3 prices = new Vector3(0.85f, 1f, 1.15f);
        [SerializeField, Min(1)] private int mostWants = 6;

        [Header("Decorations")]
        [Tooltip("What each further copy of the same decoration is worth, compared with the one before.")]
        [SerializeField, Range(0f, 1f)] private float repeatWorth = 0.5f;
        [Tooltip("The most that ordinary decorations add together.")]
        [SerializeField, Min(0f)] private float mostFromDecorations = 15f;

        [Header("Display tanks")]
        [SerializeField, Min(0f)] private float displayTank = 3f;
        [Tooltip("Added for a clean tank that is fully done up.")]
        [SerializeField, Min(0f)] private float displayTankDoneUp = 12f;
        [SerializeField, Min(1)] private int plantsWanted = 6;
        [SerializeField, Min(1)] private int hardscapeWanted = 3;
        [SerializeField, Min(1)] private int fishWanted = 6;
        [Tooltip("What each display tank after the best one is worth.")]
        [SerializeField, Range(0f, 1f)] private float furtherTankWorth = 0.5f;

        public float Start => start;
        public float Pull => pull;
        public float ServedInFull => servedInFull;
        public float ServedBarely => servedBarely;
        public float LeftEmptyHanded => leftEmptyHanded;
        public float RanOutOfPatience => ranOutOfPatience;
        public float ShortChangePenalty => shortChangePenalty;
        public float DirtyFloor => dirtyFloor;
        public float FilthyFloor => filthyFloor;
        public float DirtyTanks => dirtyTanks;
        public Vector3 Visitors => visitors;
        public Vector3 Wants => wants;
        public Vector3 Prices => prices;
        public int MostWants => mostWants;
        public float RepeatWorth => repeatWorth;
        public float MostFromDecorations => mostFromDecorations;
        public float DisplayTank => displayTank;
        public float DisplayTankDoneUp => displayTankDoneUp;
        public int PlantsWanted => plantsWanted;
        public int HardscapeWanted => hardscapeWanted;
        public int FishWanted => fishWanted;
        public float FurtherTankWorth => furtherTankWorth;
    }
}

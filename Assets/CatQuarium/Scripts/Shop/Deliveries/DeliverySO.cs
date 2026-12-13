using FishNet.Object;
using UnityEngine;

namespace CatQuarium.Shop.Deliveries
{
    /// Tuning for bicycle delivery jobs from the request board.
    [CreateAssetMenu(menuName = "Cat-Quarium/Deliveries", fileName = "Deliveries")]
    public class DeliverySO : ScriptableObject
    {
        [Tooltip("Seconds between the board posting a new job, while it has room.")]
        [SerializeField, Min(1f)] private float postSeconds = 45f;
        [Tooltip("Jobs a board holds at once.")]
        [SerializeField, Min(1)] private int boardCapacity = 4;
        [Tooltip("Pay in Fins for any job.")]
        [SerializeField, Min(0)] private int basePay = 6;
        [Tooltip("Extra Fins per metre between the board and the door.")]
        [SerializeField, Min(0f)] private float payPerMetre = 0.1f;
        [Tooltip("Seconds allowed however near the door is.")]
        [SerializeField, Min(1f)] private float minSeconds = 40f;
        [Tooltip("Extra seconds allowed per metre, which a bicycle covers easily.")]
        [SerializeField, Min(0f)] private float secondsPerMetre = 0.9f;
        [Tooltip("The tip for an instant delivery, as a share of the pay. It falls to nothing as the time runs out.")]
        [SerializeField, Min(0f)] private float maxTip = 1f;
        [Tooltip("How close, in metres, a bicycle must come to the door.")]
        [SerializeField, Min(0.5f)] private float doorRadius = 3f;

        [Tooltip("The crate prefab a parcel is made from.")]
        [SerializeField] private NetworkObject parcelPrefab;

        public NetworkObject ParcelPrefab => parcelPrefab;
        public float PostSeconds => postSeconds;
        public int BoardCapacity => boardCapacity;
        public int BasePay => basePay;
        public float PayPerMetre => payPerMetre;
        public float MinSeconds => minSeconds;
        public float SecondsPerMetre => secondsPerMetre;
        public float MaxTip => maxTip;
        public float DoorRadius => doorRadius;

        private void OnValidate()
        {
            if (parcelPrefab == null)
            {
                Debug.LogError($"{name}: needs the crate prefab parcels are made from.", this);
            }

            if (minSeconds <= 0f || boardCapacity <= 0 || postSeconds <= 0f)
            {
                Debug.LogError($"{name}: jobs need time to do and a board needs room for them.", this);
            }
        }
    }
}

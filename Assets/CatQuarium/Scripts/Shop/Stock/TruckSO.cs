using UnityEngine;

namespace CatQuarium.Shop.Stock
{
    /// How the delivery truck behaves: when it comes, how it drives and how much it carries.
    [CreateAssetMenu(menuName = "Cat-Quarium/Delivery Truck", fileName = "Truck")]
    public class TruckSO : ScriptableObject
    {
        [Tooltip("Seconds between the first order and the truck setting off. Orders made in the meantime go with it.")]
        [SerializeField, Min(0f)] private float dispatchSeconds = 15f;
        [Tooltip("Crates one truck carries. Orders beyond this wait for the next one. Needs that many spots on the truck.")]
        [SerializeField, Min(1)] private int capacity = 12;
        [Tooltip("Metres a second on the road.")]
        [SerializeField, Min(0.1f)] private float driveSpeed = 6f;
        [Tooltip("Metres a second reversing into the yard and pulling out again.")]
        [SerializeField, Min(0.1f)] private float creepSpeed = 2.5f;
        [SerializeField, Min(1f)] private float turnDegreesPerSecond = 60f;
        [Tooltip("Seconds between checks for whether it has been unloaded.")]
        [SerializeField, Min(0.1f)] private float checkSeconds = 0.5f;

        public float DispatchSeconds => dispatchSeconds;
        public int Capacity => capacity;
        public float DriveSpeed => driveSpeed;
        public float CreepSpeed => creepSpeed;
        public float TurnDegreesPerSecond => turnDegreesPerSecond;
        public float CheckSeconds => checkSeconds;
    }
}

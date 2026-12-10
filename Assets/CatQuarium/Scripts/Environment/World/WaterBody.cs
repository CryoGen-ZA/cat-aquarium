using UnityEngine;

namespace CatQuarium.Environment.World
{
    /// Marks a water surface collider on the Water layer with the kind of water it is.
    [RequireComponent(typeof(Collider))]
    public class WaterBody : MonoBehaviour
    {
        [SerializeField] private WaterType type = WaterType.Lake;

        public WaterType Type => type;

        private void OnValidate()
        {
            if (type != WaterType.Ocean && type != WaterType.River && type != WaterType.Lake)
            {
                Debug.LogError($"{name}: a water body needs exactly one water type.", this);
            }
        }
    }
}

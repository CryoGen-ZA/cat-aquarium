using UnityEngine;

namespace CatQuarium.Shop.Building
{
    /// <summary>
    /// Marks a surface collider that takes one thing, set down at its middle and turned to match it.
    /// Only callers of <see cref="ClearSpace"/> that ask for reserved spots may use it.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ReservedSpot : MonoBehaviour
    {
    }
}

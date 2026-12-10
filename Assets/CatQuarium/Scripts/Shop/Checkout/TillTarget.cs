using UnityEngine;

namespace CatQuarium.Shop.Checkout
{
    /// Something the cashier can click at a till. Needs a collider.
    public class TillTarget : MonoBehaviour
    {
        private const float HoverScale = 1.15f;

        [SerializeField] private TillTargetKind kind;
        [Tooltip("The denomination for a slot, in cents; which piece for cash and change.")]
        [SerializeField] private int value;
        [Tooltip("Grows while pointed at.")]
        [SerializeField] private Transform visual;

        public TillTargetKind Kind => kind;
        public int Value => value;

        public void Set(TillTargetKind targetKind, int targetValue, Transform shown)
        {
            kind = targetKind;
            value = targetValue;
            visual = shown;
        }

        public void Hover(bool on)
        {
            if (visual != null)
            {
                visual.localScale = Vector3.one * (on ? HoverScale : 1f);
            }
        }
    }
}

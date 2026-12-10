using CatQuarium.Shop.Economy;
using UnityEngine;

namespace CatQuarium.Shop.Checkout
{
    /// What each note and coin looks like.
    [CreateAssetMenu(menuName = "Cat-Quarium/Currency", fileName = "Currency")]
    public class CurrencySO : ScriptableObject
    {
        [Tooltip("In the order of Money.Denominations: 500 first, 0.05 last.")]
        [SerializeField] private GameObject[] pieces = new GameObject[0];

        public GameObject Piece(int face) => pieces[Money.IndexOf(face)];

        private void OnValidate()
        {
            if (pieces.Length != Money.Denominations.Count)
            {
                Debug.LogError($"{name}: needs a piece for each of the {Money.Denominations.Count} denominations.", this);
            }
        }
    }
}

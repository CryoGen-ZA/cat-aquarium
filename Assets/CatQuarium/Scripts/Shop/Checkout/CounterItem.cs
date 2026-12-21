using CatQuarium.Shop.Customers;
using CatQuarium.Player.Interaction;
using UnityEngine;

namespace CatQuarium.Shop.Checkout
{
    /// One of a customer's goods. On the counter it can be scanned, then bagged.
    public class CounterItem : MonoBehaviour, IInteractable
    {
        private Customer _customer;
        private int _index;
        private string _scanPrompt;
        private string _bagPrompt;

        public void Set(Customer customer, int index, string itemName)
        {
            _customer = customer;
            _index = index;
            _scanPrompt = $"{{Interact}}: scan {itemName}";
            _bagPrompt = $"{{Interact}}: bag {itemName}";
        }

        public string GetPrompt(PlayerInteractor who)
        {
            if (_customer == null || _index >= _customer.GoodsCount) return null;

            switch (_customer.GetGoods(_index).Stage)
            {
                case GoodsStage.OnCounter: return _scanPrompt;
                case GoodsStage.Scanned: return _bagPrompt;
                default: return null;
            }
        }

        public void Interact(PlayerInteractor who)
        {
            _customer.RequestRingUp(_index, _customer.GetGoods(_index).Stage);
        }
    }
}

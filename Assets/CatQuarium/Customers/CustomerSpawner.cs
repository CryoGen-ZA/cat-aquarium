using CatQuarium.Checkout;
using CatQuarium.Cleaning;
using CatQuarium.Shop;
using FishNet.Object;
using UnityEngine;
using UnityEngine.AI;

namespace CatQuarium.Customers
{
    /// Sends customers up the street while the shop is open, with a register and something to sell. Host only.
    public class CustomerSpawner : NetworkBehaviour
    {
        private const float FirstArrivalSeconds = 3f;
        private const float SampleDistance = 2f;

        [SerializeField] private CustomerSO config;
        [SerializeField] private NetworkObject prefab;
        [SerializeField] private ShopSign sign;
        [Tooltip("Where customers appear, and leave from.")]
        [SerializeField] private Transform[] points;

        private float _timer = FirstArrivalSeconds;
        private ShopDirt _dirt;

        private void Update()
        {
            if (!IsServerInitialized) return;

            if (!sign.IsOpen)
            {
                _timer = FirstArrivalSeconds;
                return;
            }

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            _timer = Random.Range(config.ArrivalSeconds.x, config.ArrivalSeconds.y);
            if (_dirt == null)
            {
                _dirt = FindAnyObjectByType<ShopDirt>();
            }

            if (_dirt != null && _dirt.Level == DirtLevel.Filthy) return;

            // With nowhere to pay, there is no point coming.
            if (FindObjectsByType<Customer>().Length < config.MaxAtOnce && FindAnyObjectByType<Till>() != null
                && ShopWares.AnyForSale())
            {
                Spawn();
            }
        }

        /// One of the places customers come from and go to.
        public Vector3 RandomPoint()
        {
            return points[Random.Range(0, points.Length)].position;
        }

        /// Sends a customer now. Host only.
        [Server]
        public Customer Spawn()
        {
            Vector3 wanted = RandomPoint();
            if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, SampleDistance, NavMesh.AllAreas)) return null;

            NetworkObject customer = Instantiate(prefab, hit.position, Quaternion.identity);
            ServerManager.Spawn(customer);
            return customer.GetComponent<Customer>();
        }
    }
}

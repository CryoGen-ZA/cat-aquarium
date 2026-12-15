using CatQuarium.Shop.Customers;
using FishNet.Object;
using UnityEngine;
using UnityEngine.AI;

namespace CatQuarium.Environment.Npc
{
    /// Now and then sends the fish collector to the shop, the way customers come, and sends them back on the day an
    /// accepted request is due, whether or not the shop is open. Host only.
    public class CollectorSpawner : NetworkBehaviour
    {
        private const float SampleDistance = 2f;

        [SerializeField] private FishRequestLedger ledger;
        [SerializeField] private CustomerSpawner customers;
        [SerializeField] private NetworkObject prefab;

        private float _timer;
        private CollectorVisitor _visitor;

        private void Update()
        {
            if (!IsServerInitialized) return;

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            _timer = ledger.Config.CheckSeconds;
            bool alive = _visitor != null && _visitor.IsSpawned;
            if (FishRequestRules.ShouldReturn(ledger.Accepted, ledger.Today, ledger.DueDay, alive)
                || FishRequestRules.ShouldVisit(ledger.Config.VisitChance, Random.value, alive, customers.IsOpen,
                    ledger.OfferDue))
            {
                Spawn();
            }
        }

        /// Sends the collector now, unless they are already here. Host only.
        [Server]
        public bool Spawn()
        {
            if (_visitor != null && _visitor.IsSpawned) return false;

            if (!NavMesh.SamplePosition(customers.RandomPoint(), out NavMeshHit hit, SampleDistance, NavMesh.AllAreas))
            {
                return false;
            }

            NetworkObject made = Instantiate(prefab, hit.position, Quaternion.identity);
            ServerManager.Spawn(made);
            _visitor = made.GetComponent<CollectorVisitor>();
            return true;
        }
    }
}

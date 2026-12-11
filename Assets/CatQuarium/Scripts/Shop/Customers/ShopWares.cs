using System.Collections.Generic;
using CatQuarium.Shop.Building;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Shop.Stock;
using CatQuarium.Aquatics.Tanks;
using UnityEngine;
using UnityEngine.AI;

namespace CatQuarium.Shop.Customers
{
    /// What stands on the shop floor, as a customer finds it. Host only.
    public static class ShopWares
    {
        private const float StandOff = 0.75f;
        private const float SideStandOff = 1f;
        private const float SampleDistance = 0.4f;

        /// Whether any shelf or tank holds something to sell.
        public static bool AnyForSale()
        {
            foreach (ProductShelf shelf in Object.FindObjectsByType<ProductShelf>())
            {
                for (int spot = 0; shelf.IsSpawned && spot < shelf.SpotCount; spot++)
                {
                    if (!shelf.GetStock(spot).IsEmpty) return true;
                }
            }

            foreach (FishTank tank in Object.FindObjectsByType<FishTank>())
            {
                if (tank.IsSpawned && tank.Tank.ForSale && tank.Contents.Count > 0) return true;
            }

            return false;
        }

        /// <summary>
        /// A spot on the shop floor beside something, with a whole path to it.
        /// </summary>
        public static bool TryFindApproach(Transform target, BuildArea shop, NavMeshAgent agent, NavMeshPath path,
            out Vector3 point)
        {
            return TryFindApproach(target, shop, shop, agent.areaMask, 0f, agent, path, out point);
        }

        /// <summary>
        /// A spot beside something, on certain NavMesh areas, with a whole path to it.
        /// </summary>
        /// <param name="shop">Whose floor height to stand at.</param>
        /// <param name="bounds">The spot must be inside this, or anywhere if null.</param>
        /// <param name="extra">How much further than usual to stand.</param>
        public static bool TryFindApproach(Transform target, BuildArea shop, BuildArea bounds, int areas, float extra,
            NavMeshAgent agent, NavMeshPath path, out Vector3 point)
        {
            for (int side = 0; side < 4; side++)
            {
                Vector3 direction = side < 2 ? target.forward : target.right;
                float distance = (side < 2 ? StandOff : SideStandOff) + extra;
                Vector3 wanted = target.position + direction * (side % 2 == 0 ? distance : -distance);
                wanted.y = shop.transform.position.y;
                // Not round the far side of a wall.
                if (bounds != null && !bounds.Contains(wanted)) continue;
                if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, SampleDistance, areas)) continue;
                if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;

                point = hit.position;
                return true;
            }

            point = default;
            return false;
        }

        /// Fills <paramref name="wares"/> with one entry for each item on hand that can be walked to.
        public static void List(BuildArea shop, NavMeshAgent agent, NavMeshPath path, FishingSO fishing,
            List<Want> wares)
        {
            wares.Clear();
            foreach (ProductShelf shelf in Object.FindObjectsByType<ProductShelf>())
            {
                if (!shelf.IsSpawned || !TryFindApproach(shelf.transform, shop, agent, path, out _)) continue;

                for (int spot = 0; spot < shelf.SpotCount; spot++)
                {
                    SpotStock stock = shelf.GetStock(spot);
                    for (int i = 0; i < stock.Count; i++)
                    {
                        wares.Add(new Want(false, stock.Product));
                    }
                }
            }

            foreach (FishTank tank in Object.FindObjectsByType<FishTank>())
            {
                if (!tank.IsSpawned || !tank.Tank.ForSale) continue;
                if (!TryFindApproach(tank.transform, shop, agent, path, out _)) continue;

                for (int i = 0; i < tank.Contents.Count; i++)
                {
                    wares.Add(new Want(true, fishing.IndexOf(tank.Contents[i].Species)));
                }
            }
        }

        /// <summary>
        /// Puts one unsold product back: beside its own kind if there is room, otherwise in an empty spot.
        /// </summary>
        /// <returns>False if every shelf is full.</returns>
        public static bool Return(int product, ProductCatalogSO products)
        {
            ProductShelf[] shelves = Object.FindObjectsByType<ProductShelf>();
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (ProductShelf shelf in shelves)
                {
                    for (int spot = 0; shelf.IsSpawned && spot < shelf.SpotCount; spot++)
                    {
                        SpotStock stock = shelf.GetStock(spot);
                        bool fits = pass == 0
                            ? !stock.IsEmpty && stock.Product == product
                              && stock.Count < products.Products[product].PerSpot
                            : stock.IsEmpty;
                        if (!fits) continue;

                        shelf.SetStock(spot, new SpotStock(product, stock.Count + 1));
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Puts an unsold fish back into a tank that will take it, or failing that a player's bucket.
        /// </summary>
        /// <returns>False if nowhere has room.</returns>
        public static bool Return(FishCatch fishCatch)
        {
            foreach (FishTank tank in Object.FindObjectsByType<FishTank>())
            {
                if (tank.IsSpawned && tank.Tank.ForSale && tank.TryAdd(fishCatch)) return true;
            }

            foreach (PlayerFishBucket bucket in Object.FindObjectsByType<PlayerFishBucket>())
            {
                if (bucket.IsSpawned && bucket.TryAdd(fishCatch)) return true;
            }

            return false;
        }
    }
}

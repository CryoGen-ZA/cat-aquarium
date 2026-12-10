using System.Collections.Generic;
using CatQuarium.Shop.Building;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Shop.Cleaning
{
    /// <summary>
    /// The dirt on the shop floor, shared by everyone. The host adds and removes it; each machine draws its own.
    /// </summary>
    public class ShopDirt : NetworkBehaviour
    {
        private const float BaseSize = 0.55f;
        private const float SizePerAmount = 0.15f;
        // Just clear of the floor, so the two do not flicker.
        private const float Lift = 0.006f;

        [SerializeField] private DirtSO config;
        [SerializeField] private DirtSpot spotPrefab;

        private readonly SyncList<DirtSpotData> _spots = new SyncList<DirtSpotData>();
        private readonly Dictionary<int, DirtSpot> _views = new Dictionary<int, DirtSpot>();
        private readonly List<int> _gone = new List<int>();

        private BuildArea _area;
        private int _nextId = 1;

        public DirtSO Config => config;
        public int SpotCount => _spots.Count;
        /// Everything on the floor, counting what has built up in one place.
        public int Total { get; private set; }
        public DirtLevel Level => config.LevelOf(Total);

        private void Awake()
        {
            _spots.OnChange += (operation, index, previous, next, asServer) =>
            {
                if (operation == SyncListOperation.Complete)
                {
                    Redraw();
                }
            };
        }

        public override void OnStartNetwork()
        {
            _area = FindAnyObjectByType<BuildArea>();
        }

        public override void OnStartClient()
        {
            Redraw();
        }

        public override void OnStopNetwork()
        {
            foreach (DirtSpot view in _views.Values)
            {
                if (view != null)
                {
                    Destroy(view.gameObject);
                }
            }

            _views.Clear();
            Total = 0;
        }

        /// Whether a position is on the shop floor.
        public bool IsInShop(Vector3 position)
        {
            return _area != null && _area.Contains(position);
        }

        public DirtSpotData GetSpot(int index)
        {
            return _spots[index];
        }

        /// Whether any dirt lies where something of this size would stand.
        public bool AnyUnder(Vector3 size, Vector3 position, Quaternion rotation)
        {
            for (int i = 0; i < _spots.Count; i++)
            {
                if (DirtSO.IsUnder(_spots[i].Position, size, position, rotation)) return true;
            }

            return false;
        }

        /// Leaves dirt on the floor under a point. Host only; ignored outside the shop.
        [Server]
        public void Add(Vector3 point, float yaw)
        {
            if (!_area.Contains(point)) return;

            Vector3 local = _area.transform.InverseTransformPoint(point);
            local.y = 0f;
            Vector3 position = _area.transform.TransformPoint(local);
            int near = DirtSO.IndexNear(_spots.Collection, position, config.MergeDistance);
            if (near >= 0)
            {
                DirtSpotData spot = _spots[near];
                if (spot.Amount >= config.MostPerSpot) return;

                spot.Amount++;
                _spots[near] = spot;
            }
            else if (_spots.Count < config.MostSpots)
            {
                _spots.Add(new DirtSpotData { Id = _nextId++, Position = position, Yaw = yaw, Amount = 1 });
            }

            Count();
        }

        /// Puts back saved dirt. Host only.
        [Server]
        public void Restore(Vector3 position, float yaw, int amount)
        {
            if (_spots.Count >= config.MostSpots) return;

            _spots.Add(new DirtSpotData
            {
                Id = _nextId++, Position = position, Yaw = yaw, Amount = Mathf.Clamp(amount, 1, config.MostPerSpot)
            });
            Count();
        }

        /// Mops up one patch. Host only.
        [Server]
        public void Remove(int id)
        {
            for (int i = 0; i < _spots.Count; i++)
            {
                if (_spots[i].Id != id) continue;

                _spots.RemoveAt(i);
                Count();
                return;
            }
        }

        /// Mops up everything. Host only.
        [Server]
        public void Clear()
        {
            _spots.Clear();
            Count();
        }

        /// Looks up a patch by its id.
        public bool TryFind(int id, out DirtSpotData found)
        {
            for (int i = 0; i < _spots.Count; i++)
            {
                if (_spots[i].Id != id) continue;

                found = _spots[i];
                return true;
            }

            found = default;
            return false;
        }

        private void Count()
        {
            int total = 0;
            for (int i = 0; i < _spots.Count; i++)
            {
                total += _spots[i].Amount;
            }

            Total = total;
        }

        private void Redraw()
        {
            Count();
            _gone.Clear();
            foreach (int id in _views.Keys)
            {
                if (!TryFind(id, out _))
                {
                    _gone.Add(id);
                }
            }

            foreach (int id in _gone)
            {
                Destroy(_views[id].gameObject);
                _views.Remove(id);
            }

            for (int i = 0; i < _spots.Count; i++)
            {
                DirtSpotData spot = _spots[i];
                if (!_views.TryGetValue(spot.Id, out DirtSpot view))
                {
                    view = Instantiate(spotPrefab, spot.Position + Vector3.up * Lift,
                        Quaternion.Euler(0f, spot.Yaw, 0f), transform);
                    _views.Add(spot.Id, view);
                }

                view.Show(this, spot.Id, BaseSize + SizePerAmount * (spot.Amount - 1));
            }
        }
    }
}

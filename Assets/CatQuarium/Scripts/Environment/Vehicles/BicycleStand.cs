using System.Collections.Generic;
using CatQuarium.Player.Interaction;
using FishNet;
using FishNet.Object;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CatQuarium.Environment.Vehicles
{
    /// <summary>
    /// Where bicycles come from. The host keeps one per player, and brings the empty ones back when asked.
    /// </summary>
    public partial class BicycleStand : MonoBehaviour, IInteractable
    {
        // A bicycle this close to a place, on the ground, is standing in it.
        private const float PlaceRadius = 0.5f;

        [SerializeField] private NetworkObject bicycle;
        [SerializeField] private Transform[] places;

        private readonly List<Bicycle> _bicycles = new List<Bicycle>();

        [AutoStaticsCleanup]
        private static BicycleStand _instance;

        /// The scene's stand, if it has one.
        public static BicycleStand Instance => _instance;

        private void Awake()
        {
            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        public string GetPrompt(PlayerInteractor who)
        {
            return "{Interact}: recall bicycles";
        }

        public void Interact(PlayerInteractor who)
        {
            who.Player.GetComponent<PlayerRider>().RequestRecall();
        }

        /// Puts out another bicycle. Host only.
        public void Add()
        {
            Forget();
            int place = Mathf.Max(0, FreePlace(PlacePositions(), BicyclePositions()));
            NetworkObject spawned = Instantiate(bicycle, places[place].position, places[place].rotation);
            InstanceFinder.ServerManager.Spawn(spawned);
            _bicycles.Add(spawned.GetComponent<Bicycle>());
        }

        /// Takes one empty bicycle away, preferring one standing here. Host only.
        public void RemoveOne()
        {
            // Players also leave as the host shuts down, when every bicycle is going anyway.
            if (!InstanceFinder.IsServerStarted) return;

            Forget();
            Vector3[] spots = PlacePositions();
            bool[] empty = new bool[_bicycles.Count];
            bool[] home = new bool[_bicycles.Count];
            for (int i = 0; i < _bicycles.Count; i++)
            {
                empty[i] = _bicycles[i].IsEmpty;
                home[i] = PlaceAt(_bicycles[i].transform.position, spots) >= 0;
            }

            int chosen = ChooseToRemove(empty, home);
            if (chosen >= 0)
            {
                Remove(chosen);
            }
        }

        /// Brings every empty bicycle that is elsewhere back here. Host only.
        public void Recall()
        {
            Forget();
            Vector3[] spots = PlacePositions();
            int strays = 0;
            for (int i = _bicycles.Count - 1; i >= 0; i--)
            {
                if (_bicycles[i].IsEmpty && PlaceAt(_bicycles[i].transform.position, spots) < 0)
                {
                    // A fresh one in place of the stray, so nobody sees it slide across the town.
                    Remove(i);
                    strays++;
                }
            }

            for (int i = 0; i < strays; i++)
            {
                Add();
            }
        }

        /// The place a position stands in, or -1.
        public static int PlaceAt(Vector3 position, IReadOnlyList<Vector3> places)
        {
            for (int i = 0; i < places.Count; i++)
            {
                if ((position - places[i]).sqrMagnitude <= PlaceRadius * PlaceRadius) return i;
            }

            return -1;
        }

        /// The first place with no bicycle standing in it, or -1 if all are taken.
        public static int FreePlace(IReadOnlyList<Vector3> places, IReadOnlyList<Vector3> bicycles)
        {
            for (int i = 0; i < places.Count; i++)
            {
                bool taken = false;
                for (int j = 0; j < bicycles.Count; j++)
                {
                    taken |= PlaceAt(bicycles[j], places) == i;
                }

                if (!taken) return i;
            }

            return -1;
        }

        /// An empty bicycle that is home, else any empty one, else -1: one being ridden is never removed.
        public static int ChooseToRemove(IReadOnlyList<bool> empty, IReadOnlyList<bool> home)
        {
            int away = -1;
            for (int i = 0; i < empty.Count; i++)
            {
                if (!empty[i]) continue;
                if (home[i]) return i;

                away = i;
            }

            return away;
        }

        private void Remove(int index)
        {
            InstanceFinder.ServerManager.Despawn(_bicycles[index].NetworkObject);
            _bicycles.RemoveAt(index);
        }

        // Bicycles go with the session when the host stops.
        private void Forget()
        {
            _bicycles.RemoveAll(each => each == null || !each.IsSpawned);
        }

        private Vector3[] PlacePositions()
        {
            Vector3[] positions = new Vector3[places.Length];
            for (int i = 0; i < places.Length; i++)
            {
                positions[i] = places[i].position;
            }

            return positions;
        }

        private Vector3[] BicyclePositions()
        {
            Vector3[] positions = new Vector3[_bicycles.Count];
            for (int i = 0; i < _bicycles.Count; i++)
            {
                positions[i] = _bicycles[i].transform.position;
            }

            return positions;
        }
    }
}

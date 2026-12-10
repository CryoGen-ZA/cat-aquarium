using System.Collections.Generic;
using CatQuarium.Shop.Customers;
using CatQuarium.Shop.Economy;
using UnityEngine;

namespace CatQuarium.Shop.Checkout
{
    /// <summary>
    /// What can be seen at a till on every machine: the customer's money on the counter, the drawer, change laid out
    /// and the screen.
    /// </summary>
    public class TillCounter : MonoBehaviour
    {
        private const int PerRow = 5;
        private const float ColumnSpacing = 0.19f;
        private const float RowSpacing = 0.11f;
        // Larger on the counter than in the drawer, to be easy to read and click.
        private const float LaidScale = 1.4f;
        private const float PieceHeight = 0.02f;
        private const float FlySeconds = 0.3f;
        private const float FlyHeight = 0.12f;
        private const float DrawerSpeed = 4f;

        [SerializeField] private Till till;
        [SerializeField] private CurrencySO currency;
        [SerializeField] private TillScreen screen;
        [SerializeField] private Transform drawer;
        [Tooltip("How far the drawer slides out.")]
        [SerializeField] private Vector3 drawerTravel = new Vector3(0f, 0f, -0.33f);
        [Tooltip("The drawer's compartments, in the order of Money.Denominations.")]
        [SerializeField] private Transform[] slots = new Transform[0];
        [Tooltip("Where the first piece of the customer's money lies. The rest follow to the right and towards the cashier.")]
        [SerializeField] private Transform cashStart;
        [SerializeField] private Transform changeStart;

        private readonly List<GameObject> _cash = new List<GameObject>();
        private readonly List<GameObject> _change = new List<GameObject>();
        private readonly List<Flight> _flying = new List<Flight>();

        private Vector3 _drawerHome;
        private float _open;
        private Customer _customer;

        /// The payment being made, or null.
        public TillSale Sale { get; private set; }

        private void Awake()
        {
            _drawerHome = drawer.localPosition;
        }

        private void Update()
        {
            if (!till.IsSpawned) return;

            Follow();
            Collect();
            SlideDrawer();
            Fly();
            screen.Show(till.Serving, Sale, till.Refused);
        }

        private void OnDisable()
        {
            Forget();
        }

        /// Lays out one piece of change from the drawer. For the cashier.
        public void AddChange(int face)
        {
            if (Sale == null || !Sale.AddChange(face)) return;

            ShowChange();
            Transform piece = _change[_change.Count - 1].transform;
            _flying.Add(new Flight(piece, slots[Money.IndexOf(face)].position, piece.position, false));
            piece.position = slots[Money.IndexOf(face)].position;
        }

        public void TakeBack(int index)
        {
            if (Sale == null) return;

            Sale.TakeBack(index);
            ShowChange();
        }

        public void TakeBackAll()
        {
            if (Sale == null) return;

            Sale.TakeBackAll();
            ShowChange();
        }

        // Starts and ends sales as customers do.
        private void Follow()
        {
            Customer customer = till.Serving;
            bool paying = customer != null && customer.Step == CustomerStep.Paying && !customer.IsSettled;
            if (!paying)
            {
                if (Sale != null)
                {
                    Forget();
                }

                return;
            }

            if (Sale != null && customer == _customer && Sale.Cash == customer.Cash) return;

            Forget();
            _customer = customer;
            Sale = new TillSale(customer.Total, customer.Cash);
            for (int i = 0; i < Sale.Tendered.Count; i++)
            {
                // What was already in the drawer when we got here is not laid out again.
                if (till.IsCollected(i))
                {
                    Sale.Collect(i);
                    _cash.Add(null);
                    continue;
                }

                _cash.Add(Lay(Sale.Tendered[i], cashStart, i, TillTargetKind.Cash));
            }
        }

        private void Collect()
        {
            if (Sale == null) return;

            for (int i = 0; i < _cash.Count; i++)
            {
                if (!till.IsCollected(i) || !Sale.Collect(i)) continue;

                Transform piece = _cash[i].transform;
                piece.GetComponent<Collider>().enabled = false;
                _flying.Add(new Flight(piece, piece.position, slots[Money.IndexOf(Sale.Tendered[i])].position, true));
                _cash[i] = null;
            }
        }

        private GameObject Lay(int face, Transform start, int index, TillTargetKind kind)
        {
            GameObject holder = new GameObject(Money.Face(face));
            holder.transform.SetParent(start, false);
            holder.transform.localPosition =
                new Vector3(index % PerRow * ColumnSpacing, index / PerRow * 0.002f, -(index / PerRow) * RowSpacing);
            // The holder carries the size, leaving the visual's own scale for the hover effect.
            holder.transform.localScale = Vector3.one * LaidScale;
            GameObject visual = Instantiate(currency.Piece(face), holder.transform);

            BoxCollider touch = holder.AddComponent<BoxCollider>();
            touch.isTrigger = true;
            touch.center = new Vector3(0f, PieceHeight * 0.5f, 0f);
            touch.size = new Vector3(ColumnSpacing * 0.92f, PieceHeight, RowSpacing * 0.92f) / LaidScale;
            holder.AddComponent<TillTarget>().Set(kind, index, visual.transform);
            return holder;
        }

        private void ShowChange()
        {
            Remove(_change);
            for (int i = 0; i < Sale.Change.Count; i++)
            {
                _change.Add(Lay(Sale.Change[i], changeStart, i, TillTargetKind.Change));
            }
        }

        private void Fly()
        {
            for (int i = _flying.Count - 1; i >= 0; i--)
            {
                Flight flight = _flying[i];
                float t = (Time.time - flight.Started) / FlySeconds;
                if (flight.Piece != null && t < 1f)
                {
                    flight.Piece.position = Vector3.Lerp(flight.From, flight.To, t)
                        + Vector3.up * (Mathf.Sin(t * Mathf.PI) * FlyHeight);
                    continue;
                }

                _flying.RemoveAt(i);
                if (flight.Piece == null) continue;

                if (flight.IntoDrawer)
                {
                    Destroy(flight.Piece.gameObject);
                }
                else
                {
                    flight.Piece.position = flight.To;
                }
            }
        }

        private void SlideDrawer()
        {
            _open = Mathf.MoveTowards(_open, till.HasCashier ? 1f : 0f, Time.deltaTime * DrawerSpeed);
            drawer.localPosition = _drawerHome + drawerTravel * Mathf.SmoothStep(0f, 1f, _open);
        }

        private void Forget()
        {
            Sale = null;
            _customer = null;
            Remove(_cash);
            Remove(_change);
            foreach (Flight flight in _flying)
            {
                if (flight.IntoDrawer && flight.Piece != null)
                {
                    Destroy(flight.Piece.gameObject);
                }
            }

            _flying.Clear();
        }

        private static void Remove(List<GameObject> pieces)
        {
            foreach (GameObject piece in pieces)
            {
                if (piece != null)
                {
                    Destroy(piece);
                }
            }

            pieces.Clear();
        }

        // A piece on its way between the counter and the drawer.
        private readonly struct Flight
        {
            public readonly Transform Piece;
            public readonly Vector3 From;
            public readonly Vector3 To;
            public readonly float Started;
            // Gone once it arrives, as the drawer's stock stands for it.
            public readonly bool IntoDrawer;

            public Flight(Transform piece, Vector3 from, Vector3 to, bool intoDrawer)
            {
                Piece = piece;
                From = from;
                To = to;
                Started = Time.time;
                IntoDrawer = intoDrawer;
            }
        }
    }
}

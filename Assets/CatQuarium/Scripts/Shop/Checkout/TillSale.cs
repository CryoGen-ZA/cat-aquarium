using System.Collections.Generic;
using CatQuarium.Shop.Economy;

namespace CatQuarium.Shop.Checkout
{
    /// One payment at a till: which of the customer's notes and coins are in the drawer, and the change laid out.
    public class TillSale
    {
        private readonly List<int> _tendered = new List<int>();
        private readonly List<int> _change = new List<int>();
        private readonly bool[] _collected;

        public TillSale(int total, int cash)
        {
            Total = total;
            Cash = cash;
            Money.Split(cash, _tendered);
            _collected = new bool[_tendered.Count];
        }

        public int Total { get; }
        public int Cash { get; }
        public int ChangeDue => Cash - Total;
        /// What the customer holds out, piece by piece, largest first.
        public IReadOnlyList<int> Tendered => _tendered;
        /// The pieces laid out to give back.
        public IReadOnlyList<int> Change => _change;
        public int Collected { get; private set; }
        public bool AllCollected => Collected == _tendered.Count;
        public int Received { get; private set; }
        public int ChangeOut { get; private set; }
        public bool IsEnough => AllCollected && ChangeOut >= ChangeDue;

        public bool IsCollected(int index) => _collected[index];

        /// Moves one of the customer's pieces into the drawer.
        /// <returns>False if there is no such piece, or it is already in.</returns>
        public bool Collect(int index)
        {
            if (index < 0 || index >= _tendered.Count || _collected[index]) return false;

            _collected[index] = true;
            Collected++;
            Received += _tendered[index];
            return true;
        }

        /// Lays out a piece of change. Only once all the customer's money is in.
        public bool AddChange(int face)
        {
            if (!AllCollected || Money.IndexOf(face) < 0) return false;

            _change.Add(face);
            ChangeOut += face;
            return true;
        }

        public void TakeBack(int index)
        {
            if (index < 0 || index >= _change.Count) return;

            ChangeOut -= _change[index];
            _change.RemoveAt(index);
        }

        public void TakeBackAll()
        {
            _change.Clear();
            ChangeOut = 0;
        }
    }
}

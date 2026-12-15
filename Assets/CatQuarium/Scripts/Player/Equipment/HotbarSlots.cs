namespace CatQuarium.Player.Equipment
{
    /// <summary>
    /// Fixed numbered slots. The first is empty paws and never holds anything; removing leaves a gap, so the
    /// other items keep their keys. Each item keeps the home it came with, if any.
    /// </summary>
    public class HotbarSlots
    {
        public const int PawsSlot = 0;
        public const int Empty = -1;
        public const int NoHome = -1;

        private readonly int[] _items;
        private readonly int[] _homes;

        public HotbarSlots(int count)
        {
            _items = new int[count];
            _homes = new int[count];
            for (int i = 0; i < count; i++)
            {
                _items[i] = Empty;
            }
        }

        public int Count => _items.Length;

        public int Get(int slot)
        {
            return _items[slot];
        }

        /// Puts an item in the first free slot.
        public bool TryAdd(int item, int home = NoHome)
        {
            for (int i = PawsSlot + 1; i < _items.Length; i++)
            {
                if (_items[i] != Empty) continue;

                _items[i] = item;
                _homes[i] = home;
                return true;
            }

            return false;
        }

        /// Gives the item whose home is <paramref name="from"/> a new one, if it is in these slots.
        public void ReplaceHome(int from, int to)
        {
            for (int i = PawsSlot + 1; i < _items.Length; i++)
            {
                if (_items[i] != Empty && _homes[i] == from)
                {
                    _homes[i] = to;
                }
            }
        }

        /// Removes and returns what a slot holds.
        public bool TryTake(int slot, out int item, out int home)
        {
            item = slot > PawsSlot && slot < _items.Length ? _items[slot] : Empty;
            home = NoHome;
            if (item == Empty) return false;

            home = _homes[slot];

            _items[slot] = Empty;
            return true;
        }
    }
}

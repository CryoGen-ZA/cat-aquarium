using System;
using System.Collections.Generic;

namespace CatQuarium.Core.Items
{
    /// An ordered, size-limited collection that announces its changes.
    public class Inventory<T>
    {
        private readonly List<T> _items = new List<T>();

        public event Action Changed;

        /// Lowering this below the current count keeps the items but blocks further adds.
        public int Capacity { get; set; }

        public IReadOnlyList<T> Items => _items;
        public int Count => _items.Count;
        public bool IsFull => _items.Count >= Capacity;

        public Inventory(int capacity = 0)
        {
            Capacity = capacity;
        }

        /// Whether an item may be added. Override to add rules beyond the item count.
        public virtual bool CanAdd(T item)
        {
            return !IsFull;
        }

        /// Adds an item if <see cref="CanAdd"/> allows it.
        public bool TryAdd(T item)
        {
            if (!CanAdd(item)) return false;

            _items.Add(item);
            Changed?.Invoke();
            return true;
        }

        /// Puts back an item already held, even over capacity, so that nothing saved is lost.
        public void Restore(T item)
        {
            _items.Add(item);
            Changed?.Invoke();
        }

        /// Removes the item at a position in <see cref="Items"/>.
        public void RemoveAt(int index)
        {
            _items.RemoveAt(index);
            Changed?.Invoke();
        }

        /// Swaps an item without announcing it; call <see cref="NotifyChanged"/> after the last one.
        protected void Replace(int index, T item)
        {
            _items[index] = item;
        }

        protected void NotifyChanged()
        {
            Changed?.Invoke();
        }
    }
}

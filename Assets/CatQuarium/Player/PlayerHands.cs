using System;
using UnityEngine;

namespace CatQuarium.Player
{
    /// What a cat's paws are busy with.
    public enum HandUse
    {
        None,
        Building,
        Carrying,
        Riding
    }

    /// Lets one activity at a time use a player's paws.
    public class PlayerHands : MonoBehaviour
    {
        /// Raised after the use changes.
        public event Action Changed;

        public HandUse Use { get; private set; }
        public bool IsFree => Use == HandUse.None;

        /// Claims the paws. Fails if something else has them.
        public bool TryTake(HandUse use)
        {
            if (Use == use) return true;
            if (!IsFree) return false;

            Set(use);
            return true;
        }

        /// Frees the paws if <paramref name="use"/> has them.
        public void Release(HandUse use)
        {
            if (Use == use)
            {
                Set(HandUse.None);
            }
        }

        private void Set(HandUse use)
        {
            Use = use;
            Changed?.Invoke();
        }
    }
}

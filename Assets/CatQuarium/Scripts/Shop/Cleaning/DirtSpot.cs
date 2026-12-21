using CatQuarium.Player.Equipment;
using CatQuarium.Player.Interaction;
using UnityEngine;

namespace CatQuarium.Shop.Cleaning
{
    /// One machine's picture of a patch of dirt, which can be aimed at and swept.
    public class DirtSpot : MonoBehaviour, IInteractable
    {
        private const string SweepPrompt = "Hold {Interact}: sweep";
        private const string NoBroomPrompt = "Needs a broom";
        private const string FullPrompt = "Dustpan full: empty it in the dustbin";
        // What is left of it just before it goes.
        private const float SmallestWhenSwept = 0.25f;

        [Tooltip("The picture of the dirt, a child, so that it can shrink without the aiming box.")]
        [SerializeField] private Renderer picture;
        [Tooltip("The shapes a patch can have.")]
        [SerializeField] private Material[] looks;

        private ShopDirt _dirt;
        private PlayerInteractor _lookedAtBy;
        private PlayerHotbar _hotbar;
        private PlayerDustpan _dustpan;

        public int Id { get; private set; }

        internal void Show(ShopDirt dirt, int id, float size)
        {
            _dirt = dirt;
            Id = id;
            // By id, so every player sees the same shape and it stays as the patch grows.
            picture.sharedMaterial = looks[id % looks.Length];
            transform.localScale = new Vector3(size, 1f, size);
            SetProgress(0f);
        }

        /// <summary>
        /// Shrinks the patch as it is swept, from 0 (untouched) to 1. What can be aimed at stays the same size, or it
        /// would shrink out from under the crosshair and stop the sweeping.
        /// </summary>
        public void SetProgress(float progress)
        {
            picture.transform.localScale = Vector3.one * Mathf.Lerp(1f, SmallestWhenSwept, progress);
        }

        public string GetPrompt(PlayerInteractor who)
        {
            if (!who.Hands.IsFree) return null;

            if (who != _lookedAtBy)
            {
                _lookedAtBy = who;
                _hotbar = who.Player.GetComponent<PlayerHotbar>();
                _dustpan = who.Player.GetComponent<PlayerDustpan>();
            }

            if (_hotbar.Equipped != _dirt.Config.Broom) return NoBroomPrompt;

            return _dustpan.HasRoomFor(Id) ? SweepPrompt : FullPrompt;
        }

        public void Interact(PlayerInteractor who)
        {
            who.Player.GetComponent<PlayerBroom>().Begin(this);
        }
    }
}

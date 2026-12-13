using CatQuarium.Shop.Building;
using CatQuarium.Player.Equipment;
using CatQuarium.Player;
using FishNet.Object;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Shop.Cleaning
{
    /// <summary>
    /// A player sweeping: the owner holds the button on a patch, then the host checks it, takes it off the floor and
    /// puts it in the player's dustpan, which has to be emptied in the dustbin.
    /// </summary>
    public class PlayerBroom : NetworkBehaviour
    {
        private const int AimMask = 1 << 0;

        [SerializeField] private BuildCatalogSO building;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private PlayerHotbar hotbar;
        [SerializeField] private PlayerDustpan dustpan;
        [SerializeField] private Transform aim;
        [SerializeField] private InputActionReference interact;

        private ShopDirt _dirt;
        private DirtSpot _target;
        private float _progress;

        public override void OnStartNetwork()
        {
            _dirt = FindAnyObjectByType<ShopDirt>();
        }

        /// Starts on a patch, if a broom is in the paws and the dustpan has room. Carries on while the button is held
        /// and aimed there.
        public void Begin(DirtSpot spot)
        {
            if (!IsOwner || hotbar.Equipped != _dirt.Config.Broom || !dustpan.HasRoomFor(spot.Id)) return;

            _target = spot;
            _progress = 0f;
        }

        private void Update()
        {
            if (_target == null) return;

            if (!interact.action.IsPressed() || !player.AcceptsInput || hotbar.Equipped != _dirt.Config.Broom
                || !IsAimedAt(_target))
            {
                _target.SetProgress(0f);
                _target = null;
                return;
            }

            _progress += Time.deltaTime / _dirt.Config.SweepSeconds;
            _target.SetProgress(Mathf.Clamp01(_progress));
            if (_progress >= 1f)
            {
                RequestSweep(_target.Id);
                _target = null;
            }
        }

        private bool IsAimedAt(DirtSpot spot)
        {
            return Physics.Raycast(aim.position, aim.forward, out RaycastHit hit, building.Reach, AimMask,
                QueryTriggerInteraction.Collide) && hit.collider.GetComponentInParent<DirtSpot>() == spot;
        }

        [ServerRpc]
        private void RequestSweep(int id)
        {
            if (hotbar.GetItem(hotbar.Selected) != _dirt.Config.Broom || !_dirt.TryFind(id, out DirtSpotData spot)) return;
            if (!building.IsWithinReach(transform.position, spot.Position)) return;
            if (!dustpan.TryAdd(spot.Amount)) return;

            _dirt.Remove(id);
        }
    }
}

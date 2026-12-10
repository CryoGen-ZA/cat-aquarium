using CatQuarium.Shop.Building;
using CatQuarium.Player.Equipment;
using CatQuarium.Player;
using FishNet.Object;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Shop.Cleaning
{
    /// <summary>
    /// A player mopping: the owner holds the button on a patch, then the host checks and removes it.
    /// </summary>
    public class PlayerMop : NetworkBehaviour
    {
        private const int AimMask = 1 << 0;

        [SerializeField] private BuildCatalogSO building;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private PlayerHotbar hotbar;
        [SerializeField] private Transform aim;
        [SerializeField] private InputActionReference interact;

        private ShopDirt _dirt;
        private DirtSpot _target;
        private float _progress;

        public override void OnStartNetwork()
        {
            _dirt = FindAnyObjectByType<ShopDirt>();
        }

        /// Starts on a patch, if a mop is in the paws. Carries on while the button is held and aimed there.
        public void Begin(DirtSpot spot)
        {
            if (!IsOwner || hotbar.Equipped != _dirt.Config.Mop) return;

            _target = spot;
            _progress = 0f;
        }

        private void Update()
        {
            if (_target == null) return;

            if (!interact.action.IsPressed() || !player.AcceptsInput || hotbar.Equipped != _dirt.Config.Mop
                || !IsAimedAt(_target))
            {
                _target.SetProgress(0f);
                _target = null;
                return;
            }

            _progress += Time.deltaTime / _dirt.Config.MopSeconds;
            _target.SetProgress(Mathf.Clamp01(_progress));
            if (_progress >= 1f)
            {
                RequestMop(_target.Id);
                _target = null;
            }
        }

        private bool IsAimedAt(DirtSpot spot)
        {
            return Physics.Raycast(aim.position, aim.forward, out RaycastHit hit, building.Reach, AimMask,
                QueryTriggerInteraction.Collide) && hit.collider.GetComponentInParent<DirtSpot>() == spot;
        }

        [ServerRpc]
        private void RequestMop(int id)
        {
            if (hotbar.GetItem(hotbar.Selected) != _dirt.Config.Mop || !_dirt.TryFind(id, out DirtSpotData spot)) return;
            if (!building.IsWithinReach(transform.position, spot.Position)) return;

            _dirt.Remove(id);
        }
    }
}

using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Deliveries
{
    /// <summary>
    /// Shows the courier where their parcel goes: a marker on the screen with the door's name and distance, held at the
    /// screen's edge while the door is out of view, and a pillar of light at the door. Lives on the player's HUD, which
    /// is only on for this machine's own player.
    /// </summary>
    public class DeliveryMarker : MonoBehaviour
    {
        /// How far above the ground the marker points: just over a door.
        private const float Height = 2.6f;
        /// How close to the screen's edge the marker may go, as a fraction of the screen.
        private const float Margin = 0.08f;

        [SerializeField] private PlayerDeliveries deliveries;
        [SerializeField] private Camera view;
        [SerializeField] private UIDocument document;
        [SerializeField] private GameObject beaconPrefab;

        private VisualElement _marker;
        private VisualElement _pin;
        private Label _label;
        private GameObject _beacon;
        private int _metres = -1;
        private string _name;

        // After the cameras have moved, so that the marker does not trail behind.
        private void LateUpdate()
        {
            VisualElement root = document.rootVisualElement;
            if (root == null) return;

            if (_marker == null || _marker.panel == null)
            {
                _marker = root.Q("deliveryMarker");
                if (_marker == null) return;

                _pin = _marker.Q("deliveryPin");
                _label = _marker.Q<Label>("deliveryDistance");
                _metres = -1;
            }

            DeliveryStop stop = deliveries.HasJob ? DeliveryStop.Get(deliveries.StopIndex) : null;
            if (stop == null)
            {
                Hide();
                return;
            }

            Vector3 door = stop.transform.position;
            ShowBeacon(door);

            Vector2 at = DeliveryRules.MarkerPosition(view.WorldToViewportPoint(door + Vector3.up * Height), Margin,
                out bool offScreen);
            _marker.style.left = Length.Percent(at.x * 100f);
            _marker.style.top = Length.Percent((1f - at.y) * 100f);
            _marker.RemoveFromClassList("hidden");

            // A diamond over the door; an arrow toward it when it is out of view.
            _pin.EnableInClassList("delivery-marker__arrow", offScreen);
            float turn = 45f;
            if (offScreen)
            {
                Vector2 way = at - new Vector2(0.5f, 0.5f);
                // The arrow's corner points up and right unturned; the screen's y runs downward.
                turn += Mathf.Atan2(-way.y * view.pixelHeight, way.x * view.pixelWidth) * Mathf.Rad2Deg;
            }

            _pin.style.rotate = new Rotate(turn);

            int metres = Mathf.RoundToInt(DeliveryRules.FlatDistance(deliveries.transform.position, door));
            string stopName = stop.StopName;
            if (metres != _metres || stopName != _name)
            {
                _metres = metres;
                _name = stopName;
                _label.text = $"{stopName} · {metres} m";
            }
        }

        private void OnDisable()
        {
            Hide();
        }

        private void OnDestroy()
        {
            if (_beacon != null)
            {
                Destroy(_beacon);
            }
        }

        private void ShowBeacon(Vector3 door)
        {
            if (_beacon == null)
            {
                _beacon = Instantiate(beaconPrefab);
            }

            _beacon.transform.position = door;
            _beacon.SetActive(true);
        }

        private void Hide()
        {
            _marker?.AddToClassList("hidden");
            if (_beacon != null)
            {
                _beacon.SetActive(false);
            }
        }

        private void OnValidate()
        {
            if (deliveries == null || view == null || document == null || beaconPrefab == null)
            {
                Debug.LogError($"{name}: needs the deliveries, the camera, the HUD document and the beacon.", this);
            }
        }
    }
}

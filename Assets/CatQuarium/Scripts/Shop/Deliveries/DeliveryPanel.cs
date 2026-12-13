using System.Collections.Generic;
using CatQuarium.Core.UI;
using CatQuarium.Player.Interaction;
using CatQuarium.Shop.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Deliveries
{
    /// The screen of a delivery board: the jobs on it, each with its door, pay and time allowed.
    public class DeliveryPanel : InteractionPanel
    {
        [SerializeField] private PlayerDeliveries deliveries;

        private readonly List<int> _ids = new List<int>();

        private RowList _list;
        private Label _status;
        private DeliveryBoard _board;
        private int _shown = -1;

        protected override string PanelName => "deliveryPanel";

        private void OnEnable()
        {
            VisualElement host = Panel.Q("deliveryList");
            host.Clear();
            _status = Panel.Q<Label>("deliveryStatus");
            _list = new RowList(host, "Take", "No jobs right now. Check back soon");
            _list.Clicked += Take;
            Hide();
        }

        private void OnDisable()
        {
            _list.Clicked -= Take;
            _board = null;
        }

        private void Update()
        {
            if (_board == null) return;

            if (!_board.IsSpawned)
            {
                Close();
                return;
            }

            // Cheap enough to redo while open, and keeps it right as jobs are posted and taken.
            Refresh();
        }

        public void Open(DeliveryBoard board)
        {
            if (!TryOpenPanel()) return;

            _board = board;
            Refresh();
            _list.Select(0);
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            _board = null;
        }

        private void Refresh()
        {
            bool busy = !deliveries.CanTakeJob;
            _status.text = deliveries.HasJob ? "You already have a job. Finish it first."
                : busy ? "Free your paws to take a parcel: put down what you carry and get off the bicycle."
                : "Take a job, then carry the parcel there or load it on a bicycle.";
            _ids.Clear();
            _list.Begin();
            foreach (DeliveryJob job in _board.Jobs)
            {
                _ids.Add(job.Id);
                DeliveryStop stop = DeliveryStop.Get(job.Stop);
                string name = stop != null ? stop.StopName : "?";
                _list.Add($"{name}   {Money.Format(job.Pay)} + tip   {DeliveryRules.Clock(Mathf.RoundToInt(job.Limit))}",
                    busy ? (deliveries.HasJob ? "Busy" : "Paws full") : null);
            }

            _list.End();
        }

        private void Take(int row)
        {
            _board.RequestAccept(_ids[row]);
            Close();
        }
    }
}

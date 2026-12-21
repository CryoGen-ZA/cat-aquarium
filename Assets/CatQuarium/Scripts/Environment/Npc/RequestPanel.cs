using System.Collections.Generic;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Core.UI;
using CatQuarium.Player.Interaction;
using CatQuarium.Shop.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Environment.Npc
{
    /// The screen for choosing which fish to hand to a fish-collecting townsperson.
    public class RequestPanel : InteractionPanel
    {
        [SerializeField] private PlayerFishBucket bucket;

        private readonly List<int> _indices = new List<int>();

        private RowList _list;
        private Label _title;
        private Label _text;
        private CollectorVisitor _npc;

        protected override string PanelName => "requestPanel";

        private void OnEnable()
        {
            VisualElement listHost = Panel.Q("requestList");
            listHost.Clear();
            _title = Panel.Q<Label>("requestTitle");
            _text = Panel.Q<Label>("requestText");
            _list = new RowList(listHost, "Hand over", "No fish of that kind in your bucket");
            _list.Clicked += HandOver;
            Hide();
        }

        private void OnDisable()
        {
            _list.Clicked -= HandOver;
            Forget();
        }

        private void Update()
        {
            // The deadline may pass, or someone else may fill the request.
            if (_npc != null && (!_npc.IsSpawned || !_npc.CanBeFilled))
            {
                Close();
            }
        }

        /// Shows the fish the player could hand over, unless another screen is open.
        public void Open(CollectorVisitor npc)
        {
            if (!npc.CanBeFilled || !TryOpenPanel()) return;

            _npc = npc;
            bucket.Changed += Refresh;
            Refresh();
            _list.Select(0);
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            Forget();
        }

        private void Forget()
        {
            if (_npc == null) return;

            bucket.Changed -= Refresh;
            _npc = null;
        }

        private void Refresh()
        {
            if (_npc == null || !_npc.CanBeFilled) return;

            FishSO species = _npc.Species;
            _title.text = _npc.Config.NpcName;
            _text.text = $"Choose the {species.DisplayName} to hand over.";
            _indices.Clear();
            _list.Begin();
            for (int i = 0; i < bucket.Count; i++)
            {
                FishCatch fishCatch = bucket.Get(i);
                if (fishCatch.Species != species) continue;

                _indices.Add(i);
                _list.Add($"{fishCatch.Describe()}   {Money.Format(_npc.RewardFor(fishCatch))}");
            }

            _list.End();
        }

        private void HandOver(int row)
        {
            int index = _indices[row];
            _npc.RequestHandOver(index, bucket.GetRecord(index));
            Close();
        }
    }
}

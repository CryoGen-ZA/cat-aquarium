using System.Collections.Generic;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Core.UI;
using CatQuarium.Player.Interaction;
using CatQuarium.Shop.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Environment.Npc
{
    /// The screen for talking to a fish-collecting townsperson: what they want, by when, and which fish to hand over.
    public class RequestPanel : InteractionPanel
    {
        [SerializeField] private PlayerFishBucket bucket;

        private readonly List<int> _indices = new List<int>();

        private RowList _list;
        private Label _title;
        private Label _text;
        private VisualElement _listHost;
        private CollectorVisitor _npc;

        protected override string PanelName => "requestPanel";

        private void OnEnable()
        {
            _listHost = Panel.Q("requestList");
            _listHost.Clear();
            _title = Panel.Q<Label>("requestTitle");
            _text = Panel.Q<Label>("requestText");
            _list = new RowList(_listHost, "Hand over", "No fish of that kind in your bucket");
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
                Refresh();
            }
        }

        /// Opens the conversation, unless another screen is open.
        public void Open(CollectorVisitor npc)
        {
            if (!TryOpenPanel()) return;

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
            if (_npc == null) return;

            _title.text = _npc.Config.NpcName;
            _indices.Clear();
            _list.Begin();
            bool open = _npc.CanBeFilled;
            _listHost.EnableInClassList("hidden", !open);
            if (!open)
            {
                _text.text = "I have everything I need for now. Come back another day.";
                _list.End();
                return;
            }

            FishSO species = _npc.Species;
            int left = FishRequestRules.DaysLeft(_npc.Today, _npc.DueDay);
            string when = left == 0 ? "by the end of today" : $"within {left} more day{(left == 1 ? string.Empty : "s")}";
            _text.text = $"I am after a {species.DisplayName}. Bring me one {when} (day {_npc.DueDay}) and I will pay "
                + $"{_npc.Config.RewardMultiplier:0.#} times what it is worth. A fine one pays more.";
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

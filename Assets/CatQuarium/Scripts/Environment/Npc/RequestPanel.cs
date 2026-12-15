using System.Collections.Generic;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Core.UI;
using CatQuarium.Player.Interaction;
using CatQuarium.Shop.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Environment.Npc
{
    /// The screen for talking to a fish-collecting townsperson: what they want, by when, taking it on, and which fish
    /// to hand over.
    public class RequestPanel : InteractionPanel
    {
        [SerializeField] private PlayerFishBucket bucket;

        private readonly List<int> _indices = new List<int>();

        private RowList _list;
        private Label _title;
        private Label _text;
        private VisualElement _listHost;
        private Button _accept;
        private bool _shownAccepted;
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
            _accept = Panel.Q<Button>("requestAccept");
            _accept.clicked += Accept;
            Hide();
        }

        private void OnDisable()
        {
            _list.Clicked -= HandOver;
            _accept.clicked -= Accept;
            Forget();
        }

        private void Update()
        {
            // The deadline may pass, or someone else may accept or fill the request.
            if (_npc != null && (!_npc.IsSpawned || !_npc.CanBeFilled || _npc.Accepted != _shownAccepted))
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
            _shownAccepted = _npc.Accepted;
            _accept.EnableInClassList("hidden", !open || _shownAccepted);
            if (!open)
            {
                _text.text = "I have everything I need for now. Come back another day.";
                _list.End();
                return;
            }

            FishSO species = _npc.Species;
            string pays = $"{_npc.Config.RewardMultiplier:0.#} times what it is worth. A fine one pays more.";
            if (!_shownAccepted)
            {
                int days = _npc.Config.DeadlineDays;
                _text.text = $"I am after a {species.DisplayName}. Accept, and I will come back for it in {days} "
                    + $"day{(days == 1 ? string.Empty : "s")} (day {_npc.Today + days}) and pay {pays}";
            }
            else if (_npc.Today < _npc.DueDay)
            {
                _text.text = $"I will be back on day {_npc.DueDay} for my {species.DisplayName}.";
            }
            else
            {
                _text.text = $"I have come for my {species.DisplayName}. Bring it before the day ends and I will pay {pays}";
            }

            for (int i = 0; i < bucket.Count; i++)
            {
                FishCatch fishCatch = bucket.Get(i);
                if (fishCatch.Species != species) continue;

                _indices.Add(i);
                _list.Add($"{fishCatch.Describe()}   {Money.Format(_npc.RewardFor(fishCatch))}");
            }

            _list.End();
        }

        private void Accept()
        {
            _npc.RequestAccept();
            Close();
        }

        private void HandOver(int row)
        {
            int index = _indices[row];
            _npc.RequestHandOver(index, bucket.GetRecord(index));
            Close();
        }
    }
}

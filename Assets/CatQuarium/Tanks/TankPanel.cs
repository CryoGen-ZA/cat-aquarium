using CatQuarium.Fishing;
using CatQuarium.Interaction;
using CatQuarium.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Tanks
{
    /// Screen for moving fish between your bucket and the tank you are looking at.
    public class TankPanel : InteractionPanel
    {
        [SerializeField] private PlayerFishBucket bucket;

        private Label _title;
        private Label _details;
        private RowList _bucketList;
        private RowList _tankList;
        private FishTank _tank;
        // Where the last button was used, so a gamepad stays there while the rows change under it.
        private RowList _usedList;
        private int _usedIndex;

        protected override string PanelName => "tankPanel";

        private void OnEnable()
        {
            _title = Panel.Q<Label>("tankTitle");
            _details = Panel.Q<Label>("tankDetails");
            _bucketList = CreateList("tankBucketList", "Add", "No fish in your bucket.");
            _tankList = CreateList("tankFishList", "Take", "No fish in this tank.");
            bucket.Changed += Refresh;
            _bucketList.Clicked += Deposit;
            _tankList.Clicked += Withdraw;
            Hide();
        }

        private void OnDisable()
        {
            bucket.Changed -= Refresh;
            _bucketList.Clicked -= Deposit;
            _tankList.Clicked -= Withdraw;
            Forget();
        }

        private RowList CreateList(string host, string caption, string emptyText)
        {
            VisualElement element = Panel.Q(host);
            element.Clear();
            return new RowList(element, caption, emptyText);
        }

        /// Shows a tank, unless another screen is open.
        public void Open(FishTank tank)
        {
            if (!TryOpenPanel()) return;

            _tank = tank;
            _tank.Changed += Refresh;
            _tank.Removed += Close;
            _usedList = _bucketList;
            _usedIndex = 0;
            Refresh();
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            Forget();
        }

        private void Forget()
        {
            if (_tank == null) return;

            _tank.Changed -= Refresh;
            _tank.Removed -= Close;
            _tank = null;
        }

        private void Refresh()
        {
            if (_tank == null) return;

            TankSO size = _tank.Tank;
            string water = _tank.Contents.Count == 0 ? "Empty"
                : _tank.Contents[0].Species.IsSaltwater ? "Salt water" : "Fresh water";
            _title.text = size.DisplayName;
            _details.text = $"{water}   Space {TankRules.UsedSpace(_tank.Contents)}/{size.Space}"
                + $"   Fish up to {size.MaxFishLengthCm:0} cm   Bucket {bucket.Count}/{bucket.Capacity}";

            _bucketList.Begin();
            for (int i = 0; i < bucket.Count; i++)
            {
                FishCatch fishCatch = bucket.Get(i);
                _bucketList.Add(fishCatch.Describe(), Describe(TankRules.Check(size, _tank.Contents, fishCatch)));
            }

            _bucketList.End();

            _tankList.Begin();
            for (int i = 0; i < _tank.Contents.Count; i++)
            {
                _tankList.Add(_tank.Contents[i].Describe(), bucket.IsFull ? "bucket full" : null);
            }

            _tankList.End();
            Reselect();
        }

        private void Reselect()
        {
            RowList other = _usedList == _bucketList ? _tankList : _bucketList;
            (_usedList.Count > 0 ? _usedList : other).Select(_usedIndex);
        }

        private static string Describe(TankRefusal refusal)
        {
            switch (refusal)
            {
                case TankRefusal.TooLong: return "too long";
                case TankRefusal.NoSpace: return "no space";
                case TankRefusal.WrongWater: return "wrong water";
                default: return null;
            }
        }

        private void Deposit(int index)
        {
            _usedList = _bucketList;
            _usedIndex = index;
            _tank.RequestDeposit(index, bucket.GetRecord(index));
        }

        private void Withdraw(int index)
        {
            _usedList = _tankList;
            _usedIndex = index;
            _tank.RequestWithdraw(index, _tank.GetRecord(index));
        }
    }
}

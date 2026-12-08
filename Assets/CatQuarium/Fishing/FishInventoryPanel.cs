using CatQuarium.Player;
using CatQuarium.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CatQuarium.Fishing
{
    /// Screen listing the carried fish, where they can be released.
    public class FishInventoryPanel : PlayerMenu
    {
        [SerializeField] private PlayerFishBucket bucket;
        [SerializeField] private InputActionReference toggle;
        private Label _title;
        private RowList _list;
        // Positions shift when a release arrives, so only one request is in flight at a time.
        private int _releasing = -1;

        protected override string PanelName => "inventoryPanel";

        private void OnEnable()
        {
            _title = Panel.Q<Label>("inventoryTitle");
            VisualElement host = Panel.Q("inventoryList");
            host.Clear();
            _list = new RowList(host, "Release", "No fish yet.");
            toggle.action.Enable();
            toggle.action.performed += OnToggle;
            bucket.Changed += OnBucketChanged;
            _list.Clicked += Release;
            Hide();
        }

        private void OnDisable()
        {
            toggle.action.performed -= OnToggle;
            bucket.Changed -= OnBucketChanged;
            _list.Clicked -= Release;
        }

        private void OnToggle(InputAction.CallbackContext context)
        {
            if (IsOpen)
            {
                Close();
            }
            else if (TryOpen())
            {
                Refresh();
                _list.Select(0);
            }
        }

        private void OnBucketChanged()
        {
            int released = _releasing;
            _releasing = -1;
            if (!IsOpen) return;

            Refresh();
            if (released >= 0)
            {
                _list.Select(released);
            }
        }

        private void Refresh()
        {
            _title.text = $"Bucket {bucket.Count}/{bucket.Capacity}";
            _list.Begin();
            for (int i = 0; i < bucket.Count; i++)
            {
                FishCatch fishCatch = bucket.Get(i);
                _list.Add($"{fishCatch.Describe()}   {fishCatch.Species.Water}");
            }

            _list.End();
        }

        private void Release(int index)
        {
            if (_releasing >= 0) return;

            _releasing = index;
            bucket.Release(index);
        }
    }
}

using System;
using System.Globalization;
using UnityEngine.UIElements;

namespace CatQuarium.Core.Save
{
    /// <summary>
    /// The save slots on the host screen. Anything that would lose a save asks for a second click.
    /// </summary>
    public class SaveSlotRows
    {
        private const string Confirm = "Sure?";

        private readonly SaveStore _store;
        private readonly Action<int, bool> _play;
        private readonly Row[] _rows = new Row[SaveStore.SlotCount];

        private Button _armed;
        private string _armedText;

        /// <param name="root">Holds elements named slot1Label, slot1Continue, slot1New, slot1Delete and so on.</param>
        /// <param name="store">Where the saves are.</param>
        /// <param name="play">Hosts a slot; the flag asks for a new game.</param>
        public SaveSlotRows(VisualElement root, SaveStore store, Action<int, bool> play)
        {
            _store = store;
            _play = play;
            for (int i = 0; i < _rows.Length; i++)
            {
                int slot = i + 1;
                Row row = new Row
                {
                    Label = root.Q<Label>($"slot{slot}Label"),
                    Continue = root.Q<Button>($"slot{slot}Continue"),
                    New = root.Q<Button>($"slot{slot}New"),
                    Delete = root.Q<Button>($"slot{slot}Delete")
                };
                row.Continue.clicked += () => _play(slot, false);
                row.New.clicked += () => OnNew(slot, row);
                row.Delete.clicked += () => OnDelete(slot, row);
                _rows[i] = row;
            }

            Refresh();
        }

        /// Matches the rows to the files.
        public void Refresh()
        {
            Disarm();
            for (int i = 0; i < _rows.Length; i++)
            {
                int slot = i + 1;
                Row row = _rows[i];
                SlotState state = _store.Read(slot, out SaveData data);
                row.State = state;
                row.Label.text = Describe(slot, state, data);
                row.Continue.EnableInClassList("invisible", state != SlotState.Used);
                row.New.EnableInClassList("invisible", state == SlotState.Unreadable);
                row.Delete.EnableInClassList("invisible", state == SlotState.Empty);
            }
        }

        /// The button most likely wanted: the first one that plays a slot, or null if no save can be read.
        public Button First()
        {
            foreach (Row row in _rows)
            {
                if (row.State == SlotState.Used) return row.Continue;
                if (row.State == SlotState.Empty) return row.New;
            }

            return null;
        }

        private static string Describe(int slot, SlotState state, SaveData data)
        {
            if (state == SlotState.Empty) return $"Slot {slot}: empty";
            if (state == SlotState.Unreadable) return $"Slot {slot}: cannot be read";

            string saved = DateTime.TryParse(data.savedAtUtc, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out DateTime time)
                ? time.ToLocalTime().ToString("d MMM HH:mm", CultureInfo.InvariantCulture)
                : "unknown";
            return $"Slot {slot}: day {data.day}, saved {saved}";
        }

        private void OnNew(int slot, Row row)
        {
            if (row.State == SlotState.Used && !Confirmed(row.New)) return;

            _play(slot, true);
        }

        private void OnDelete(int slot, Row row)
        {
            if (!Confirmed(row.Delete)) return;

            _store.Delete(slot);
            Refresh();
        }

        private bool Confirmed(Button button)
        {
            if (_armed == button)
            {
                Disarm();
                return true;
            }

            Disarm();
            _armed = button;
            _armedText = button.text;
            button.text = Confirm;
            return false;
        }

        private void Disarm()
        {
            if (_armed == null) return;

            _armed.text = _armedText;
            _armed = null;
        }

        private class Row
        {
            public Label Label;
            public Button Continue;
            public Button New;
            public Button Delete;
            public SlotState State;
        }
    }
}

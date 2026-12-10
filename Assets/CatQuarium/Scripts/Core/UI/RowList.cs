using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Core.UI
{
    /// A scrolling list of rows. Fill it with <see cref="Begin"/>, <see cref="Add"/> and <see cref="End"/>.
    public class RowList
    {
        private readonly ScrollView _scroll = new ScrollView(ScrollViewMode.Vertical);
        private readonly Label _empty;
        private readonly string _buttonCaption;
        private readonly List<ListRow> _rows = new List<ListRow>();
        private int _count;

        /// Raised with the position of the row whose button was used.
        public event Action<int> Clicked;

        /// Number of rows shown.
        public int Count => _count;

        /// A null button caption makes a list of plain lines, which cannot be selected.
        public RowList(VisualElement parent, string buttonCaption, string emptyText)
        {
            _buttonCaption = buttonCaption;
            _empty = new Label(emptyText);
            _empty.AddToClassList("row-list__empty");
            _scroll.AddToClassList("row-list");
            parent.Add(_empty);
            parent.Add(_scroll);
        }

        public void Begin()
        {
            _count = 0;
        }

        /// Adds a row. A refusal stops its button working and is shown beside the text.
        public void Add(string text, string refusal = null, Sprite icon = null)
        {
            if (_count == _rows.Count)
            {
                ListRow row = new ListRow(_buttonCaption, OnRowClicked);
                _scroll.Add(row.Element);
                _rows.Add(row);
            }

            _rows[_count].Show(text, _count, refusal, icon);
            _count++;
        }

        public void End()
        {
            for (int i = _count; i < _rows.Count; i++)
            {
                _rows[i].Element.AddToClassList("hidden");
            }

            _empty.EnableInClassList("hidden", _count > 0);
        }

        /// Focuses a button at or near a position, so a gamepad or keyboard can work the list.
        public void Select(int index)
        {
            if (_count == 0) return;

            Button button = _rows[Mathf.Clamp(index, 0, _count - 1)].Button;
            // Next update: a row or screen shown this frame cannot take focus yet.
            button.schedule.Execute(button.Focus);
        }

        private void OnRowClicked(int index)
        {
            Clicked?.Invoke(index);
        }
    }
}

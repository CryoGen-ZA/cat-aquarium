using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Core.UI
{
    /// Keeps edits separate from the last applied settings until the player chooses Apply.
    internal sealed class VideoSettingsPanel
    {
        private readonly GraphicsPresetsSO _catalog = Resources.Load<GraphicsPresetsSO>("GraphicsPresets");
        private readonly VideoRuntime _runtime;
        private readonly VideoOptions _defaults;
        private readonly ScrollView _scroll;
        private readonly Button _view;
        private bool _reserve;
        private VideoOptions _saved;
        private VideoOptions _edit;
        private Action _refresh;

        internal VideoSettingsPanel(VisualElement root, VideoRuntime runtime, Action close)
        {
            _runtime = runtime;
            List<Vector2Int> sizes = AvailableSizes();
            _defaults = new VideoOptions
            {
                quality = _catalog.Presets[0].quality,
                resolution = new Vector2Int(Screen.width, Screen.height)
            };
            _saved = VideoOptions.Load(_defaults, sizes);
            _runtime.Apply(_saved);

            _view = root.Q<Button>("previewButton");
            _view.clicked += () => ShowView(!_reserve);
            _scroll = root.Q<ScrollView>("options");
            _scroll.RegisterCallback<FocusInEvent>(evt =>
            {
                if (evt.target is VisualElement element && _scroll.contentContainer.Contains(element))
                {
                    _scroll.ScrollTo(element);
                }
            });

            VisualElement display = root.Q("displayRows");
            Choice(display, "resolution", "Resolution", sizes.Count, () => sizes.IndexOf(_edit.resolution),
                i => $"{sizes[i].x} × {sizes[i].y}", i => _edit.resolution = sizes[i]);
            int[] rates = VideoOptions.FrameRates;
            Choice(display, "fps", "Frame Rate Limit", rates.Length, () => Array.IndexOf(rates, _edit.fps),
                i => rates[i] == 0 ? "Unlimited" : $"{rates[i]} FPS", i => _edit.fps = rates[i]);
            Slider(display, "brightness", "Brightness", () => _edit.brightness, v => _edit.brightness = v);
            Slider(display, "contrast", "Contrast", () => _edit.contrast, v => _edit.contrast = v);

            VisualElement graphics = root.Q("graphicsRows");
            PresetChoice(graphics, "preset", "Preset", q => q, v => _edit.quality = v);
            Graphic(graphics, "scale", "Render Scale", q => q.scale, v => _edit.quality.scale = v, v => $"{v}%");
            PresetChoice(graphics, "shadows", "Shadows", q => q.Shadows, v => _edit.quality.Shadows = v);
            PresetChoice(graphics, "vegetation", "Vegetation View Distance", q => q.Vegetation,
                v => _edit.quality.Vegetation = v);
            Graphic(graphics, "lodBias", "Model Quality", q => q.lodBias,
                v => _edit.quality.lodBias = v, v => $"{v:0.##}×");
            Graphic(graphics, "occlusion", "Ambient Occlusion", q => q.occlusion,
                v => _edit.quality.occlusion = v, v => v.ToString());
            Choice(graphics, "clouds", "Clouds", 2, () => _edit.quality.cloudsDisabled ? 1 : 0,
                i => i == 0 ? "On" : "Off", i => _edit.quality.cloudsDisabled = i == 1);

            root.Q<Button>("defaultsButton").clicked += () =>
            {
                _edit = _defaults;
                Preview();
            };
            root.Q<Button>("applyButton").clicked += () =>
            {
                _runtime.Apply(_edit);
                _edit.Save();
                _saved = _edit;
                close();
            };
        }

        /// In game the player's own view shows the changes, so the menu camera's views are not offered.
        internal void Open(bool inGame)
        {
            _view.EnableInClassList("hidden", inGame);
            if (!inGame)
            {
                ShowView(false);
            }

            _edit = _saved;
            _refresh();
            _scroll.scrollOffset = Vector2.zero;
        }

        internal void Cancel()
        {
            _runtime.Preview(_saved);
        }

        internal void ShowTitleView() => _runtime.ShowView(_catalog.Title);

        private void ShowView(bool reserve)
        {
            _reserve = reserve;
            _view.text = reserve ? "View town" : "View reserve";
            _runtime.ShowView(reserve ? _catalog.Reserve : _catalog.Town);
        }

        private static List<Vector2Int> AvailableSizes()
        {
            // Monitors often report the same dimensions for several refresh rates.
            return Screen.resolutions.Select(r => new Vector2Int(r.width, r.height))
                .Where(s => s.x >= 1024 && s.y >= 720)
                .Append(new Vector2Int(Screen.width, Screen.height))
                .Distinct().OrderBy(s => s.x).ThenBy(s => s.y).ToList();
        }

        private void PresetChoice<T>(VisualElement group, string id, string title, Func<Fidelity, T> read,
            Action<T> write)
        {
            Choice(group, id, title, _catalog.Presets.Count, () => _catalog.Match(_edit.quality, read),
                i => i < 0 ? "Custom" : _catalog.Presets[i].name, i => write(read(_catalog.Presets[i].quality)));
        }

        private void Preview()
        {
            _refresh();
            _runtime.Preview(_edit);
        }

        private void Graphic<T>(VisualElement group, string id, string title, Func<Fidelity, T> read,
            Action<T> write, Func<T, string> format)
        {
            List<T> values = _catalog.Presets.Select(p => read(p.quality)).Append(read(_saved.quality))
                .Distinct().OrderBy(v => v).ToList();
            Choice(group, id, title, values.Count, () => values.IndexOf(read(_edit.quality)),
                i => format(values[i]), i => write(values[i]));
        }

        private static VisualElement Row(VisualElement group, string title)
        {
            var row = new VisualElement();
            row.AddToClassList("option");
            var label = new Label(title);
            label.AddToClassList("option-name");
            row.Add(label);
            group.Add(row);
            return row;
        }

        private void Choice(VisualElement group, string id, string title, int count, Func<int> index,
            Func<int, string> format, Action<int> set)
        {
            var choice = new VisualElement { name = id, focusable = true, tabIndex = 0 };
            choice.AddToClassList("choice");
            var value = new Label();
            void Move(int step)
            {
                int current = index();
                // Custom is a readout, not a sixth preset.
                if (current < 0 && step < 0)
                {
                    current = 0;
                }

                set((current + count + step) % count);
                choice.Focus();
                Preview();
            }

            choice.Add(new Button(() => Move(-1)) { text = "‹", name = id + "Previous", focusable = false });
            choice.Add(value);
            choice.Add(new Button(() => Move(1)) { text = "›", name = id + "Next", focusable = false });
            choice.RegisterCallback<NavigationMoveEvent>(evt =>
            {
                if (evt.direction == NavigationMoveEvent.Direction.Left)
                {
                    Move(-1);
                }
                else if (evt.direction == NavigationMoveEvent.Direction.Right)
                {
                    Move(1);
                }
                else return;

                evt.StopPropagation();
            });
            choice.RegisterCallback<NavigationSubmitEvent>(evt =>
            {
                Move(1);
                evt.StopPropagation();
            });
            Row(group, title).Add(choice);
            _refresh += () => value.text = format(index());
        }

        private void Slider(VisualElement group, string id, string title, Func<int> read, Action<int> write)
        {
            VisualElement row = Row(group, title);
            var slider = new SliderInt(-50, 50) { name = id };
            var value = new Label();
            value.AddToClassList("slider-value");
            row.Add(slider);
            row.Add(value);
            slider.RegisterValueChangedCallback(evt =>
            {
                write(evt.newValue);
                value.text = evt.newValue.ToString("+0;-0;0");
                _runtime.PreviewColour(_edit);
            });
            _refresh += () =>
            {
                slider.SetValueWithoutNotify(read());
                value.text = read().ToString("+0;-0;0");
            };
        }
    }
}

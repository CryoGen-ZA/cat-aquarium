using CatQuarium.Core.Controls;
using UnityEngine.UIElements;

namespace CatQuarium.Core.UI
{
    /// A label naming controls, such as "{Interact} to close", that follows the device in use.
    /// See <see cref="ControlNames"/> for what can be named.
    [UxmlElement]
    internal partial class PromptLabel : Label
    {
        private string _written = string.Empty;

        /// The text as written, before the controls are named.
        public override string text
        {
            get => _written;
            set
            {
                _written = value ?? string.Empty;
                Draw();
            }
        }

        /// The text as the player reads it.
        internal string Shown => base.text;

        public PromptLabel()
        {
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                ActiveDevice.Changed += Draw;
                Draw();
            });
            RegisterCallback<DetachFromPanelEvent>(_ => ActiveDevice.Changed -= Draw);
        }

        private void Draw()
        {
            base.text = ControlNames.Fill(_written, ActiveDevice.Pad);
        }
    }
}

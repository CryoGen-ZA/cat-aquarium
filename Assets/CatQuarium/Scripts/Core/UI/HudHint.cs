using UnityEngine.UIElements;

namespace CatQuarium.Core.UI
{
    /// Suppresses the whole prompt, including its coloured backing, when there is no action.
    [UxmlElement]
    internal partial class HudHint : PromptLabel
    {
        public override string text
        {
            get => base.text;
            set
            {
                base.text = value;
                EnableInClassList("hidden", string.IsNullOrEmpty(value));
            }
        }

        public HudHint()
        {
            AddToClassList("hidden");
        }
    }
}

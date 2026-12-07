using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Player
{
    /// Base for screens that take over the cursor. Only one can be open at a time.
    public abstract class PlayerMenu : MonoBehaviour
    {
        private const string HiddenClass = "hidden";

        [SerializeField] private FirstPersonController player;
        [SerializeField] private UIDocument document;

        protected bool IsOpen => Panel != null && !Panel.ClassListContains(HiddenClass);
        protected FirstPersonController Player => player;

        /// This screen's element in the document, null while the document is disabled.
        protected VisualElement Panel => document.rootVisualElement?.Q(PanelName);

        /// The name of this screen's element in the document.
        protected abstract string PanelName { get; }

        /// Opens the screen unless another one is open.
        protected bool TryOpen()
        {
            if (IsOpen || player.MenuOpen) return false;

            Panel.RemoveFromClassList(HiddenClass);
            player.MenuOpen = true;
            return true;
        }

        protected void Close()
        {
            if (!IsOpen) return;

            Hide();
            player.MenuOpen = false;
            OnClosed();
        }

        /// Called after <see cref="Close"/> has closed the screen.
        protected virtual void OnClosed()
        {
        }

        protected void Hide()
        {
            Panel?.AddToClassList(HiddenClass);
        }
    }
}

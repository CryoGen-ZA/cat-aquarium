using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CatQuarium.Player
{
    /// Base for screens that take over the cursor. Only one can be open at a time.
    public abstract class PlayerMenu : MonoBehaviour
    {
        private const string HiddenClass = "hidden";

        // Panel pixels a second for the stick pushed all the way.
        private const float ScrollSpeed = 1400f;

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
            if (Panel.ClassListContains("modal")) CoverHud(true);
            player.MenuOpen = true;
            player.Menu = this;
            return true;
        }

        protected void Close()
        {
            if (!IsOpen) return;

            Hide();
            if (Panel.ClassListContains("modal")) CoverHud(false);
            player.MenuOpen = false;
            player.Menu = null;
            OnClosed();
        }

        /// What the right stick scrolls: the list in use somewhere in here.
        protected virtual VisualElement Scrolled => Panel;

        /// The back button was pressed while this screen was open.
        public virtual void OnBack()
        {
            Close();
        }

        /// Moves the list in view with the right stick. Called every frame while this screen is open.
        public void ScrollWithStick()
        {
            float stick = Gamepad.current != null ? Gamepad.current.rightStick.y.ReadValue() : 0f;
            if (stick == 0f || Scrolled == null) return;

            ScrollView list = ListInView(Scrolled);
            if (list != null)
            {
                list.scrollOffset += Vector2.down * (stick * ScrollSpeed * Time.unscaledDeltaTime);
            }
        }

        /// Called after <see cref="Close"/> has closed the screen.
        protected virtual void OnClosed()
        {
        }

        /// Temporarily hides sibling prompts and counters while a menu owns the view.
        protected void CoverHud(bool cover)
        {
            VisualElement panel = Panel;
            if (panel?.parent == null) return;

            // A class of its own, leaving what each part hides alone.
            foreach (VisualElement part in panel.parent.Children())
            {
                if (part != panel)
                {
                    part.EnableInClassList("covered", cover);
                }
            }
        }

        protected void Hide()
        {
            Panel?.AddToClassList(HiddenClass);
        }

        // The list holding the selected button, or else the first with more to show.
        private static ScrollView ListInView(VisualElement root)
        {
            VisualElement focused = root.panel?.focusController.focusedElement as VisualElement;
            ScrollView holding = focused?.GetFirstAncestorOfType<ScrollView>();
            if (holding != null && root.Contains(holding) && CanScroll(holding)) return holding;

            return FirstScrollable(root);
        }

        private static ScrollView FirstScrollable(VisualElement element)
        {
            if (element.resolvedStyle.display == DisplayStyle.None) return null;
            if (element is ScrollView list && CanScroll(list)) return list;

            for (int i = 0; i < element.hierarchy.childCount; i++)
            {
                ScrollView found = FirstScrollable(element.hierarchy[i]);
                if (found != null) return found;
            }

            return null;
        }

        private static bool CanScroll(ScrollView list)
        {
            return list.verticalScroller.highValue > 0f;
        }
    }
}

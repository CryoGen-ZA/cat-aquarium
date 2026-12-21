using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace CatQuarium.Player
{
    /// A screen split into tabs, opened and closed by one action, with two more to step between the tabs.
    public abstract class TabbedMenu : PlayerMenu
    {
        [SerializeField] private InputActionReference toggle;
        [SerializeField] private InputActionReference previousTab;
        [SerializeField] private InputActionReference nextTab;

        private TabView _tabs;
        // Kept while the menu is closed, so it can reopen where it was left.
        private int _tab;
        // What opened the screen, until it is let go.
        private ButtonControl _opener;

        protected int CurrentTab => _tab;

        /// The name of the <see cref="TabView"/> in this screen's element.
        protected abstract string TabViewName { get; }

        protected abstract int TabCount { get; }

        protected virtual bool CanOpen => true;

        /// The tab shown when the screen opens: the one last used unless overridden.
        protected virtual int OpeningTab => _tab;

        protected virtual void OnEnable()
        {
            _tabs = Panel.Q<TabView>(TabViewName);
            SetUpTabs(_tabs);
            Panel.RegisterCallback<NavigationMoveEvent>(IgnoreOpener, TrickleDown.TrickleDown);
            _tabs.activeTabChanged += OnTabChanged;
            toggle.action.Enable();
            previousTab.action.Enable();
            nextTab.action.Enable();
            toggle.action.performed += OnToggle;
            previousTab.action.performed += OnPreviousTab;
            nextTab.action.performed += OnNextTab;
            Hide();
        }

        protected virtual void OnDisable()
        {
            _tabs.activeTabChanged -= OnTabChanged;
            Panel?.UnregisterCallback<NavigationMoveEvent>(IgnoreOpener, TrickleDown.TrickleDown);
            toggle.action.performed -= OnToggle;
            previousTab.action.performed -= OnPreviousTab;
            nextTab.action.performed -= OnNextTab;
        }

        /// Called on enable to find or create what the tabs hold.
        protected abstract void SetUpTabs(TabView tabs);

        /// Called after the screen has opened, before its tab is shown.
        protected abstract void OnOpened();

        /// Called when a tab comes into view on the open screen. May be called again for the tab already shown.
        protected abstract void OnTabShown(int tab);

        private void OnToggle(InputAction.CallbackContext context)
        {
            if (IsOpen)
            {
                // On an open screen the d-pad moves the selection.
                if (context.control.parent is DpadControl) return;

                Close();
            }
            else if (CanOpen && TryOpen())
            {
                _opener = context.control as ButtonControl;
                int tab = OpeningTab;
                OnOpened();
                _tab = tab;
                _tabs.selectedTabIndex = tab;
                OnTabShown(tab);
            }
        }

        // A press of the d-pad that opens the screen must not also move the selection on it.
        private void IgnoreOpener(NavigationMoveEvent e)
        {
            if (_opener == null) return;

            if (!_opener.isPressed)
            {
                _opener = null;
                return;
            }

            e.StopPropagation();
            ((VisualElement)e.target).focusController.IgnoreEvent(e);
        }

        private void OnPreviousTab(InputAction.CallbackContext context)
        {
            StepTab(-1);
        }

        private void OnNextTab(InputAction.CallbackContext context)
        {
            StepTab(1);
        }

        private void StepTab(int step)
        {
            if (!IsOpen) return;

            _tabs.selectedTabIndex = (_tab + step + TabCount) % TabCount;
        }

        private void OnTabChanged(Tab previous, Tab current)
        {
            _tab = _tabs.selectedTabIndex;
            if (IsOpen)
            {
                OnTabShown(_tab);
            }
        }
    }
}

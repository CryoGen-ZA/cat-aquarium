using UnityEngine;
using UnityEngine.InputSystem;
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
                Close();
            }
            else if (CanOpen && TryOpen())
            {
                int tab = OpeningTab;
                OnOpened();
                _tab = tab;
                _tabs.selectedTabIndex = tab;
                OnTabShown(tab);
            }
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

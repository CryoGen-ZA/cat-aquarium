using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Core.UI
{
    /// <summary>
    /// The text of one label in a document. Kept here because a document rebuilds its elements each time it is enabled,
    /// and has none to write to while disabled.
    /// </summary>
    public class DocumentLabel : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private string elementName;
        [SerializeField] private string text = string.Empty;

        public string Text
        {
            get => text;
            set
            {
                text = value;
                Apply();
            }
        }

        private void OnEnable()
        {
            Apply();
        }

        private void Apply()
        {
            VisualElement root = document.rootVisualElement;
            if (root == null) return;

            root.Q<Label>(elementName).text = text;
        }
    }
}

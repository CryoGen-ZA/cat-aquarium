using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Core.UI
{
    /// <summary>
    /// The text of one label in a document. Kept here because a document rebuilds its elements each time it is enabled,
    /// and has none to write to while disabled.
    /// </summary>
    [ExecuteAlways]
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
            // The editor can enable this component while the document is being imported.
            if (document == null || string.IsNullOrEmpty(elementName)) return;

            Label label = document.rootVisualElement?.Q<Label>(elementName);
            if (label != null)
            {
                label.text = text;
            }
            else if (Application.IsPlaying(gameObject) && document.isActiveAndEnabled)
            {
                Debug.LogError($"Missing label '{elementName}' in {document.name}.", this);
            }
        }
    }
}

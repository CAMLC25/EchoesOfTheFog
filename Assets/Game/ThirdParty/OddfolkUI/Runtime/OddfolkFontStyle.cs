using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    /// <summary>Applies the TextCore font stylesheet created by the scene generator.</summary>
    [DefaultExecutionOrder(5)]
    [RequireComponent(typeof(UIDocument))]
    public sealed class OddfolkFontStyle : MonoBehaviour
    {
        [SerializeField] private StyleSheet fontStyle;
        private VisualElement _root;
        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            if (fontStyle != null && !_root.styleSheets.Contains(fontStyle)) _root.styleSheets.Add(fontStyle);
        }
        private void OnDisable()
        {
            if (_root != null && fontStyle != null) _root.styleSheets.Remove(fontStyle);
            _root = null;
        }
    }
}

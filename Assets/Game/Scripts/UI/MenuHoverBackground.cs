using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EchoesOfTheFog.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class MenuHoverBackground : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private Graphic background;
        [SerializeField] private TMP_Text focusLabel;
        private Button button;

        private void Awake() => button = GetComponent<Button>();
        private void OnEnable() => SetVisible(false);
        private void OnDisable()
        {
            SetVisible(false);
            SetKeyboardFocus(false);
        }
        public void OnPointerEnter(PointerEventData eventData) => SetVisible(button.IsInteractable());
        public void OnPointerExit(PointerEventData eventData) => SetVisible(false);
        public void OnSelect(BaseEventData eventData) => SetKeyboardFocus(eventData is not PointerEventData && button.IsInteractable());
        public void OnDeselect(BaseEventData eventData) => SetKeyboardFocus(false);

        private void SetKeyboardFocus(bool focused)
        {
            if (focusLabel != null)
                focusLabel.fontStyle = focused ? focusLabel.fontStyle | FontStyles.Underline : focusLabel.fontStyle & ~FontStyles.Underline;
        }

        private void SetVisible(bool visible)
        {
            if (background != null) background.enabled = visible;
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EchoesOfTheFog.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class MenuButtonSound : MonoBehaviour, IPointerEnterHandler
    {
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip hover, click;
        private Button button;

        private void Awake() => button = GetComponent<Button>();
        private void OnEnable() => button.onClick.AddListener(PlayClick);
        private void OnDisable() => button.onClick.RemoveListener(PlayClick);

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button.IsInteractable()) source.PlayOneShot(hover, .24f);
        }

        private void PlayClick() => source.PlayOneShot(click, .48f);
    }
}

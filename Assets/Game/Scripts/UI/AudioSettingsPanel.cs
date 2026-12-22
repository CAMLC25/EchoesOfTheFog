using EchoesOfTheFog.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EchoesOfTheFog.UI
{
    public sealed class AudioSettingsPanel : MonoBehaviour
    {
        [SerializeField] private GameObject previousPanel;
        [SerializeField] private Button openButton, backButton;
        [SerializeField] private Slider[] sliders;
        [SerializeField] private TMP_Text[] values;

        public bool IsOpen => gameObject.activeSelf;

        public void Open()
        {
            for (int i = 0; i < sliders.Length; i++)
            {
                float value = GameAudioLevels.Get((AudioChannel)i);
                sliders[i].SetValueWithoutNotify(value);
                ShowValue(i, value);
            }
            previousPanel.SetActive(false);
            gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(sliders[0].gameObject);
        }

        public void Close()
        {
            PlayerPrefs.Save();
            gameObject.SetActive(false);
            previousPanel.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(openButton.gameObject);
        }

        private void Awake()
        {
            for (int i = 0; i < sliders.Length; i++)
            {
                int index = i;
                sliders[i].onValueChanged.AddListener(value =>
                {
                    GameAudioLevels.Set((AudioChannel)index, value);
                    ShowValue(index, value);
                });
            }
            backButton.onClick.AddListener(Close);
        }

        private void ShowValue(int index, float value) => values[index].text = $"{Mathf.RoundToInt(value * 100)}%";
    }
}

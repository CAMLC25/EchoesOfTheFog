using EchoesOfTheFog.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace EchoesOfTheFog.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject mainPanel, guidePanel;
        [SerializeField] private GameObject storyPanel;
        [SerializeField] private Button startButton, guideButton, backButton;
        [SerializeField] private Button continueButton;
        [FormerlySerializedAs("skipButton")]
        [SerializeField] private Button storyBackButton;
        [SerializeField] private Button checkpointButton;
        [SerializeField] private GameObject resetPanel;
        [SerializeField] private Button resetButton, cancelResetButton, confirmResetButton;
        [SerializeField] private TMP_Text startLabel, statusLabel;
        [SerializeField] private AudioSettingsPanel audioSettings;
        public bool IsStarting { get; private set; }
        public bool GuideVisible => guidePanel != null && guidePanel.activeSelf;
        public bool StoryVisible => storyPanel != null && storyPanel.activeSelf;

        private void Awake()
        {
            Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            mainPanel.SetActive(true); guidePanel.SetActive(false);
            if (storyPanel != null) storyPanel.SetActive(false);
            if (resetPanel != null) resetPanel.SetActive(false);
            RefreshProgress();
        }

        private void RefreshProgress()
        {
            int completed = CampaignProgress.CompletedLevels;
            if (resetButton != null) resetButton.interactable = completed > 0;
            if (checkpointButton != null)
            {
                checkpointButton.gameObject.SetActive(completed > 0);
                if (completed > 0)
                {
                    checkpointButton.transform.SetAsFirstSibling();
                    checkpointButton.GetComponentInChildren<TMP_Text>().text = completed == 1 ? "TIẾP TỤC" : "CHƠI LẠI";
                }
            }
            startLabel.text = completed == 0 ? "BẮT ĐẦU CHƠI" : "CHƠI MỚI";
            statusLabel.text = completed == 1 ? "Làng Blackwood · Bắt đầu màn" : completed == 2 ? "Đã hoàn thành" : "";
        }
        private void OnEnable()
        {
            startButton.onClick.AddListener(StartGame); guideButton.onClick.AddListener(OpenGuide); backButton.onClick.AddListener(CloseGuide);
            if (continueButton != null) continueButton.onClick.AddListener(EnterForest);
            if (storyBackButton != null) storyBackButton.onClick.AddListener(CloseStory);
            if (resetButton != null) resetButton.onClick.AddListener(OpenReset);
            if (cancelResetButton != null) cancelResetButton.onClick.AddListener(CancelReset);
            if (confirmResetButton != null) confirmResetButton.onClick.AddListener(ResetProgress);
        }
        private void Start() => Select(checkpointButton != null && checkpointButton.gameObject.activeSelf ? checkpointButton : startButton);
        private void OnDisable()
        {
            startButton.onClick.RemoveListener(StartGame); guideButton.onClick.RemoveListener(OpenGuide); backButton.onClick.RemoveListener(CloseGuide);
            if (continueButton != null) continueButton.onClick.RemoveListener(EnterForest);
            if (storyBackButton != null) storyBackButton.onClick.RemoveListener(CloseStory);
            if (resetButton != null) resetButton.onClick.RemoveListener(OpenReset);
            if (cancelResetButton != null) cancelResetButton.onClick.RemoveListener(CancelReset);
            if (confirmResetButton != null) confirmResetButton.onClick.RemoveListener(ResetProgress);
        }
        private void Update()
        {
            bool cancel = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
            if (cancel && audioSettings != null && audioSettings.IsOpen) audioSettings.Close();
            else if (cancel && resetPanel != null && resetPanel.activeSelf) CancelReset();
            else if (cancel && GuideVisible) CloseGuide();
            else if (cancel && StoryVisible) CloseStory();
        }
        public void OpenGuide()
        {
            if (IsStarting || StoryVisible) return;
            mainPanel.SetActive(false); guidePanel.SetActive(true); Select(backButton);
        }
        public void CloseGuide()
        {
            if (IsStarting) return;
            guidePanel.SetActive(false); mainPanel.SetActive(true); Select(guideButton);
        }
        private void OpenReset()
        {
            if (IsStarting || !GuideVisible || CampaignProgress.CompletedLevels == 0) return;
            guidePanel.SetActive(false);
            resetPanel.SetActive(true);
            Select(cancelResetButton);
        }

        private void CancelReset()
        {
            resetPanel.SetActive(false);
            guidePanel.SetActive(true);
            Select(resetButton);
        }

        private void ResetProgress()
        {
            if (!resetPanel.activeSelf) return;
            if (!CampaignProgress.Reset())
            {
                resetPanel.transform.Find("Card/Description").GetComponent<TMP_Text>().text =
                    "Chưa thể xóa mốc lưu. Vui lòng thử lại.";
                return;
            }
            resetPanel.SetActive(false);
            RefreshProgress();
            mainPanel.SetActive(true);
            Select(startButton);
        }
        public void StartGame()
        {
            if (IsStarting || GuideVisible || StoryVisible) return;
            if (storyPanel == null) { Debug.LogError("Main menu needs its story intro panel.", this); return; }
            mainPanel.SetActive(false); storyPanel.SetActive(true); Select(continueButton);
        }
        private void CloseStory()
        {
            if (IsStarting || !StoryVisible) return;
            storyPanel.SetActive(false);
            mainPanel.SetActive(true);
            Select(startButton);
        }
        public void EnterForest()
        {
            if (IsStarting || !StoryVisible) return;
            if (!Application.CanStreamedLevelBeLoaded(GameScenes.Forest))
            {
                CloseStory();
                statusLabel.text = "Không thể mở màn chơi. Vui lòng thử lại.";
                return;
            }
            IsStarting = true; startButton.interactable = false; guideButton.interactable = false;
            mainPanel.SetActive(false);
            storyPanel.SetActive(false);
            continueButton.interactable = false;
            if (storyBackButton != null) storyBackButton.interactable = false;
            continueButton.GetComponentInChildren<TMP_Text>().text = "ĐANG VÀO RỪNG…";
            startLabel.text = "ĐANG VÀO RỪNG…"; statusLabel.text = "";
            StartCoroutine(SceneLoadingScreen.Load(GameScenes.Forest, startLabel.font));
        }
        public void ResumeCheckpoint()
        {
            if (IsStarting || GuideVisible || StoryVisible || CampaignProgress.CompletedLevels == 0) return;
            string scene = CampaignProgress.ResumeScene;
            if (!Application.CanStreamedLevelBeLoaded(scene)) return;
            IsStarting = true;
            mainPanel.SetActive(false);
            StartCoroutine(SceneLoadingScreen.Load(scene, startLabel.font));
        }
        private static void Select(Button button)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
        public void QuitGame() => Application.Quit();
    }
}

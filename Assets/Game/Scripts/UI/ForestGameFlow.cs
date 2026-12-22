using System.Collections;
using EchoesOfTheFog.Core;
using EchoesOfTheFog.Mission;
using EchoesOfTheFog.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EchoesOfTheFog.UI
{
    public enum ForestPlayState { Playing, Paused, GameOver, Completed, Loading, Dying }

    public sealed class ForestGameFlow : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Health health;
        [SerializeField] private ForestMission mission;
        [SerializeField] private GameObject pausePanel, gameOverPanel;
        [SerializeField] private Button resumeButton, pauseRestartButton, pauseMenuButton, retryButton, deathMenuButton;
        [SerializeField] private GameObject leaveConfirmation;
        [SerializeField] private TMP_Text confirmationTitle, confirmCaption;
        [SerializeField] private Button cancelLeave, confirmLeave;
        [SerializeField] private Canvas[] gameplayCanvases;
        [SerializeField] private AudioSettingsPanel audioSettings;
        private PlayerPrototypeHUD prototypeHUD;
        private bool ownsPause, oldHUDEnabled;
        private float previousTimeScale;
        private Button previousSelection;
        private string pendingScene;
        public ForestPlayState State { get; private set; }

        private void Awake()
        {
            prototypeHUD = input.GetComponent<PlayerPrototypeHUD>();
            pausePanel.SetActive(false); gameOverPanel.SetActive(false);
            if (leaveConfirmation != null) leaveConfirmation.SetActive(false);
        }
        private void OnEnable()
        {
            input.PauseRequested += TogglePause; health.Died += OnDeath;
            if (mission != null) mission.ObjectiveChanged += OnObjective;
            resumeButton.onClick.AddListener(Resume); pauseRestartButton.onClick.AddListener(Restart);
            pauseMenuButton.onClick.AddListener(ReturnToMenu); retryButton.onClick.AddListener(Restart); deathMenuButton.onClick.AddListener(ReturnToMenu);
            if (cancelLeave != null) cancelLeave.onClick.AddListener(CancelLeave);
            if (confirmLeave != null) confirmLeave.onClick.AddListener(ConfirmLeave);
        }
        private void OnDisable()
        {
            input.PauseRequested -= TogglePause; health.Died -= OnDeath;
            if (mission != null) mission.ObjectiveChanged -= OnObjective;
            resumeButton.onClick.RemoveListener(Resume); pauseRestartButton.onClick.RemoveListener(Restart);
            pauseMenuButton.onClick.RemoveListener(ReturnToMenu); retryButton.onClick.RemoveListener(Restart); deathMenuButton.onClick.RemoveListener(ReturnToMenu);
            if (cancelLeave != null) cancelLeave.onClick.RemoveListener(CancelLeave);
            if (confirmLeave != null) confirmLeave.onClick.RemoveListener(ConfirmLeave);
            RestoreTime();
        }
        public void TogglePause()
        {
            if (State == ForestPlayState.Paused)
            {
                if (audioSettings != null && audioSettings.IsOpen) audioSettings.Close();
                else if (pendingScene != null) CancelLeave();
                else Resume();
            }
            else if (State == ForestPlayState.Playing && !health.IsDead && (mission == null || mission.Objective != ForestObjective.Completed))
            {
                State = ForestPlayState.Paused; Freeze(); SetGameplayVisible(false);
                pausePanel.SetActive(true); Select(resumeButton);
            }
        }
        public void Resume()
        {
            if (State != ForestPlayState.Paused || health.IsDead || pendingScene != null) return;
            State = ForestPlayState.Playing; pausePanel.SetActive(false); RestoreTime(); SetGameplayVisible(true);
            input.SetControlsEnabled(true); input.SetCursorCaptured(true); input.SuppressFireUntilRelease();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }
        private void OnDeath() => BeginDeath(health.GetComponentInChildren<Animator>(), "Dead");

        private void BeginDeath(Animator animator, string stateName)
        {
            if (State != ForestPlayState.Playing && State != ForestPlayState.Paused) return;
            State = ForestPlayState.Dying;
            pendingScene = null;
            if (leaveConfirmation != null) leaveConfirmation.SetActive(false);
            RestoreTime();
            input.SetControlsEnabled(false);
            pausePanel.SetActive(false);
            SetGameplayVisible(false);
            StartCoroutine(ShowGameOverAfterDeath(animator, Animator.StringToHash(stateName)));
        }

        private IEnumerator ShowGameOverAfterDeath(Animator animator, int stateHash)
        {
            float fallback = Time.unscaledTime + 1f;
            while (animator != null && animator.isActiveAndEnabled && Time.unscaledTime < fallback &&
                animator.GetCurrentAnimatorStateInfo(0).shortNameHash != stateHash)
                yield return null;

            if (animator != null && animator.isActiveAndEnabled)
            {
                var state = animator.GetCurrentAnimatorStateInfo(0);
                if (state.shortNameHash == stateHash)
                {
                    float duration = state.length / Mathf.Max(.05f, state.speed * state.speedMultiplier * animator.speed);
                    float deadline = Time.unscaledTime + duration + .5f;
                    while (animator != null && animator.isActiveAndEnabled && Time.unscaledTime < deadline)
                    {
                        state = animator.GetCurrentAnimatorStateInfo(0);
                        if (state.shortNameHash != stateHash || state.normalizedTime >= 1f) break;
                        yield return null;
                    }
                }
            }
            if (State != ForestPlayState.Dying) yield break;
            State = ForestPlayState.GameOver;
            Freeze();
            gameOverPanel.SetActive(true);
            Select(retryButton);
        }
        private void OnObjective(ForestObjective objective)
        {
            if (objective == ForestObjective.Completed) CompleteLevel();
        }
        public void CompleteLevel()
        {
            if (State != ForestPlayState.Playing) return;
            State = ForestPlayState.Completed;
            pausePanel.SetActive(false);
            gameOverPanel.SetActive(false);
            SetGameplayVisible(false);
            if (mission != null)
                foreach (var canvas in gameplayCanvases)
                    if (canvas != null && canvas.TryGetComponent<ForestMissionHUD>(out _))
                        canvas.enabled = true;
            Freeze();
        }
        private void Freeze()
        {
            if (!ownsPause)
            {
                previousTimeScale = Time.timeScale; ownsPause = true;
                oldHUDEnabled = prototypeHUD != null && prototypeHUD.enabled;
            }
            Time.timeScale = 0; input.SetControlsEnabled(false);
            if (prototypeHUD != null) prototypeHUD.enabled = false;
        }
        private void RestoreTime() { if (ownsPause) { Time.timeScale = previousTimeScale; ownsPause = false; } }
        private void SetGameplayVisible(bool visible)
        {
            foreach (var canvas in gameplayCanvases) if (canvas != null) canvas.enabled = visible;
            if (prototypeHUD != null) prototypeHUD.enabled = visible && oldHUDEnabled;
        }
        public void Restart() => RequestLeave(SceneManager.GetActiveScene().path, "CHƠI LẠI MÀN NÀY?", "CHƠI LẠI",
            "Tiến trình trong màn hiện tại sẽ mất. Bạn sẽ bắt đầu lại màn từ đầu.", pauseRestartButton);
        public void ContinueToVillage() { if (State == ForestPlayState.Completed) Load(GameScenes.Village); }
        public void FailEscort(VillageSurvivor survivor)
        {
            var card = gameOverPanel.transform.Find("Card");
            card.Find("Title").GetComponent<TMP_Text>().text = "NHIỆM VỤ THẤT BẠI";
            card.Find("Description").GetComponent<TMP_Text>().text =
                "Một người sống sót đã thiệt mạng. Bạn không thể đưa cả nhóm rời khỏi Blackwood.";
            BeginDeath(survivor.GetComponentInChildren<Animator>(), "Death");
        }
        public void ReturnToMenu() => RequestLeave(GameScenes.MainMenu, "VỀ MENU CHÍNH?", "VỀ MENU",
            "Tiến trình trong màn hiện tại sẽ mất. Các mốc chiến dịch đã hoàn thành vẫn được lưu.", pauseMenuButton);

        private void RequestLeave(string path, string title, string caption, string description, Button selected)
        {
            if (State != ForestPlayState.Paused || leaveConfirmation == null)
            {
                Load(path);
                return;
            }
            pendingScene = path;
            previousSelection = selected;
            confirmationTitle.text = title;
            confirmCaption.text = caption;
            leaveConfirmation.transform.Find("Card/Description").GetComponent<TMP_Text>().text = description;
            pausePanel.SetActive(false);
            leaveConfirmation.SetActive(true);
            Select(cancelLeave);
        }

        private void CancelLeave()
        {
            if (State != ForestPlayState.Paused || pendingScene == null) return;
            pendingScene = null;
            leaveConfirmation.SetActive(false);
            pausePanel.SetActive(true);
            Select(previousSelection);
        }

        private void ConfirmLeave()
        {
            if (State != ForestPlayState.Paused || pendingScene == null) return;
            string path = pendingScene;
            CancelLeave();
            Load(path);
        }
        private void Load(string path)
        {
            if (State == ForestPlayState.Playing || State == ForestPlayState.Dying || State == ForestPlayState.Loading || !Application.CanStreamedLevelBeLoaded(path)) return;
            State = ForestPlayState.Loading; input.SetControlsEnabled(false);
            foreach (var button in GetComponentsInChildren<Button>(true)) button.interactable = false;
            StartCoroutine(SceneLoadingScreen.Load(path, resumeButton.GetComponentInChildren<TMP_Text>(true).font));
        }
        private static void Select(Button button) { if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject); }
    }
}

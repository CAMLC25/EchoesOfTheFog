using System;
using UnityEngine;

namespace OddfolkUI
{
    /// <summary>
    /// Minimal integration example. Session values live only in this component's memory.
    /// Replace its start/load handlers with your own game systems before shipping.
    /// </summary>
    [DefaultExecutionOrder(20)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(OddfolkUIController))]
    public sealed class OddfolkIntegrationExample : MonoBehaviour
    {
        [Tooltip("Optional source owned exclusively by this example while enabled. Do not also route it through a volume mixer.")]
        [SerializeField] private AudioSource musicSource;
        private OddfolkUIController _ui;
        private AudioSource _registeredMusic;
        private bool _hasSession, _subscribed;
        private float _light = 75f;
        private int _seeds = 3;
        private Func<OddfolkLocale, string> _previousReturn, _previousQuit;
        public bool HasSession => _hasSession;
        public bool SessionPaused { get; private set; }

        private void OnEnable()
        {
            _ui = GetComponent<OddfolkUIController>();
            var demo = GetComponent<OddfolkDemoDriver>();
            if (demo != null && demo.enabled)
            {
                Debug.LogError("Oddfolk integration example: remove or disable OddfolkDemoDriver first. Only one component may own start/load requests.", this);
                enabled = false;
                return;
            }
            _subscribed = true;
            _ui.StartRequested.AddListener(StartSession);
            _ui.ContinueRequested.AddListener(ContinueSession);
            _ui.ReturnToTitleRequested.AddListener(ReturnToTitle);
            _ui.QuitRequested.AddListener(Quit);
            _ui.PauseChanged.AddListener(OnPauseChanged);
            _ui.SettingsApplied += OnSettingsApplied;
            _ui.SettingsPreviewChanged += OnSettingsApplied;
            _ui.ViewReady += BindView;
            _ui.ViewUnavailable += UnbindView;
            _previousReturn = _ui.ReturnToTitleMessageProvider;
            _previousQuit = _ui.QuitMessageProvider;
            _ui.ReturnToTitleMessageProvider = ReturnMessage;
            _ui.QuitMessageProvider = QuitMessage;
            if (_ui.IsReady) BindView();
        }

        private void OnDisable()
        {
            if (_ui == null || !_subscribed) return;
            _subscribed = false;
            _ui.StartRequested.RemoveListener(StartSession);
            _ui.ContinueRequested.RemoveListener(ContinueSession);
            _ui.ReturnToTitleRequested.RemoveListener(ReturnToTitle);
            _ui.QuitRequested.RemoveListener(Quit);
            _ui.PauseChanged.RemoveListener(OnPauseChanged);
            _ui.SettingsApplied -= OnSettingsApplied;
            _ui.SettingsPreviewChanged -= OnSettingsApplied;
            _ui.ViewReady -= BindView;
            _ui.ViewUnavailable -= UnbindView;
            if (_ui.ReturnToTitleMessageProvider == ReturnMessage) _ui.ReturnToTitleMessageProvider = _previousReturn;
            if (_ui.QuitMessageProvider == QuitMessage) _ui.QuitMessageProvider = _previousQuit;
            UnbindView();
            // The next owner must explicitly publish its own continue availability.
            _ui.SetSaveAvailable(false);
        }

        private void BindView()
        {
            UnbindView();
            _ui.SetDemoVisible(false);
            if (musicSource != null)
            {
                _ui.RegisterAudioSource(musicSource, OddfolkAudioChannel.Music);
                _registeredMusic = musicSource;
            }
            SessionPaused = !_ui.CanUseHud;
            RefreshView();
        }
        private void UnbindView()
        {
            if (_ui != null && _registeredMusic != null) _ui.UnregisterAudioSource(_registeredMusic);
            _registeredMusic = null;
            SessionPaused = true;
        }
        private void StartSession()
        {
            if (!_ui.IsReady) return;
            // Replace with your start operation. ShowGame only after it succeeds.
            _light = 75f;
            _seeds = 3;
            _hasSession = true;
            ContinueSession();
        }
        private void ContinueSession()
        {
            if (!_hasSession || !_ui.IsReady) return;
            // This resumes memory only; there is no disk read or production save backend.
            RefreshView();
            _ui.ShowGame();
            SessionPaused = false;
        }
        private void ReturnToTitle() => SessionPaused = true;
        private void OnPauseChanged(bool paused) => SessionPaused = paused || !_ui.CanUseHud;
        private void OnSettingsApplied(OddfolkSettings settings) => RefreshView();
        private void RefreshView()
        {
            if (_ui == null) return;
            _ui.SetSaveAvailable(_hasSession, _hasSession ? _ui.Text("sessionReady") : null);
            _ui.SetHud(_light, 100f, _seeds, _ui.Text("demoLocation"));
        }
        /// <summary>Call from your own game update/event. No timer, inventory mutation or save occurs here.</summary>
        public void PresentSession(float light, int seeds)
        {
            _light = float.IsNaN(light) || float.IsInfinity(light) ? 0f : Mathf.Clamp(light, 0f, 100f);
            _seeds = Mathf.Max(0, seeds);
            if (isActiveAndEnabled && _hasSession) RefreshView();
        }
        private string ReturnMessage(OddfolkLocale locale) => OddfolkLocalization.Get("demoReturnBody", locale);
        private string QuitMessage(OddfolkLocale locale) => OddfolkLocalization.Get(Application.isEditor ? "editorQuitBody" : "demoQuitBody", locale);
        private void Quit()
        {
            if (Application.isEditor) _ui.ShowNotice(OddfolkNotice.Localized("integration-editor-quit", OddfolkNoticeKind.Info, "editorQuit", _ui.PreviewSettings.locale, seconds: 5f));
            else Application.Quit();
        }
    }
}

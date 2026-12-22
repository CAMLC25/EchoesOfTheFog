using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    /// <summary>View/navigation controller. Game behavior belongs in your own systems.</summary>
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(UIDocument))]
    public sealed class OddfolkUIController : MonoBehaviour
    {
        [Header("Integration")]
        [Tooltip("Disable when your game owns pause through a pause manager. Listen to PauseChanged instead.")]
        [SerializeField] private bool managesTimeScale = true;
        [Tooltip("Also apply master and focus mute to the AudioListener. Registered sources always use their own full gain; disable this when a mixer owns global volume.")]
        [SerializeField] private bool managesMasterAudio = false;
        public bool ManagesMasterAudio => managesMasterAudio;
        [Header("Designer appearance (separate from player settings)")]
        [SerializeField] private OddfolkAppearanceProfile appearanceProfile;
        public OddfolkAppearanceProfile AppearanceProfile => appearanceProfile;
        private OddfolkAppearanceProfile _activeAppearanceProfile;
        [Header("Title artwork")]
        [Tooltip("Use the illustrated pastel backdrop on the title screen. Disable for the editable native Painter2D alternative; a missing texture also falls back automatically.")]
        [SerializeField] private bool useSceneBackdrop = true;
        [Header("Game requests: wire these to your game")]
        public UnityEvent StartRequested = new UnityEvent();
        public UnityEvent ContinueRequested = new UnityEvent();
        public UnityEvent ReturnToTitleRequested = new UnityEvent();
        public UnityEvent QuitRequested = new UnityEvent();
        public UnityEvent<bool> PauseChanged = new UnityEvent<bool>();
        public event Action<OddfolkSettings> SettingsApplied;
        /// <summary>Presentation only: an unsaved preview changed or was rolled back. Never save from this event.</summary>
        public event Action<OddfolkSettings> SettingsPreviewChanged;
        public event Action ViewReady;
        public event Action ViewUnavailable;
        public Func<OddfolkLocale, string> ReturnToTitleMessageProvider { get; set; }
        /// <summary>Opt in when the host discards progress on return. The sample keeps its session.</summary>
        public bool ReturnToTitleIsDestructive { get; set; }
        public Func<OddfolkLocale, string> QuitMessageProvider { get; set; }
        public OddfolkSettings CurrentSettings { get; private set; }
        public bool IsReady => _initialized && _root != null && isActiveAndEnabled;
        public bool UsesExplorationHud => _explorationHud != null;
        public bool CanUseHud => IsReady && _screen == ScreenState.Playing && !_settingsOpen && !_modalOpen;
        public bool IsPaused => IsReady && _screen == ScreenState.Paused;
        public OddfolkSettings PreviewSettings => IsReady && _settingsOpen ? ReadDraft() : CurrentSettings;
        public float PreviewVolume => PreviewSettings.masterVolume;
        public bool IsAudioPreviewPlaying => _previewSource != null && _previewSource.isPlaying;
        public float AudioPreviewGain => _previewSource != null ? _previewSource.volume : 0f;
        public bool IsSettingsOpen => IsReady && _settingsOpen;
        public bool IsApplicationFocused => _applicationFocused;
        public float PreviewGain(OddfolkAudioChannel channel) => PreviewSettings.EffectiveGain(channel, _applicationFocused);
        public void RegisterAudioSource(AudioSource source, OddfolkAudioChannel channel)
        {
            if (!IsReady) throw new InvalidOperationException("Register game audio after ViewReady, and register again after each re-enable.");
            _audioRouting.Register(source, channel);
        }
        public void RegisterAudioSource(AudioSource source, OddfolkAudioChannel channel, float baseVolume)
        {
            if (!IsReady) throw new InvalidOperationException("Register game audio after ViewReady, and register again after each re-enable.");
            _audioRouting.Register(source, channel, baseVolume);
        }
        public bool UnregisterAudioSource(AudioSource source) => _audioRouting.Unregister(source);

        private enum ScreenState { Title, Playing, Paused }
        private ScreenState _screen;
        public OddfolkNotice ActiveNotice => _notices.Current;
        public bool IsNoticeDeferred => _notices.Current != null && _notices.IsDeferred;
        private const string SettingsNoticeId = "settings-storage";
        private readonly OddfolkNoticeState _notices = new OddfolkNoticeState();
        private VisualElement _noticeView, _noticeDefaultHost, _noticeReturnFocus;
        private ScrollView _noticeMessageScroll;
        private Button _noticeAction, _noticeDismiss;
        private Action _noticeActionClick, _noticeDismissClick;
        private IVisualElementScheduledItem _noticeLayoutUpdate;
        private bool _settingsSavePending;
        // A private write seam allows failure-path tests without corrupting PlayerPrefs or adding a game-save API.
        private Action<OddfolkSettings> _saveSettings = settings => settings.Save();
        private VisualElement _root, _body, _menu, _game, _pause, _settings, _modal, _demoPanel;
        private Slider _volume, _musicVolume, _effectsVolume, _interfaceVolume;
        private SliderInt _textSize;
        private RadioButtonGroup _language, _skin;
        private Toggle _contrast, _motion, _muteUnfocused;
        private Label _noticeTitle, _noticeMessage, _volumeValue, _musicVolumeValue, _effectsVolumeValue, _interfaceVolumeValue, _textSizeValue, _settingsHint;
        private Button _continueButton, _modalCancel, _modalConfirm, _applyButton;
        private OddfolkIllustration _illustration;
        private Image _sceneBackdrop;
        private Texture2D _titleBackdrop, _settingsBackdrop, _hudBackdrop;
        private OddfolkGlassBackdrop _menuGlass;
        private bool _hasSceneBackdrop;
        private OddfolkControlStyling _controlStyling;
        private readonly List<KeyValuePair<Button, Action>> _clicks = new List<KeyValuePair<Button, Action>>();
        private bool _initialized, _writingDraft, _settingsOpen, _modalOpen, _hasSave, _ownsPause, _pauseSignaled;
        private OddfolkSettings _presentedSettings;
        private bool _hasPresentedSettings;
        private float _previousTimeScale;
        private int _backFrame = -1, _focusVersion;
        private string _saveDescription, _hudLocation;
        private float _hudLight = 75, _hudMaximum = 100;
        private int _hudSeeds = 3;
        private OddfolkHudState _explorationHud;
        private bool _demoVisible;
        private VisualElement _settingsReturnFocus, _pauseReturnFocus, _modalReturnFocus;
        private Action _confirmed;
        private IVisualElementScheduledItem _pendingFocus;
        private VisualElement _enteringWindow;
        private double _windowEnterStarted;
        private StyleFloat _windowOpacityBeforeEnter;
        private const float WindowEnterSeconds = .14f;
        private readonly OddfolkAudioRouting _audioRouting = new OddfolkAudioRouting();
        private readonly Dictionary<OddfolkAudioChannel, AudioClip> _sampleClips = new Dictionary<OddfolkAudioChannel, AudioClip>();
        private AudioSource _previewSource;
        private OddfolkAudioChannel _previewChannel;
        private bool _applicationFocused = true, _ownsListenerVolume;
        private float _previousListenerVolume, _lastListenerVolume;

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement.Q("oddRoot");
            if (_root == null)
            {
                Debug.LogError("Oddfolk UI: assign Oddfolk.uxml to the UIDocument before enabling this controller.", this);
                enabled = false;
                return;
            }
            _root.SetEnabled(true);
            _activeAppearanceProfile = appearanceProfile;
            _activeAppearanceProfile?.ApplyTo(_root);
            _body = Require<VisualElement>("appBody");
            _menu = Require<VisualElement>("menuScreen");
            if (_menu is ScrollView menuScroll)
            {
                menuScroll.contentViewport.RegisterCallback<GeometryChangedEvent>(OnMenuViewportGeometryChanged);
                menuScroll.verticalScroller.valueChanged += OnMenuScrollChanged;
            }
            _game = Require<VisualElement>("gameScreen");
            _pause = Require<VisualElement>("pauseLayer");
            _settings = Require<VisualElement>("settingsLayer");
            _modal = Require<VisualElement>("modalLayer");
            _demoPanel = Require<VisualElement>("demoPanel");
            _volume = Require<Slider>("volumeSlider");
            _musicVolume = Require<Slider>("musicVolumeSlider");
            _effectsVolume = Require<Slider>("effectsVolumeSlider");
            _interfaceVolume = Require<Slider>("interfaceVolumeSlider");
            _muteUnfocused = Require<Toggle>("muteUnfocusedToggle");
            _textSize = Require<SliderInt>("textSizeSlider");
            _language = Require<RadioButtonGroup>("languageGroup");
            _language.choices = OddfolkLocales.DisplayNames();
            _skin = Require<RadioButtonGroup>("skinGroup");
            _contrast = Require<Toggle>("contrastToggle");
            _motion = Require<Toggle>("motionToggle");
            _volumeValue = Require<Label>("volumeValue");
            _musicVolumeValue = Require<Label>("musicVolumeValue");
            _effectsVolumeValue = Require<Label>("effectsVolumeValue");
            _interfaceVolumeValue = Require<Label>("interfaceVolumeValue");
            _textSizeValue = Require<Label>("textSizeValue");
            _settingsHint = Require<Label>("settingsHint");
            _noticeView = Require<VisualElement>("noticeView");
            _noticeDefaultHost = Require<VisualElement>("noticeDefaultHost");
            _noticeTitle = Require<Label>("noticeTitle");
            _noticeMessage = Require<Label>("noticeMessage");
            _noticeMessageScroll = Require<ScrollView>("noticeMessageScroll");
            _noticeMessage.RegisterCallback<GeometryChangedEvent>(OnNoticeMessageGeometryChanged);
            // The uncapped title changes size after font styles resolve, even when
            // the body still has its previously measured minimum height.
            _noticeTitle.RegisterCallback<GeometryChangedEvent>(OnNoticeMessageGeometryChanged);
            _noticeMessageScroll.contentViewport.RegisterCallback<GeometryChangedEvent>(OnNoticeMessageGeometryChanged);
            _noticeMessageScroll.RegisterCallback<KeyDownEvent>(OnNoticeMessageKeyDown, TrickleDown.TrickleDown);
            _noticeMessageScroll.RegisterCallback<NavigationMoveEvent>(OnNoticeMessageMove, TrickleDown.TrickleDown);
            _noticeAction = Require<Button>("noticeActionButton");
            _noticeDismiss = Require<Button>("noticeDismissButton");
            _continueButton = Require<Button>("continueButton");
            _applyButton = Require<Button>("applyButton");
            _modalCancel = Require<Button>("modalCancelButton");
            _modalConfirm = Require<Button>("modalConfirmButton");
            _sceneBackdrop = Require<Image>("sceneBackdrop");
            _sceneBackdrop.image = useSceneBackdrop ? Resources.Load<Texture2D>("OddfolkUI/Painted/ApprovedLanternBackground") : null;
            if (useSceneBackdrop && !_sceneBackdrop.image)
                _sceneBackdrop.image = Resources.Load<Texture2D>("OddfolkUI/LastLightPastelScene");
            _settingsBackdrop = _sceneBackdrop.image as Texture2D;
            _titleBackdrop = useSceneBackdrop ? Resources.Load<Texture2D>("OddfolkUI/Painted/ApprovedMenuBackground") : null;
            if (!_titleBackdrop) _titleBackdrop = _settingsBackdrop;
            _sceneBackdrop.image = _titleBackdrop;
            _hudBackdrop = useSceneBackdrop ? Resources.Load<Texture2D>("OddfolkUI/Painted/ApprovedHudBackground") : null;
            if (useSceneBackdrop && appearanceProfile != null)
            {
                if (appearanceProfile.titleBackground != null) _titleBackdrop = appearanceProfile.titleBackground;
                if (appearanceProfile.settingsBackground != null) _settingsBackdrop = appearanceProfile.settingsBackground;
                if (appearanceProfile.hudBackground != null) _hudBackdrop = appearanceProfile.hudBackground;
                _sceneBackdrop.image = _titleBackdrop;
            }
            _sceneBackdrop.scaleMode = ScaleMode.ScaleAndCrop;
            _menuGlass = new OddfolkGlassBackdrop(_sceneBackdrop, Require<VisualElement>("menuCard"));
            LoadToolImage("lanternToolImage", "OddfolkUI/LanternTool");
            LoadToolImage("keyToolImage", "OddfolkUI/OldKeyTool");
            LoadToolImage("seedsToolImage", "OddfolkUI/SeedPouchTool");
            _hasSceneBackdrop = _sceneBackdrop.image != null;
            _root.EnableInClassList("has-scene-backdrop", _hasSceneBackdrop);
            var art = Require<VisualElement>("artHost");
            art.Clear();
            _illustration = new OddfolkIllustration();
            _illustration.AddToClassList("illustration");
            art.Add(_illustration);

            Bind("startButton", () =>
            {
                if (_hasSave) ShowConfirmation(Text("newTitle"), Text("newBody"), Text("newAction"), () => StartRequested.Invoke());
                else StartRequested.Invoke();
            });
            Bind("continueButton", () => { if (_hasSave) ContinueRequested.Invoke(); });
            Bind("menuSettingsButton", OpenSettings);
            Bind("pauseSettingsButton", OpenSettings);
            Bind("pauseButton", Pause);
            Bind("resumeButton", Resume);
            Bind("quitButton", () => ShowConfirmation(Text("quitTitle"),
                QuitMessageProvider?.Invoke(CurrentSettings.locale) ?? Text("quitBody"), Text("quitAction"), () => QuitRequested.Invoke()));
            Bind("returnButton", () => ShowConfirmation(Text("returnTitle"),
                ReturnToTitleMessageProvider?.Invoke(CurrentSettings.locale) ?? Text("returnBody"), Text("returnAction"), () =>
                {
                    ShowTitle();
                    ReturnToTitleRequested.Invoke();
                }, ReturnToTitleIsDestructive));
            Bind("applyButton", ApplyDraft);
            Bind("cancelSettingsButton", CloseSettings);
            Bind("closeSettingsButton", CloseSettings);
            Bind("audioTabButton", () => SelectSettingsTab(0));
            Bind("displayTabButton", () => SelectSettingsTab(1));
            Bind("accessibilityTabButton", () => SelectSettingsTab(2));
            Bind("defaultsButton", () => WriteDraft(OddfolkSettings.Defaults));
            Bind("musicSampleButton", () => PlayAudioSample(OddfolkAudioChannel.Music));
            Bind("effectsSampleButton", () => PlayAudioSample(OddfolkAudioChannel.SoundEffects));
            Bind("interfaceSampleButton", () => PlayAudioSample(OddfolkAudioChannel.Interface));
            Bind("modalCancelButton", CloseModal);
            Bind("modalConfirmButton", AcceptModal);
            _volume.RegisterValueChangedCallback(OnVolumeChanged);
            _musicVolume.RegisterValueChangedCallback(OnVolumeChanged);
            _effectsVolume.RegisterValueChangedCallback(OnVolumeChanged);
            _interfaceVolume.RegisterValueChangedCallback(OnVolumeChanged);
            _muteUnfocused.RegisterValueChangedCallback(OnToggleChanged);
            _textSize.RegisterValueChangedCallback(OnSelectionChanged);
            _language.RegisterValueChangedCallback(OnSelectionChanged);
            _skin.RegisterValueChangedCallback(OnSelectionChanged);
            _contrast.RegisterValueChangedCallback(OnToggleChanged);
            _motion.RegisterValueChangedCallback(OnToggleChanged);
            _root.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _root.RegisterCallback<NavigationCancelEvent>(OnNavigationCancel);
            _root.RegisterCallback<FocusInEvent>(OnFocusIn);
            _root.RegisterCallback<FocusOutEvent>(OnFocusOut);
            // A failed save still committed these values for this live owner. Rebuilding its view
            // must not replace that session commit with older or partially written preferences.
            if (!_settingsSavePending) CurrentSettings = OddfolkSettings.Load();
            _applicationFocused = Application.isFocused;
            CreateAudioPreview();
            _settingsOpen = _modalOpen = false;
            _backFrame = -1;
            _notices.Reset();
            _noticeLayoutUpdate?.Pause();
            _noticeLayoutUpdate = null;
            Hide(_noticeView, true);
            _initialized = true;
            OddfolkLocalization.CatalogChanged += RefreshCatalog;
            ApplySettings();
            ShowTitle();
            if (_settingsSavePending) ShowSettingsSaveResult(false);
            SettingsApplied?.Invoke(CurrentSettings);
            if (IsReady) ViewReady?.Invoke();
        }

        private void OnDisable()
        {
            EndWindowEnter();
            OddfolkLocalization.CatalogChanged -= RefreshCatalog;
            var discardPreview = _settingsOpen && !ReadDraft().HasSameValues(CurrentSettings);
            _settingsOpen = false;
            _initialized = false;
            if (discardPreview) SettingsPreviewChanged?.Invoke(CurrentSettings);
            _hasPresentedSettings = false;
            ClearNoticeBindings();
            _notices.Reset();
            _noticeReturnFocus = null;
            if (_noticeView != null) { Hide(_noticeView, true); _noticeView.SetEnabled(false); }
            if (_noticeDefaultHost != null) Hide(_noticeDefaultHost, true);
            if (_menu is ScrollView menuScroll)
            {
                menuScroll.contentViewport.UnregisterCallback<GeometryChangedEvent>(OnMenuViewportGeometryChanged);
                menuScroll.verticalScroller.valueChanged -= OnMenuScrollChanged;
            }
            _noticeMessage?.UnregisterCallback<GeometryChangedEvent>(OnNoticeMessageGeometryChanged);
            _noticeTitle?.UnregisterCallback<GeometryChangedEvent>(OnNoticeMessageGeometryChanged);
            _noticeMessageScroll?.contentViewport.UnregisterCallback<GeometryChangedEvent>(OnNoticeMessageGeometryChanged);
            _noticeMessageScroll?.UnregisterCallback<KeyDownEvent>(OnNoticeMessageKeyDown, TrickleDown.TrickleDown);
            _noticeMessageScroll?.UnregisterCallback<NavigationMoveEvent>(OnNoticeMessageMove, TrickleDown.TrickleDown);
            _controlStyling?.Dispose();
            _controlStyling = null;
            _activeAppearanceProfile?.RemoveFrom(_root);
            _activeAppearanceProfile = null;
            _menuGlass?.Dispose();
            _menuGlass = null;
            DestroyAudioPreview();
            _audioRouting.ReleaseAll();
            if (_ownsListenerVolume && Mathf.Approximately(AudioListener.volume, _lastListenerVolume))
                AudioListener.volume = _previousListenerVolume;
            _ownsListenerVolume = false;
            CancelPendingFocus();
            _root?.SetEnabled(false);
            _screen = ScreenState.Title;
            _settingsOpen = _modalOpen = false;
            RefreshOverlayBlur();
            _confirmed = null;
            _settingsReturnFocus = _pauseReturnFocus = _modalReturnFocus = null;
            foreach (var pair in _clicks) pair.Key.clicked -= pair.Value;
            _clicks.Clear();
            _root?.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _root?.UnregisterCallback<NavigationCancelEvent>(OnNavigationCancel);
            _root?.UnregisterCallback<FocusInEvent>(OnFocusIn);
            _root?.UnregisterCallback<FocusOutEvent>(OnFocusOut);
            _volume?.UnregisterValueChangedCallback(OnVolumeChanged);
            _musicVolume?.UnregisterValueChangedCallback(OnVolumeChanged);
            _effectsVolume?.UnregisterValueChangedCallback(OnVolumeChanged);
            _interfaceVolume?.UnregisterValueChangedCallback(OnVolumeChanged);
            _muteUnfocused?.UnregisterValueChangedCallback(OnToggleChanged);
            _textSize?.UnregisterValueChangedCallback(OnSelectionChanged);
            _language?.UnregisterValueChangedCallback(OnSelectionChanged);
            _skin?.UnregisterValueChangedCallback(OnSelectionChanged);
            _contrast?.UnregisterValueChangedCallback(OnToggleChanged);
            _motion?.UnregisterValueChangedCallback(OnToggleChanged);
            _illustration?.StopAnimation();
            _root = null;
            try { ViewUnavailable?.Invoke(); }
            finally { ReleasePause(); }
        }

        private void Update()
        {
            if (!IsReady) return;
            UpdateWindowEnter();
            if (_previewSource != null && _previewSource.isPlaying) _previewSource.volume = PreviewGain(_previewChannel);
            _notices.SetExpiryPaused(NoticeHasFocus(), Time.unscaledTime);
            if (_notices.Current != null && !_notices.Current.IsPersistent && !_notices.IsExpiryPaused)
            {
                var restore = NoticeHasFocus();
                if (_notices.Tick(Time.unscaledTime)) FinishNoticeDismissal(restore);
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            _applicationFocused = focused;
            if (!IsReady) return;
            ApplyAudioSettings();
            if (_previewSource != null) _previewSource.volume = PreviewGain(_previewChannel);
        }
        private void ApplyAudioSettings()
        {
            var settings = PreviewSettings;
            _audioRouting.ApplySettings(settings, _applicationFocused);
            if (!managesMasterAudio) return;
            if (!_ownsListenerVolume)
            {
                _previousListenerVolume = AudioListener.volume;
                _ownsListenerVolume = true;
            }
            _lastListenerVolume = settings.masterVolume * (settings.muteUnfocused && !_applicationFocused ? 0f : 1f);
            AudioListener.volume = _lastListenerVolume;
        }
        private void CreateAudioPreview()
        {
            var host = new GameObject("Oddfolk settings audio preview");
            host.transform.SetParent(transform, false);
            _previewSource = host.AddComponent<AudioSource>();
            _previewSource.playOnAwake = false;
            _previewSource.spatialBlend = 0f;
            _previewSource.ignoreListenerVolume = true;
            _previewSource.ignoreListenerPause = true;
            foreach (OddfolkAudioChannel channel in Enum.GetValues(typeof(OddfolkAudioChannel)))
                _sampleClips.Add(channel, OddfolkAudioSamples.Create(channel));
        }
        public void PlayAudioSample(OddfolkAudioChannel channel)
        {
            if (!IsReady || !_settingsOpen || _modalOpen || _previewSource == null) return;
            if (!_sampleClips.TryGetValue(channel, out var clip)) throw new ArgumentOutOfRangeException(nameof(channel));
            StopAudioPreview();
            _previewChannel = channel;
            _previewSource.volume = PreviewGain(channel);
            if (_previewSource.volume <= 0f) { ShowToast(Text("muted")); return; }
            _previewSource.clip = clip;
            _previewSource.Play();
        }
        public void StopAudioPreview()
        {
            if (_previewSource == null) return;
            _previewSource.Stop();
            _previewSource.clip = null;
        }
        private void DestroyAudioPreview()
        {
            StopAudioPreview();
            if (_previewSource != null) Destroy(_previewSource.gameObject);
            _previewSource = null;
            foreach (var clip in _sampleClips.Values) if (clip != null) Destroy(clip);
            _sampleClips.Clear();
        }

        public string Text(string key) => OddfolkLocalization.Get(key, PreviewSettings.locale);
        public void ShowTitle()
        {
            if (!IsReady) return;
            _screen = ScreenState.Title;
            DismissOverlays();
            RefreshScreens();
            FocusLater(_hasSave ? _continueButton : Require<Button>("startButton"));
            ReleasePause();
        }
        /// <summary>Call after your game successfully starts or loads.</summary>
        public void ShowGame()
        {
            if (!IsReady) return;
            _screen = ScreenState.Playing;
            DismissOverlays();
            RefreshScreens();
            FocusLater(Require<Button>("pauseButton"));
            ReleasePause();
        }
        /// <summary>A custom description is caller-localized; null hides the optional status line.</summary>
        public void SetSaveAvailable(bool available, string description = null)
        {
            _hasSave = available;
            _saveDescription = description;
            if (!IsReady) return;
            _continueButton.SetEnabled(available);
            Hide(_continueButton, !available);
            _continueButton.EnableInClassList("primary", available);
            Require<Button>("startButton").EnableInClassList("primary", !available);
            Require<Label>("saveHint").text = available ? description ?? string.Empty : string.Empty;
            Hide(Require<Label>("saveHint"), !available || string.IsNullOrWhiteSpace(description));
            _controlStyling?.Refresh();
        }
        /// <summary>Show caller-owned generic values; clears the optional exploration model and its sample surfaces.</summary>
        public void SetHud(float light, float maximumLight, int seeds, string location)
        {
            _explorationHud = null;
            SetHudValues(light, maximumLight, seeds, location);
        }
        private void SetHudValues(float light, float maximumLight, int seeds, string location)
        {
            _hudMaximum = float.IsNaN(maximumLight) || float.IsInfinity(maximumLight) ? 100 : Mathf.Max(1, maximumLight);
            _hudLight = float.IsNaN(light) || float.IsInfinity(light) ? 0 : Mathf.Clamp(light, 0, _hudMaximum);
            _hudSeeds = Mathf.Max(0, seeds);
            _hudLocation = location;
            if (IsReady) RefreshHud();
        }
        private void LoadToolImage(string name, string resource)
        {
            var image = Require<Image>(name);
            image.image = Resources.Load<Texture2D>(resource);
            image.scaleMode = ScaleMode.ScaleToFit;
        }
        /// <summary>Optional exploration view. The immutable model belongs to the caller, not to the UI.</summary>
        public void SetExplorationHud(OddfolkHudState state, string location = null)
        {
            _explorationHud = state ?? OddfolkHudState.Initial;
            SetHudValues(_explorationHud.Light, 100, _explorationHud.Seeds, location);
        }
        private void RefreshHud()
        {
            var progress = Require<ProgressBar>("lightProgress");
            progress.highValue = _hudMaximum;
            progress.value = _hudLight;
            var light = OddfolkLocalization.Format("lightValue", PreviewSettings.locale, Mathf.RoundToInt(_hudLight), Mathf.RoundToInt(_hudMaximum));
            progress.title = light;
            Require<Label>("lightValue").text = light;
            Require<Label>("seedLabel").text = OddfolkLocalization.Format("seedLabel", PreviewSettings.locale, _hudSeeds);
            Require<Label>("locationLabel").text = _hudLocation ?? Text("location");
            if (_explorationHud != null) RefreshExplorationHud();
            else
            {
                _game.RemoveFromClassList("low-light");
                _game.RemoveFromClassList("beacon-complete");
                SetToolSelected("lanternToolButton", false);
                SetToolSelected("keyToolButton", false);
                SetToolSelected("seedsToolButton", false);
            }
            RefreshDemoVisibility();
            _controlStyling?.Refresh();
        }
        private void RefreshExplorationHud()
        {
            var previousFocus = FocusedElement();
            var state = _explorationHud;
            var objective = state.Objective;
            Require<Label>("lightStateLabel").text = Text(state.LightState == OddfolkLightState.Empty ? "emptyLightState" : state.LightState == OddfolkLightState.Low ? "lowLightState" : state.LightState == OddfolkLightState.Full ? "fullLightState" : "steadyLight");
            Require<Label>("objectiveStateLabel").text = Text(objective == OddfolkObjective.Completed ? "objectiveComplete" : objective == OddfolkObjective.Ready ? "objectiveReady" : "objectiveGathering");
            Hide(Require<Label>("objectiveStateLabel"), objective == OddfolkObjective.Gathering);
            Hide(Require<Label>("objectiveCopyLabel"), objective != OddfolkObjective.Completed);
            Require<Label>("objectiveCopyLabel").text = Text(objective == OddfolkObjective.Completed ? "objectiveCompleteCopy" : objective == OddfolkObjective.Ready ? "objectiveReadyCopy" : "objectiveGatherCopy");
            Require<Label>("objectiveProgressLabel").text = OddfolkLocalization.Format("objectiveProgress", PreviewSettings.locale, state.Progress, OddfolkHudState.Offering);
            Hide(Require<Label>("objectiveNext"), objective != OddfolkObjective.Ready || state.SelectedTool == OddfolkTool.Seeds);
            _game.EnableInClassList("low-light", !state.CanGather && state.CanAttemptGather);
            _game.EnableInClassList("beacon-complete", state.BeaconLit);
            SetToolSelected("lanternToolButton", state.SelectedTool == OddfolkTool.Lantern);
            SetToolSelected("keyToolButton", state.SelectedTool == OddfolkTool.Key);
            SetToolSelected("seedsToolButton", state.SelectedTool == OddfolkTool.Seeds);
            var lantern = state.SelectedTool == OddfolkTool.Lantern;
            var key = state.SelectedTool == OddfolkTool.Key;
            Require<Label>("toolTitleLabel").text = Text(lantern ? "lanternLabel" : key ? "oldKey" : "seedPouch");
            Require<Label>("toolDescriptionLabel").text = Text(lantern ? "lanternDescription" : key ? "keyDescription" : "pouchDescription");
            Hide(Require<Label>("toolTitleLabel"), !key);
            Hide(Require<Label>("toolDescriptionLabel"), !key);
            var reason = Require<Label>("actionReasonLabel");
            Hide(reason, key || lantern && state.CanGather || !lantern && !key && state.CanOffer);
            Require<VisualElement>("toolContext").EnableInClassList("context-compact", !key && (lantern ? state.CanGather : state.CanOffer));
            reason.text = key ? Text("keyReadOnly") : lantern ? Text(!state.CanAttemptGather ? "pouchFull" : !state.CanGather ? "lowLightState" : "gatherCost") : state.BeaconLit ? Text("offeringComplete") : state.CanOffer ? Text("offeringReady") : OddfolkLocalization.Format("needSeeds", PreviewSettings.locale, state.Remaining);
            Hide(Require<Button>("demoSeedButton"), !lantern);
            Hide(Require<Button>("inspectKeyButton"), !key);
            Hide(Require<Button>("offerSeedsButton"), lantern || key);
            Require<Button>("demoSeedButton").SetEnabled(state.CanAttemptGather);
            Require<Button>("demoLightButton").SetEnabled(state.CanRefill);
            Require<Button>("offerSeedsButton").SetEnabled(state.CanOffer);
            if (CanUseHud && previousFocus != null && _game.Contains(previousFocus) &&
                !IsAvailableFocusTarget(previousFocus) && !IsAvailableFocusTarget(FocusedElement()))
            {
                // A shortcut can replace the focused action, and Refill can disable itself.
                // Prefer the new action; an unavailable action falls back to its always-visible tool.
                FocusLater(Require<Button>(lantern ? "demoSeedButton" : key ? "inspectKeyButton" : "offerSeedsButton"),
                    Require<Button>(lantern ? "lanternToolButton" : key ? "keyToolButton" : "seedsToolButton"));
            }
        }
        private void SetToolSelected(string buttonName, bool selected)
        {
            Require<Button>(buttonName).EnableInClassList("selected-tool", selected);
        }
        /// <summary>Compatibility helper for routine, timed success. Important notices may reject it.</summary>
        public void ShowToast(string message, float seconds = 3f)
        {
            if (!IsReady || string.IsNullOrWhiteSpace(message)) return;
            ShowNotice(new OddfolkNotice("routine-toast", OddfolkNoticeKind.Success, message, seconds: seconds));
        }
        /// <summary>One active notice. Same ID updates and equal/higher priority replaces, without downgrading unresolved outcomes. Never steals focus.</summary>
        public bool ShowNotice(OddfolkNotice notice)
        {
            if (!IsReady) return false;
            var origin = FocusedElement();
            var actionHadFocus = origin == _noticeAction;
            if (!_notices.Show(notice, Time.unscaledTime)) return false;
            if (origin != null && !_noticeView.Contains(origin)) _noticeReturnFocus = origin;
            RenderNotice();
            if (actionHadFocus && !notice.HasAction && !_notices.IsDeferred) _noticeDismiss.Focus();
            return true;
        }
        public bool DismissNotice(string id = null)
        {
            if (!IsReady) return false;
            var restore = NoticeHasFocus();
            if (!_notices.Dismiss(id)) return false;
            FinishNoticeDismissal(restore);
            return true;
        }
        private bool NoticeHasFocus()
        {
            var focused = FocusedElement();
            return focused != null && _noticeView != null && _noticeView.Contains(focused);
        }
        private void ClearNoticeBindings()
        {
            if (_noticeAction != null && _noticeActionClick != null) _noticeAction.clicked -= _noticeActionClick;
            if (_noticeDismiss != null && _noticeDismissClick != null) _noticeDismiss.clicked -= _noticeDismissClick;
            _noticeActionClick = _noticeDismissClick = null;
        }
        private void FinishNoticeDismissal(bool restore)
        {
            ClearNoticeBindings();
            RefreshNoticeHost();
            var target = _noticeReturnFocus;
            _noticeReturnFocus = null;
            if (restore)
            {
                if (IsValidNoticeReturnFocus(target)) target.Focus();
                else FocusLater(_settingsOpen ? Require<Button>("cancelSettingsButton") :
                    _screen == ScreenState.Paused ? Require<Button>("resumeButton") :
                    _screen == ScreenState.Playing ? Require<Button>("pauseButton") :
                    _hasSave ? _continueButton : Require<Button>("startButton"));
            }
            _controlStyling?.Refresh();
        }
        private bool IsValidNoticeReturnFocus(VisualElement element)
        {
            if (_modalOpen || !IsAvailableFocusTarget(element)) return false;
            if (_settingsOpen && !_settings.Contains(element)) return false;
            if (!_settingsOpen && _screen == ScreenState.Paused && !_pause.Contains(element)) return false;
            return true;
        }
        private bool IsAvailableFocusTarget(VisualElement element)
        {
            if (!IsReady || element == null || element.panel == null || element.panel != _root.panel || !_root.Contains(element)
                || !element.canGrabFocus || !element.enabledInHierarchy) return false;
            for (var node = element; node != null; node = node.parent)
                if (node.ClassListContains("is-hidden") || node.resolvedStyle.display == DisplayStyle.None || !node.visible) return false;
            return true;
        }
        private bool CanRequestFocus(VisualElement element)
        {
            if (!IsReady || element == null || element.panel == null || element.panel != _root.panel || !_root.Contains(element)
                || !element.focusable || !element.enabledInHierarchy) return false;
            // Class/inline intent updates immediately; resolved display can still describe the
            // previous hidden page until the style pass following the scheduled callback.
            for (var node = element; node != null; node = node.parent)
                if (node.ClassListContains("is-hidden") || node.style.display.value == DisplayStyle.None ||
                    node.style.visibility.value == Visibility.Hidden) return false;
            return true;
        }
        private void RenderNotice()
        {
            ClearNoticeBindings();
            var notice = _notices.Current;
            RefreshNoticeHost();
            if (notice == null) return;
            Hide(_noticeTitle, false);
            _noticeView.EnableInClassList("notice-saved", notice.Id == SettingsNoticeId && notice.Kind == OddfolkNoticeKind.Success);
            _noticeTitle.text = Text(notice.Kind == OddfolkNoticeKind.Error ? "noticeError" :
                notice.Kind == OddfolkNoticeKind.Warning ? "noticeWarning" :
                notice.Kind == OddfolkNoticeKind.Info ? "noticeInfo" : "noticeSuccess");
            _noticeView.EnableInClassList("notice-info", notice.Kind == OddfolkNoticeKind.Info);
            _noticeView.EnableInClassList("notice-success", notice.Kind == OddfolkNoticeKind.Success);
            _noticeView.EnableInClassList("notice-warning", notice.Kind == OddfolkNoticeKind.Warning);
            _noticeView.EnableInClassList("notice-error", notice.Kind == OddfolkNoticeKind.Error);
            _noticeMessage.text = notice.ResolveMessage(PreviewSettings.locale);
            _noticeMessageScroll.scrollOffset = Vector2.zero;
            _noticeAction.text = notice.ResolveActionLabel(PreviewSettings.locale) ?? string.Empty;
            _noticeDismiss.text = Text("noticeDismissButton");
            _noticeDismiss.tooltip = Text("noticeDismissButton");
            Hide(_noticeAction, !notice.HasAction);
            Hide(_noticeAction.parent, !notice.HasAction);
            var version = _notices.Version;
            _noticeActionClick = () =>
            {
                if (!IsReady || _modalOpen || !_noticeView.enabledInHierarchy) return;
                _notices.TryInvokeAction(version);
            };
            _noticeDismissClick = () =>
            {
                if (!IsReady || _modalOpen || version != _notices.Version) return;
                DismissNotice();
            };
            _noticeAction.clicked += _noticeActionClick;
            _noticeDismiss.clicked += _noticeDismissClick;
            _controlStyling?.Refresh();
            // Resolve the new text/theme before measuring its unconstrained body height.
            _noticeLayoutUpdate?.Pause();
            _noticeLayoutUpdate = _root.schedule.Execute(RefreshNoticeMessageLayout);
        }
        private void RefreshNoticeHost()
        {
            if (_noticeView == null) return;
            _notices.SetDeferred(_modalOpen, Time.unscaledTime);
            // A single screen-corner overlay keeps every window and reading viewport stable.
            // Confirmation dialogs still defer the notice and its recovery action.
            var visible = _notices.Current != null && !_modalOpen;
            Hide(_noticeView, !visible);
            Hide(_noticeDefaultHost, !visible);
            _noticeView.SetEnabled(visible);
        }
        private void OnNoticeMessageGeometryChanged(GeometryChangedEvent evt)
        {
            RefreshNoticeMessageLayout();
        }
        private void RefreshNoticeMessageLayout()
        {
            if (!IsReady || _notices.Current == null || _modalOpen) return;
            var width = _noticeMessage.contentRect.width;
            if (width <= 0f || float.IsNaN(width)) return;
            // A capped ScrollView passes an AtMost height to text measurement. Preserve
            // the full wrapped body as scroll content rather than accepting that clipped height.
            var measured = _noticeMessage.MeasureTextSize(_noticeMessage.text, width, VisualElement.MeasureMode.Exactly,
                0f, VisualElement.MeasureMode.Undefined);
            var height = Mathf.Ceil(measured.y);
            if (!Mathf.Approximately(_noticeMessage.style.minHeight.value.value, height))
                _noticeMessage.style.minHeight = height;
            var overflow = _noticeMessage.worldBound.height > _noticeMessageScroll.contentViewport.worldBound.height + 1f;
            var hadFocus = FocusedElement() == _noticeMessageScroll;
            _noticeMessageScroll.focusable = overflow;
            _noticeMessageScroll.tabIndex = overflow ? 0 : -1;
            if (!overflow && hadFocus && !_modalOpen && _notices.Current != null) _noticeDismiss.Focus();
        }
        private void OnNoticeMessageKeyDown(KeyDownEvent evt)
        {
            if (evt.target != _noticeMessageScroll || !_noticeMessageScroll.focusable) return;
            var page = Mathf.Max(24f, _noticeMessageScroll.contentViewport.layout.height - 24f);
            var value = _noticeMessageScroll.verticalScroller.value;
            switch (evt.keyCode)
            {
                case KeyCode.PageDown: value += page; break;
                case KeyCode.PageUp: value -= page; break;
                case KeyCode.Home: value = _noticeMessageScroll.verticalScroller.lowValue; break;
                case KeyCode.End: value = _noticeMessageScroll.verticalScroller.highValue; break;
                default: return;
            }
            _noticeMessageScroll.verticalScroller.value = value;
            evt.StopPropagation();
            _root.panel?.focusController?.IgnoreEvent(evt);
        }
        private void OnNoticeMessageMove(NavigationMoveEvent evt)
        {
            if (evt.target != _noticeMessageScroll || !_noticeMessageScroll.focusable) return;
            var direction = evt.direction == NavigationMoveEvent.Direction.Up ? -1 :
                evt.direction == NavigationMoveEvent.Direction.Down ? 1 : 0;
            if (direction == 0) return;
            var scroller = _noticeMessageScroll.verticalScroller;
            var next = Mathf.Clamp(scroller.value + direction * 24f, scroller.lowValue, scroller.highValue);
            if (Mathf.Approximately(next, scroller.value)) return; // At either end, native navigation can leave the reader.
            scroller.value = next;
            evt.StopPropagation();
            _root.panel?.focusController?.IgnoreEvent(evt);
        }
        /// <summary>Opt in to sample surfaces. Exploration controls also require SetExplorationHud.</summary>
        public void SetDemoVisible(bool visible)
        {
            _demoVisible = visible;
            if (IsReady) RefreshDemoVisibility();
        }
        private void RefreshDemoVisibility()
        {
            var explorationVisible = _demoVisible && _explorationHud != null;
            Hide(_demoPanel, !explorationVisible);
            Hide(Require<VisualElement>("objectivePanel"), !explorationVisible);
            Hide(Require<VisualElement>("toolContext"), !explorationVisible);
            Hide(Require<VisualElement>("feedbackPreview"), !_demoVisible);
            Hide(Require<Label>("lightStateLabel"), !explorationVisible);
        }
        public void Pause()
        {
            if (!IsReady || _screen != ScreenState.Playing || _modalOpen || _settingsOpen) return;
            _pauseReturnFocus = FocusedElement();
            _screen = ScreenState.Paused;
            if (managesTimeScale && Time.timeScale > 0)
            {
                _previousTimeScale = Time.timeScale;
                Time.timeScale = 0;
                _ownsPause = true;
            }
            _pauseSignaled = true;
            RefreshScreens();
            BeginWindowEnter(_pause.Q(className: "pause-panel"));
            FocusLater(Require<Button>("resumeButton"));
            PauseChanged.Invoke(true);
        }
        public void Resume()
        {
            if (!IsReady || _screen != ScreenState.Paused || _modalOpen || _settingsOpen) return;
            _screen = ScreenState.Playing;
            RefreshScreens();
            FocusLater(_pauseReturnFocus, Require<Button>("pauseButton"));
            ReleasePause();
        }
        private void ReleasePause()
        {
            if (_ownsPause)
            {
                if (Mathf.Approximately(Time.timeScale, 0)) Time.timeScale = _previousTimeScale;
                _ownsPause = false;
            }
            if (_pauseSignaled)
            {
                _pauseSignaled = false;
                PauseChanged.Invoke(false);
            }
        }
        private void OpenSettings()
        {
            if (!IsReady || _settingsOpen || _modalOpen) return;
            _settingsReturnFocus = FocusedElement();
            WriteDraft(CurrentSettings);
            _settingsOpen = true;
            SelectSettingsTab(0);
            RefreshScreens();
            Require<ScrollView>("settingsScroll").scrollOffset = Vector2.zero;
            BeginWindowEnter(_settings.Q("settingsPanel"));
            FocusLater(_volume);
        }
        public void CloseSettings()
        {
            if (!IsReady || !_settingsOpen) return;
            _settingsOpen = false;
            StopAudioPreview();
            RefreshSettingsPreview();
            RefreshScreens();
            FocusLater(_settingsReturnFocus ?? Require<Button>(_screen == ScreenState.Paused ? "pauseSettingsButton" : "menuSettingsButton"));
        }
        private void SelectSettingsTab(int index)
        {
            if (index != 0) StopAudioPreview();
            var pages = new[] { "audioSettingsPage", "displaySettingsPage", "accessibilitySettingsPage" };
            var tabs = new[] { "audioTabButton", "displayTabButton", "accessibilityTabButton" };
            for (var i = 0; i < pages.Length; i++)
            {
                Hide(Require<VisualElement>(pages[i]), i != index);
                Require<Button>(tabs[i]).EnableInClassList("selected-tab", i == index);
            }
            Require<ScrollView>("settingsScroll").scrollOffset = Vector2.zero;
            _controlStyling?.Refresh();
        }
        private void WriteDraft(OddfolkSettings value)
        {
            value = value.Normalized();
            _writingDraft = true;
            _volume.SetValueWithoutNotify(value.masterVolume * 100f);
            _musicVolume.SetValueWithoutNotify(value.musicVolume * 100f);
            _effectsVolume.SetValueWithoutNotify(value.effectsVolume * 100f);
            _interfaceVolume.SetValueWithoutNotify(value.interfaceVolume * 100f);
            _muteUnfocused.SetValueWithoutNotify(value.muteUnfocused);
            _textSize.SetValueWithoutNotify(value.textSize);
            _language.SetValueWithoutNotify((int)value.locale);
            _skin.SetValueWithoutNotify((int)value.skin);
            _contrast.SetValueWithoutNotify(value.highContrast);
            _motion.SetValueWithoutNotify(value.reducedMotion);
            _writingDraft = false;
            if (_settingsOpen) RefreshSettingsPreview();
            else RefreshDraftState();
        }
        private OddfolkSettings ReadDraft() => new OddfolkSettings
        {
            masterVolume = _volume.value / 100f,
            musicVolume = _musicVolume.value / 100f,
            effectsVolume = _effectsVolume.value / 100f,
            interfaceVolume = _interfaceVolume.value / 100f,
            muteUnfocused = _muteUnfocused.value,
            textSize = _textSize.value,
            locale = (OddfolkLocale)_language.value,
            skin = (OddfolkSkin)_skin.value,
            highContrast = _contrast.value,
            reducedMotion = _motion.value
        }.Normalized();
        private void ApplyDraft()
        {
            if (!IsReady || !_settingsOpen || _modalOpen || ReadDraft().HasSameValues(CurrentSettings)) return;
            CurrentSettings = ReadDraft();
            var saved = PersistCurrentSettings();
            StopAudioPreview();
            ApplySettings();
            ShowSettingsSaveResult(saved);
            SettingsApplied?.Invoke(CurrentSettings);
        }
        private bool PersistCurrentSettings()
        {
            try
            {
                _saveSettings(CurrentSettings);
                _settingsSavePending = false;
                return true;
            }
            catch (PlayerPrefsException exception)
            {
                _settingsSavePending = true;
                Debug.LogWarning("Oddfolk UI could not persist settings: " + exception.Message, this);
                return false;
            }
        }
        private void ShowSettingsSaveResult(bool saved)
        {
            if (saved)
            {
                DismissNotice(SettingsNoticeId);
                if (_settingsOpen)
                {
                    // The footer already reserves this line. A retry may have saved an
                    // earlier commit while a new draft is being previewed.
                    if (ReadDraft().HasSameValues(CurrentSettings)) SetSettingsHint("settingsSaved");
                    return;
                }
            }
            ShowNotice(saved
                ? OddfolkNotice.Localized(SettingsNoticeId, OddfolkNoticeKind.Success, "settingsSaved", PreviewSettings.locale)
                : OddfolkNotice.Localized(SettingsNoticeId, OddfolkNoticeKind.Error, "settingsSaveFailed", PreviewSettings.locale, "noticeRetrySaving", RetrySettingsSave));
        }
        private void RetrySettingsSave()
        {
            if (!IsReady || !_settingsSavePending) return;
            // Reads the current committed value at click time, never an old snapshot or the open draft.
            ShowSettingsSaveResult(PersistCurrentSettings());
        }
        private void ApplySettings()
        {
            var settings = PreviewSettings;
            var relocalize = !_hasPresentedSettings || _presentedSettings.locale != settings.locale;
            var refreshGlass = relocalize || _presentedSettings.skin != settings.skin ||
                _presentedSettings.textSize != settings.textSize || _presentedSettings.highContrast != settings.highContrast;
            _presentedSettings = settings;
            _hasPresentedSettings = true;
            ApplyAudioSettings();
            _root.EnableInClassList("high-contrast", settings.highContrast);
            _root.EnableInClassList("reduced-motion", settings.reducedMotion);
            if (settings.reducedMotion || settings.highContrast) EndWindowEnter();
            _root.EnableInClassList("text-large", settings.textSize == 1);
            _root.EnableInClassList("text-largest", settings.textSize == 2);
            _root.EnableInClassList("locale-russian", settings.locale == OddfolkLocale.Russian);
            RefreshOverlayBlur();
            foreach (OddfolkSkin skin in Enum.GetValues(typeof(OddfolkSkin)))
                _root.EnableInClassList(OddfolkSkins.ClassName(skin), settings.skin == skin);
            _activeAppearanceProfile?.RefreshScope(_root);
            _sceneBackdrop.tintColor = settings.skin == OddfolkSkin.Dusk ? new Color(.84f, .87f, 1f) : Color.white;
            _illustration.ReducedMotion = settings.reducedMotion || settings.highContrast || _hasSceneBackdrop;
            RefreshIllustrationVisibility();
            if (relocalize) Localize();
            else RefreshDraftState();
            if (refreshGlass) _menuGlass?.Refresh();
        }
        private void RefreshSettingsPreview()
        {
            if (!IsReady) return;
            var settings = PreviewSettings;
            var changed = !_hasPresentedSettings || !_presentedSettings.HasSameValues(settings);
            ApplySettings();
            if (changed) SettingsPreviewChanged?.Invoke(settings);
        }
        private void RefreshCatalog() { if (IsReady) { Localize(); SettingsPreviewChanged?.Invoke(PreviewSettings); } }
        private void Localize()
        {
            _root.Query<TextElement>().ForEach(element =>
            {
                if (OddfolkLocalization.Contains(element.name) && element.name != "lightValue" && element.name != "seedLabel")
                    element.text = Text(element.name);
            });
            var gameTitle = _activeAppearanceProfile != null ? _activeAppearanceProfile.gameTitle : null;
            if (!string.IsNullOrWhiteSpace(gameTitle))
            {
                var title = Require<Label>("titleLabel");
                title.enableRichText = false;
                title.text = gameTitle;
            }
            Require<Button>("closeSettingsButton").tooltip = Text("closeSettingsButton");
            _noticeDismiss.tooltip = Text("noticeDismissButton");
            _volume.label = Text("volumeSlider");
            _musicVolume.label = Text("musicVolumeSlider");
            _effectsVolume.label = Text("effectsVolumeSlider");
            _interfaceVolume.label = Text("interfaceVolumeSlider");
            _muteUnfocused.label = Text("muteUnfocusedToggle");
            _textSize.label = Text("textSizeSlider");
            _language.label = Text("languageGroup");
            _skin.label = Text("skinGroup");
            _contrast.label = Text("contrastToggle");
            _motion.label = Text("motionToggle");
            _writingDraft = true;
            var selectedSkin = _skin.value;
            _skin.choices = new[] { Text("skinEmber"), Text("skinMoss"), Text("skinDusk") };
            _skin.SetValueWithoutNotify(selectedSkin);
            _writingDraft = false;
            _controlStyling?.Dispose();
            _controlStyling = new OddfolkControlStyling(_root);
            SetSaveAvailable(_hasSave, _saveDescription);
            RefreshHud();
            RefreshDraftState();
            if (_notices.Current != null) RenderNotice();
        }
        private void OnVolumeChanged(ChangeEvent<float> evt) { if (!_writingDraft && _settingsOpen) RefreshSettingsPreview(); }
        private void OnSelectionChanged(ChangeEvent<int> evt) { if (!_writingDraft && _settingsOpen) RefreshSettingsPreview(); }
        private void OnToggleChanged(ChangeEvent<bool> evt) { if (!_writingDraft && _settingsOpen) RefreshSettingsPreview(); }
        private void RefreshDraftState()
        {
            _volumeValue.text = $"{Mathf.RoundToInt(_volume.value)}%";
            _musicVolumeValue.text = $"{Mathf.RoundToInt(_musicVolume.value)}%";
            _effectsVolumeValue.text = $"{Mathf.RoundToInt(_effectsVolume.value)}%";
            _interfaceVolumeValue.text = $"{Mathf.RoundToInt(_interfaceVolume.value)}%";
            _textSizeValue.text = Text(_textSize.value == 2 ? "sizeLargest" : _textSize.value == 1 ? "sizeLarge" : "sizeStandard");
            var dirty = !ReadDraft().HasSameValues(CurrentSettings);
            SetSettingsHint(dirty ? "draftChanged" : null);
            var restoreApplyFocus = !dirty && FocusedElement() == _applyButton;
            _applyButton.SetEnabled(dirty);
            var cancel = Require<Button>("cancelSettingsButton");
            cancel.text = Text(dirty ? "cancelSettingsButton" : "settingsDone");
            if (restoreApplyFocus && _settingsOpen) FocusLater(cancel);
            if (_settingsOpen && dirty && !_settingsSavePending && _notices.Current?.Id == SettingsNoticeId)
                DismissNotice(SettingsNoticeId);
            _controlStyling?.Refresh();
        }
        private void SetSettingsHint(string key)
        {
            _settingsHint.text = key == null ? string.Empty : Text(key);
            _settingsHint.parent?.EnableInClassList("settings-status-saved", key == "settingsSaved");
            _settingsHint.parent?.EnableInClassList("settings-status-dirty", key == "draftChanged");
        }

        // Animate only the existing paint/label container. Input, layout, backdrop and focus
        // remain synchronous. Retain any caller-owned inline opacity on customized templates.
        private void BeginWindowEnter(VisualElement window)
        {
            EndWindowEnter();
            if (window == null || PreviewSettings.reducedMotion || PreviewSettings.highContrast) return;
            if (window.style.opacity.keyword == StyleKeyword.Undefined &&
                !Mathf.Approximately(window.style.opacity.value, 1f)) return;
            _enteringWindow = window;
            _windowOpacityBeforeEnter = window.style.opacity;
            _windowEnterStarted = Time.unscaledTimeAsDouble;
            window.style.opacity = .72f;
        }

        private void UpdateWindowEnter()
        {
            if (_enteringWindow == null) return;
            var progress = (float)((Time.unscaledTimeAsDouble - _windowEnterStarted) / WindowEnterSeconds);
            if (progress >= 1f || _enteringWindow.panel != _root.panel) { EndWindowEnter(); return; }
            _enteringWindow.style.opacity = Mathf.SmoothStep(.72f, 1f, progress);
        }

        private void EndWindowEnter()
        {
            if (_enteringWindow == null) return;
            _enteringWindow.style.opacity = _windowOpacityBeforeEnter;
            _enteringWindow = null;
        }

        public void ShowConfirmation(string title, string body, string action, Action onConfirm)
            => ShowConfirmation(title, body, action, onConfirm, true);

        /// <summary>The explicit severity keeps non-destructive confirmations out of the danger palette.</summary>
        public void ShowConfirmation(string title, string body, string action, Action onConfirm, bool destructive)
        {
            if (!IsReady || _modalOpen) return;
            StopAudioPreview();
            _modalReturnFocus = FocusedElement();
            _confirmed = onConfirm;
            Require<Label>("modalTitle").text = title;
            Require<Label>("modalBody").text = body;
            _modalConfirm.text = action;
            _modalConfirm.EnableInClassList("danger", destructive);
            _modalOpen = true;
            RefreshOverlayBlur();
            _body.SetEnabled(false);
            _controlStyling?.Refresh();
            Hide(_modal, false);
            BeginWindowEnter(_modal.Q("modalPanel"));
            RefreshNoticeHost();
            FocusLater(_modalCancel);
        }
        private void AcceptModal()
        {
            if (!_modalOpen) return;
            var action = _confirmed;
            CloseModal();
            action?.Invoke();
        }
        private void CloseModal()
        {
            if (!IsReady || !_modalOpen) return;
            EndWindowEnter();
            _modalOpen = false;
            RefreshOverlayBlur();
            _confirmed = null;
            Hide(_modal, true);
            _body.SetEnabled(true);
            RefreshNoticeHost();
            _controlStyling?.Refresh();
            FocusLater(_modalReturnFocus);
        }
        private void DismissOverlays()
        {
            EndWindowEnter();
            CancelPendingFocus();
            StopAudioPreview();
            var discardPreview = _settingsOpen;
            _settingsOpen = _modalOpen = false;
            if (discardPreview) RefreshSettingsPreview();
            RefreshOverlayBlur();
            _confirmed = null;
            Hide(_modal, true);
            _body.SetEnabled(true);
        }
        private void RefreshIllustrationVisibility()
        {
            _illustration.DecorativeVisible = !PreviewSettings.highContrast && !_hasSceneBackdrop && _screen == ScreenState.Title;
        }
        private void RefreshOverlayBlur()
        {
            if (_root == null) return;
            // The illustrated title is a separate background. Its menu must not
            // leave a theme-colored ghost behind foreground windows, including HC.
            _root.EnableInClassList("title-overlay-open",
                _hasSceneBackdrop && _screen == ScreenState.Title && (_settingsOpen || _modalOpen));
            // Keep pause geometry for focus restoration, not a second painted frame.
            _pause.EnableInClassList("pause-covered", _modalOpen);
            var soften = !PreviewSettings.highContrast;
            _root.EnableInClassList("overlay-open", soften && (_settingsOpen || _modalOpen || _screen == ScreenState.Paused));
            _root.EnableInClassList("modal-open", soften && _modalOpen);
        }
        private void RefreshScreens()
        {
            EndWindowEnter();
            if (_sceneBackdrop != null)
                _sceneBackdrop.image = _screen == ScreenState.Title
                    ? _settingsOpen && _settingsBackdrop ? _settingsBackdrop : _titleBackdrop
                    : _hudBackdrop ? _hudBackdrop : _titleBackdrop;
            RefreshIllustrationVisibility();
            RefreshOverlayBlur();
            Hide(_sceneBackdrop, !_hasSceneBackdrop);
            _root.EnableInClassList("scene-game", _screen != ScreenState.Title);
            _root.EnableInClassList("scene-title", _hasSceneBackdrop && _screen == ScreenState.Title);
            Hide(_menu, _screen != ScreenState.Title);
            Hide(_game, _screen == ScreenState.Title);
            Hide(_pause, _screen != ScreenState.Paused || _settingsOpen);
            Hide(_settings, !_settingsOpen);
            _menu.SetEnabled(_screen == ScreenState.Title && !_settingsOpen);
            _game.SetEnabled(_screen == ScreenState.Playing && !_settingsOpen);
            _pause.SetEnabled(_screen == ScreenState.Paused && !_settingsOpen);
            _menuGlass?.Refresh();
            RefreshNoticeHost();
            _controlStyling?.Refresh();
        }
        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape)
            {
                Back();
                evt.StopPropagation();
                (evt.target as VisualElement)?.panel?.focusController?.IgnoreEvent(evt);
            }
        }
        private void OnNavigationCancel(NavigationCancelEvent evt)
        {
            Back();
            evt.StopPropagation();
            (evt.target as VisualElement)?.panel?.focusController?.IgnoreEvent(evt);
        }
        private void Back()
        {
            if (!IsReady || _backFrame == Time.frameCount) return;
            _backFrame = Time.frameCount;
            if (_modalOpen || _settingsOpen || _screen == ScreenState.Paused || _screen == ScreenState.Playing)
                OddfolkUISoundScope.PlayCommand(_root, OddfolkUISoundCue.Back);
            if (_modalOpen) CloseModal();
            else if (_settingsOpen) CloseSettings();
            else if (_screen == ScreenState.Paused) Resume();
            else if (_screen == ScreenState.Playing) Pause();
        }
        private void OnFocusIn(FocusInEvent evt)
        {
            if (!(evt.target is VisualElement target)) return;
            _notices.SetExpiryPaused(_noticeView != null && _noticeView.Contains(target), Time.unscaledTime);
            if (_noticeView != null && _noticeView.Contains(target)
                && evt.relatedTarget is VisualElement origin && !_noticeView.Contains(origin)
                && IsValidNoticeReturnFocus(origin)) _noticeReturnFocus = origin;
            if (_modalOpen && !_modal.Contains(target)) FocusLater(_modalCancel);
            if (_settingsOpen && !_modalOpen && (_language.Contains(target) || _skin.Contains(target)))
            {
                var scroll = Require<ScrollView>("settingsScroll");
                var viewport = scroll.contentViewport.worldBound;
                if (target.worldBound.yMin < viewport.yMin || target.worldBound.yMax > viewport.yMax)
                    scroll.ScrollTo(target);
            }
            RevealMenuFocus(target);
        }
        private void OnMenuScrollChanged(float value)
        {
            // ScrollView translates its content without a layout change. Refresh also
            // schedules a resample after that transform has been applied.
            _menuGlass?.Refresh();
        }
        private void OnMenuViewportGeometryChanged(GeometryChangedEvent evt)
        {
            RevealMenuFocus(FocusedElement());
        }
        private void RevealMenuFocus(VisualElement target)
        {
            // Custom legacy templates may still use a plain VisualElement for menuScreen.
            if (!IsReady || _screen != ScreenState.Title || _settingsOpen || _modalOpen
                || !(_menu is ScrollView scroll) || target == null
                || !scroll.contentContainer.Contains(target)) return;
            var viewport = scroll.contentViewport.worldBound;
            var bounds = target.worldBound;
            if (viewport.height > 0f && bounds.height > 0f
                && (bounds.yMin < viewport.yMin || bounds.yMax > viewport.yMax))
                scroll.ScrollTo(target);
        }
        private void OnFocusOut(FocusOutEvent evt)
        {
            var next = evt.relatedTarget as VisualElement;
            _notices.SetExpiryPaused(next != null && _noticeView != null && _noticeView.Contains(next), Time.unscaledTime);
        }
        private VisualElement FocusedElement() => _root?.panel?.focusController?.focusedElement as VisualElement;
        private void CancelPendingFocus()
        {
            _focusVersion++;
            _pendingFocus?.Pause();
            _pendingFocus = null;
        }
        private void FocusLater(VisualElement element, VisualElement fallback = null)
        {
            CancelPendingFocus();
            if ((element == null && fallback == null) || !IsReady) return;
            var root = _root;
            var version = _focusVersion;
            var focusAtRequest = FocusedElement();
            var remainingAttempts = 2;
            Action request = null;
            request = () =>
            {
                if (!IsReady || _root != root || version != _focusVersion) return;
                if (_modalOpen && (element == null || !_modal.Contains(element))) { _modalCancel.Focus(); return; }
                // A class-driven visibility change can resolve after this callback. Use
                // bounded retries for both direct and fallback requests, while respecting
                // a newer focus choice and the existing request/lifetime cancellation.
                var currentFocus = FocusedElement();
                if (currentFocus != focusAtRequest && IsAvailableFocusTarget(currentFocus)) return;
                var target = CanRequestFocus(element) ? element : fallback;
                if (CanRequestFocus(target))
                {
                    target.Focus();
                    var actualFocus = FocusedElement();
                    if (actualFocus == target || actualFocus != null && target.Contains(actualFocus)) return;
                    if (remainingAttempts-- > 0)
                    {
                        _pendingFocus = root.schedule.Execute(request);
                        return;
                    }
                }
                if (target != fallback && CanRequestFocus(fallback)) fallback.Focus();
            };
            _pendingFocus = root.schedule.Execute(request);
        }
        private T Require<T>(string elementName) where T : VisualElement =>
            _root.Q<T>(elementName) ?? throw new InvalidOperationException($"Oddfolk UI is missing {typeof(T).Name} '{elementName}'.");
        private void Bind(string elementName, Action action)
        {
            var button = Require<Button>(elementName);
            button.clicked += action;
            _clicks.Add(new KeyValuePair<Button, Action>(button, action));
        }
        private static void Hide(VisualElement element, bool hidden) => element.EnableInClassList("is-hidden", hidden);
    }
}

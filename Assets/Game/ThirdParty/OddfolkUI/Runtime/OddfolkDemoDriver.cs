using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    /// <summary>Sample behavior only. Remove this component when integrating your game.</summary>
    [DefaultExecutionOrder(20)]
    [RequireComponent(typeof(OddfolkUIController))]
    [DisallowMultipleComponent]
    public sealed class OddfolkDemoDriver : MonoBehaviour
    {
        private OddfolkUIController _ui;
        [SerializeField, Tooltip("Use the optional Oddfolk cursor in this demo. A manually installed OddfolkCursor takes precedence.")]
        private bool useOddfolkCursor = true;
        private OddfolkCursor _demoCursor;
        private Button _gather, _refill, _successExample, _warningExample, _errorExample;
        private Button _lantern, _key, _pouch, _inspect, _offer;
        private VisualElement _inputRoot;
        private const string LowLightNoticeId = "demo-low-light";
        private const string ExampleNoticeId = "demo-feedback-example";
        private OddfolkHudState _hud = OddfolkHudState.Initial;
        public OddfolkHudState HudState => _hud;
        private bool _hasSession, _subscribed;
        private Func<OddfolkLocale, string> _previousReturnMessage, _previousQuitMessage;

        private void OnEnable()
        {
            _ui = GetComponent<OddfolkUIController>();
            var integration = GetComponent<OddfolkIntegrationExample>();
            if (integration != null && integration.enabled)
            {
                Debug.LogError("Oddfolk demo: remove or disable OddfolkIntegrationExample first. Only one component may own start/load requests.", this);
                enabled = false;
                return;
            }
            _subscribed = true;
            _ui.StartRequested.AddListener(Begin);
            _ui.ContinueRequested.AddListener(Continue);
            _ui.QuitRequested.AddListener(Quit);
            _ui.ViewReady += BindView;
            _ui.ViewUnavailable += UnbindView;
            _ui.SettingsApplied += OnSettingsApplied;
            _ui.SettingsPreviewChanged += OnSettingsPreviewChanged;
            _previousReturnMessage = _ui.ReturnToTitleMessageProvider;
            _previousQuitMessage = _ui.QuitMessageProvider;
            _ui.ReturnToTitleMessageProvider = ReturnMessage;
            _ui.QuitMessageProvider = QuitMessage;
            if (useOddfolkCursor)
            {
                if (_demoCursor != null) _demoCursor.enabled = true;
                else if (GetComponent<OddfolkCursor>() == null) _demoCursor = gameObject.AddComponent<OddfolkCursor>();
            }
            if (_ui.IsReady) BindView();
        }

        private void OnDisable()
        {
            if (_demoCursor != null) _demoCursor.enabled = false;
            if (!_subscribed) return;
            _subscribed = false;
            if (_ui != null)
            {
                _ui.StartRequested.RemoveListener(Begin);
                _ui.ContinueRequested.RemoveListener(Continue);
                _ui.QuitRequested.RemoveListener(Quit);
                _ui.ViewReady -= BindView;
                _ui.ViewUnavailable -= UnbindView;
                _ui.SettingsApplied -= OnSettingsApplied;
                _ui.SettingsPreviewChanged -= OnSettingsPreviewChanged;
                if (_ui.ReturnToTitleMessageProvider == ReturnMessage) _ui.ReturnToTitleMessageProvider = _previousReturnMessage;
                if (_ui.QuitMessageProvider == QuitMessage) _ui.QuitMessageProvider = _previousQuitMessage;
            }
            UnbindView();
            if (_ui != null)
            {
                _ui.DismissNotice(LowLightNoticeId);
                _ui.DismissNotice(ExampleNoticeId);
                _ui.DismissNotice("key-inspect");
                _ui.DismissNotice("beacon-complete");
                _ui.SetDemoVisible(false);
                _ui.SetSaveAvailable(false);
            }
        }

        // Same-frame disable/enable reuses the runtime-owned component. An authored
        // cursor is never disabled by the sample and belongs to its own lifecycle.
        private void OnDestroy()
        {
            if (_demoCursor != null) Destroy(_demoCursor);
        }

        private string ReturnMessage(OddfolkLocale locale) => OddfolkLocalization.Get("demoReturnBody", locale);
        private string QuitMessage(OddfolkLocale locale) => OddfolkLocalization.Get(Application.isEditor ? "editorQuitBody" : "demoQuitBody", locale);
        private void OnSettingsPreviewChanged(OddfolkSettings settings) => RefreshDemo();
        private void OnSettingsApplied(OddfolkSettings settings)
        {
            RefreshDemo();
            if (_ui.ActiveNotice?.Id == LowLightNoticeId) ShowLowLight();
            else if (_ui.ActiveNotice?.Id == ExampleNoticeId) ShowExample(_ui.ActiveNotice.Kind);
            else if (_ui.ActiveNotice?.Id == "key-inspect")
                _ui.ShowNotice(OddfolkNotice.Localized("key-inspect", OddfolkNoticeKind.Info, "keyInspected", _ui.PreviewSettings.locale, seconds: 8f));
            else if (_ui.ActiveNotice?.Id == "beacon-complete")
                _ui.ShowNotice(OddfolkNotice.Localized("beacon-complete", OddfolkNoticeKind.Success, "beaconRestored", _ui.PreviewSettings.locale, seconds: 6f));
        }
        private void BindView()
        {
            UnbindView();
            var root = GetComponent<UIDocument>().rootVisualElement;
            _inputRoot = root;
            _inputRoot.RegisterCallback<KeyDownEvent>(OnToolKey);
            _gather = root.Q<Button>("demoSeedButton");
            _refill = root.Q<Button>("demoLightButton");
            _successExample = root.Q<Button>("demoSuccessButton");
            _warningExample = root.Q<Button>("demoWarningButton");
            _errorExample = root.Q<Button>("demoErrorButton");
            _lantern = root.Q<Button>("lanternToolButton");
            _key = root.Q<Button>("keyToolButton");
            _pouch = root.Q<Button>("seedsToolButton");
            _inspect = root.Q<Button>("inspectKeyButton");
            _offer = root.Q<Button>("offerSeedsButton");
            if (_gather == null || _refill == null || _successExample == null || _warningExample == null || _errorExample == null || _lantern == null || _key == null || _pouch == null || _inspect == null || _offer == null) { UnbindView(); return; }
            _lantern.clicked += SelectLantern;
            _key.clicked += SelectKey;
            _pouch.clicked += SelectPouch;
            _inspect.clicked += Inspect;
            _offer.clicked += Offer;
            _gather.clicked += Gather;
            _refill.clicked += Refill;
            _successExample.clicked += ShowSuccessExample;
            _warningExample.clicked += ShowWarningExample;
            _errorExample.clicked += ShowErrorExample;
            _ui.SetDemoVisible(true);
            RefreshDemo();
        }
        private void UnbindView()
        {
            _inputRoot?.UnregisterCallback<KeyDownEvent>(OnToolKey);
            _inputRoot = null;
            if (_lantern != null) _lantern.clicked -= SelectLantern;
            if (_key != null) _key.clicked -= SelectKey;
            if (_pouch != null) _pouch.clicked -= SelectPouch;
            if (_inspect != null) _inspect.clicked -= Inspect;
            if (_offer != null) _offer.clicked -= Offer;
            _lantern = _key = _pouch = _inspect = _offer = null;
            if (_gather != null) _gather.clicked -= Gather;
            if (_refill != null) _refill.clicked -= Refill;
            if (_successExample != null) _successExample.clicked -= ShowSuccessExample;
            if (_warningExample != null) _warningExample.clicked -= ShowWarningExample;
            if (_errorExample != null) _errorExample.clicked -= ShowErrorExample;
            _gather = _refill = _successExample = _warningExample = _errorExample = null;
        }
        private void RefreshDemo()
        {
            _ui.SetSaveAvailable(_hasSession, _hasSession ? _ui.Text("sessionReady") : null);
            RefreshHud();
        }

        private void Begin() => BeginNew();
        private void BeginNew()
        {
            _ui.DismissNotice(LowLightNoticeId);
            _ui.DismissNotice(ExampleNoticeId);
            _ui.DismissNotice("key-inspect");
            _ui.DismissNotice("beacon-complete");
            _hud = OddfolkHudState.Initial;
            _hasSession = true;
            RefreshDemo();
            Continue();
        }
        private void Continue()
        {
            if (!_hasSession) return;
            _ui.ShowGame();
            RefreshHud();
        }
        private void Gather() => Act(OddfolkHudAction.Gather);
        private void Refill()
        {
            if (!_hasSession || !_ui.IsReady) return;
            var result = _hud.Reduce(OddfolkHudAction.Refill);
            _hud = result.State;
            _ui.DismissNotice(LowLightNoticeId);
            RefreshHud();
        }
        private void Offer() => Act(OddfolkHudAction.Offer);
        private void Inspect() => Act(OddfolkHudAction.Inspect);
        private void SelectLantern() => Act(OddfolkHudAction.Select, OddfolkTool.Lantern);
        private void SelectKey() => Act(OddfolkHudAction.Select, OddfolkTool.Key);
        private void SelectPouch() => Act(OddfolkHudAction.Select, OddfolkTool.Seeds);
        private void OnToolKey(KeyDownEvent evt)
        {
            if (!_hasSession || !_ui.CanUseHud || evt.altKey || evt.ctrlKey || evt.commandKey) return;
            if (evt.keyCode == KeyCode.Alpha1 || evt.keyCode == KeyCode.Keypad1) SelectLantern();
            else if (evt.keyCode == KeyCode.Alpha2 || evt.keyCode == KeyCode.Keypad2) SelectKey();
            else if (evt.keyCode == KeyCode.Alpha3 || evt.keyCode == KeyCode.Keypad3) SelectPouch();
            else return;
            OddfolkUISoundScope.PlayCommand(evt.currentTarget as VisualElement);
            evt.StopPropagation();
            (evt.target as VisualElement)?.panel?.focusController?.IgnoreEvent(evt);
        }
        private void Act(OddfolkHudAction action, OddfolkTool tool = OddfolkTool.Lantern)
        {
            if (!_hasSession || !_ui.CanUseHud) return;
            var result = _hud.Reduce(action, tool);
            if (result.Event == OddfolkHudEvent.LowLight) { ShowLowLight(); return; }
            if (result.Event == OddfolkHudEvent.KeyInspected)
            {
                _ui.ShowNotice(OddfolkNotice.Localized("key-inspect", OddfolkNoticeKind.Info, "keyInspected", _ui.PreviewSettings.locale, seconds: 8f));
                return;
            }
            if (!result.Changed) return;
            _hud = result.State;
            if (_hud.Light >= OddfolkHudState.GatherCost) _ui.DismissNotice(LowLightNoticeId);
            RefreshHud();
            if (result.Event == OddfolkHudEvent.BeaconLit)
            {
                _ui.ShowNotice(OddfolkNotice.Localized("beacon-complete", OddfolkNoticeKind.Success, "beaconRestored", _ui.PreviewSettings.locale, seconds: 6f));
                _pouch?.Focus();
            }
        }
        private void ShowLowLight() => _ui.ShowNotice(OddfolkNotice.Localized(LowLightNoticeId, OddfolkNoticeKind.Warning,
            "lanternLow", _ui.PreviewSettings.locale, "demoLightButton", Refill));
        private void ShowSuccessExample() => ShowExample(OddfolkNoticeKind.Success);
        private void ShowWarningExample() => ShowExample(OddfolkNoticeKind.Warning);
        private void ShowErrorExample() => ShowExample(OddfolkNoticeKind.Error);
        private void ShowExample(OddfolkNoticeKind kind)
        {
            var key = kind == OddfolkNoticeKind.Error ? "demoNoticeError" : kind == OddfolkNoticeKind.Warning ? "demoNoticeWarning" : "demoNoticeSuccess";
            _ui.ShowNotice(OddfolkNotice.Localized(ExampleNoticeId, kind, key, _ui.PreviewSettings.locale, isSample: true));
        }
        private void RefreshHud() => _ui.SetExplorationHud(_hud, _ui.Text("demoLocation"));
        private void Quit()
        {
            if (Application.isEditor)
            {
                _ui.ShowNotice(OddfolkNotice.Localized("demo-editor-quit", OddfolkNoticeKind.Info, "editorQuit", _ui.PreviewSettings.locale, seconds: 5f));
                Debug.Log("Oddfolk demo: Quit requested. Application.Quit is ignored by Unity Editor.", this);
                return;
            }
            Application.Quit();
        }
    }
}

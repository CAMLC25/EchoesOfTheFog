using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI.Samples
{
    public enum OddfolkAgentSampleScreen { Launcher = 0, Journal = 1, Shop = 2, AbandonConfirmation = 3 }
    /// <summary>Dedicated sample UIDocument. Disabling only disposes visuals; in-flight adapter work and selection survive.</summary>
    [DefaultExecutionOrder(20), RequireComponent(typeof(UIDocument)), DisallowMultipleComponent]
    public sealed class OddfolkAgentSampleHost : MonoBehaviour
    {
        [SerializeField] private OddfolkAgentSampleScreen startScreen = OddfolkAgentSampleScreen.Journal;
        [SerializeField] private MonoBehaviour adapterProvider;
        [SerializeField] private bool useDemonstrationAdapter = true;
        [SerializeField] private bool startEmpty;
        [SerializeField] private bool longConfirmationCopy;
        [SerializeField] private OddfolkLocale locale = OddfolkLocale.English;
        [SerializeField] private OddfolkSkin skin = OddfolkSkin.Ember;
        [SerializeField, Range(0, 2)] private int textSize;
        [SerializeField] private bool highContrast;
        [SerializeField] private bool reducedMotion;
        [SerializeField] private OddfolkAppearanceProfile appearanceProfile;
        private static readonly string[] LanguageNames = { "English", "Русский", "Español", "Português (Brasil)", "Français", "Deutsch" };
        private OddfolkAgentSamplePresenter _presenter;
        private OddfolkDemoAgentAdapter _demo;
        private OddfolkComponentScope _scope;
        private OddfolkJournalExampleView _journal;
        private OddfolkShopExampleView _shop;
        private OddfolkAbandonExampleView _abandon;
        private string _reopenConfirmation;
        private OddfolkSampleNotices _notices;
        private readonly OddfolkNoticeState _noticeState = new OddfolkNoticeState();
        private VisualElement _host, _frame, _body;
        private Label _heading, _hint;
        private DropdownField _language, _theme, _size;
        private Toggle _contrast, _failNext, _longCopy;
        private Foldout _appearance;
        private Button _close, _openJournal, _openShop, _openAbandon, _emptyDemo;
        private IVisualElementScheduledItem _focusJob;
        private OddfolkAgentSampleScreen _screen;
        private bool _initialized, _appearanceExpanded;
        private readonly Dictionary<OddfolkAgentSampleScreen, string> _focusNames = new Dictionary<OddfolkAgentSampleScreen, string>();
        public OddfolkAgentSamplePresenter Presenter => _presenter;
        public OddfolkAgentSampleScreen CurrentScreen => _screen;
        /// <summary>Developer-only long-copy stress presentation; does not change the confirmed game action.</summary>
        public bool LongConfirmationCopy
        {
            get => longConfirmationCopy;
            set { longConfirmationCopy = value; if (_abandon != null) _abandon.UseLongCopy = value; Render(); }
        }
        private string T(string key) => OddfolkLocalization.Get(key, locale);
        private string F(string key, object[] values) => OddfolkLocalization.Format(key, locale, values);
        private void OnEnable()
        {
            OddfolkLocalization.CatalogChanged += OnCatalogChanged;
            if (!_initialized) { _screen = startScreen; _initialized = true; }
            if (_presenter == null)
            {
                var adapter = adapterProvider as IOddfolkAgentSampleAdapter;
                if (adapterProvider != null && adapter == null) { Debug.LogError("Adapter provider must implement IOddfolkAgentSampleAdapter.", this); return; }
                if (adapter == null && useDemonstrationAdapter) { _demo = new OddfolkDemoAgentAdapter(startEmpty); adapter = _demo; }
                if (adapter == null) { Debug.LogError("Assign a game adapter, or explicitly enable the local demonstration adapter.", this); return; }
                Connect(adapter);
            }
            Build();
        }
        /// <summary>Use before enabling this host. The adapter should already have an authoritative initial snapshot.</summary>
        public void ConfigureAdapter(IOddfolkAgentSampleAdapter adapter)
        {
            if (_presenter != null) throw new InvalidOperationException("Configure before the first enable; never replace an in-flight adapter.");
            Connect(adapter);
        }
        private void Connect(IOddfolkAgentSampleAdapter adapter)
        {
            _presenter = new OddfolkAgentSamplePresenter(adapter);
            _presenter.Changed += Render; _presenter.OperationFinished += OnOperationFinished;
        }
        public void Open(OddfolkAgentSampleScreen screen)
        {
            if (_presenter == null) return;
            if (_abandon != null && _abandon.IsOpen) return;
            RememberFocus(); _screen = screen; if (isActiveAndEnabled) Build();
        }
        private void Build()
        {
            ClearVisuals();
            var normalized = Appearance(); locale = normalized.locale; skin = normalized.skin; textSize = normalized.textSize; highContrast = normalized.highContrast; reducedMotion = normalized.reducedMotion;
            if (!Enum.IsDefined(typeof(OddfolkAgentSampleScreen), _screen)) _screen = OddfolkAgentSampleScreen.Launcher;
            var document = GetComponent<UIDocument>();
            if (document.panelSettings == null || document.rootVisualElement == null) { Debug.LogError("Generate a sample scene or configure the UIDocument PanelSettings.", this); return; }
            _host = new VisualElement { name = "agent-sample-host" }; _host.style.flexGrow = 1;
            _host.style.height = Length.Percent(100); document.rootVisualElement.Add(_host);
            _scope = new OddfolkComponentScope(_host, Appearance(), appearanceProfile);
            _scope.Root.AddToClassList("agent-sample");
            var styles = Resources.Load<StyleSheet>("OddfolkUI/AgentScreens/OddfolkAgentSamples");
            if (styles != null) _scope.Root.styleSheets.Add(styles); else Debug.LogError("Agent sample stylesheet is missing.", this);
            _frame = _scope.AddPanel(""); _frame.name = "sample-window"; _frame.AddToClassList("sample-window");
            _heading = _frame.Q<Label>(className: "heading");
            _appearance = new Foldout { value = _appearanceExpanded, name = "sample-appearance" }; _appearance.AddToClassList("sample-appearance"); _appearance.AddToClassList("odd-foldout"); _frame.Add(_appearance);
            _appearance.RegisterValueChangedCallback(OnAppearanceExpansionChanged);
            // Bounded opt-in controls keep the reading area and window header intact at max text.
            var appearanceReader = OddfolkSampleElements.Scroll(_appearance.contentContainer, "sample-appearance-reader");
            appearanceReader.AddToClassList("sample-appearance-reader");
            // Adapter/demo explanations belong with the developer controls, not above the story.
            _hint = _scope.AddText(appearanceReader.contentContainer, ""); _hint.AddToClassList("sample-hint"); _hint.name = "sample-context-hint";
            var choices = OddfolkSampleElements.Box(appearanceReader.contentContainer, "sample-choices");
            _language = _scope.AddDropdown(choices, "", LanguageNames, (int)locale, v => { locale = (OddfolkLocale)Array.IndexOf(LanguageNames, v); ApplyAppearance(Appearance()); }); _language.name = "sample-language";
            _theme = _scope.AddDropdown(choices, "", ThemeNames(), (int)skin, v => { skin = (OddfolkSkin)Array.IndexOf(ThemeNames(), v); ApplyAppearance(Appearance()); }); _theme.name = "sample-theme";
            _size = _scope.AddDropdown(choices, "", SizeNames(), textSize, v => { textSize = Array.IndexOf(SizeNames(), v); ApplyAppearance(Appearance()); }); _size.name = "sample-size";
            var controls = OddfolkSampleElements.Box(appearanceReader.contentContainer, "sample-actions"); controls.AddToClassList("sample-appearance-actions");
            _contrast = _scope.AddCheckbox(controls, "", highContrast, v => { highContrast = v; ApplyAppearance(Appearance()); }); _contrast.name = "sample-contrast";
            if (_demo != null)
            {
                _failNext = _scope.AddCheckbox(controls, "", _demo.FailNext, v => _demo.FailNext = v); _failNext.name = "sample-fail-next";
                _longCopy = _scope.AddCheckbox(controls, "", longConfirmationCopy, v => LongConfirmationCopy = v); _longCopy.name = "sample-long-confirmation";
                _emptyDemo = _scope.AddButton(controls, "", ResetDemo); _emptyDemo.name = "sample-empty-demo";
            }
            _body = OddfolkSampleElements.Box(_frame, "sample-body");
            if (_screen == OddfolkAgentSampleScreen.Launcher)
            {
                _openJournal = _scope.AddButton(_body, "", () => Open(OddfolkAgentSampleScreen.Journal), true); _openJournal.name = "sample-open-journal";
                _openShop = _scope.AddButton(_body, "", () => Open(OddfolkAgentSampleScreen.Shop)); _openShop.name = "sample-open-shop";
                _openAbandon = _scope.AddButton(_body, "", () => Open(OddfolkAgentSampleScreen.AbandonConfirmation)); _openAbandon.name = "sample-open-abandon";
            }
            else if (_screen == OddfolkAgentSampleScreen.Shop) _shop = new OddfolkShopExampleView(_body, _scope, _presenter, T, F);
            else if (_screen == OddfolkAgentSampleScreen.AbandonConfirmation) _abandon = new OddfolkAbandonExampleView(_body, _frame, _scope, _presenter, T, F, SetModalOpen);
            else _journal = new OddfolkJournalExampleView(_body, _scope, _presenter, T);
            if (_abandon != null) _abandon.UseLongCopy = longConfirmationCopy;
            _close = _scope.AddButton(_frame, "", () => Open(OddfolkAgentSampleScreen.Launcher)); _close.name = "sample-close"; _close.AddToClassList("content-sized");
            _notices = new OddfolkSampleNotices(_scope, _noticeState, T, () => locale, _screen == OddfolkAgentSampleScreen.Launcher ? _openJournal : _close);
            _scope.Root.RegisterCallback<KeyDownEvent>(OnKeyDown); _scope.Root.RegisterCallback<NavigationCancelEvent>(OnNavigationCancel);
            _scope.Root.RegisterCallback<GeometryChangedEvent>(OnGeometry);
            _scope.Root.RegisterCallback<FocusInEvent>(OnFocusIn);
            Render(); ApplyAppearance(Appearance());
            if (_abandon != null && _reopenConfirmation != null) _abandon.RestoreConfirmation(_reopenConfirmation);
            _reopenConfirmation = null;
            var sounds = GetComponent<OddfolkUISounds>();
            if (sounds != null) { sounds.AppearanceProfile = appearanceProfile; sounds.BindRoot(_scope.Root); }
            _focusNames.TryGetValue(_screen, out var focusName);
            var target = string.IsNullOrEmpty(focusName) ? null : _scope.Root.Q<VisualElement>(focusName);
            if (_abandon == null || !_abandon.IsOpen)
                FocusAfterLayout(target ?? (_screen == OddfolkAgentSampleScreen.Launcher ? (VisualElement)_openJournal : _screen == OddfolkAgentSampleScreen.Journal
                    ? _scope.Root.Q<Button>("journal-active") : _screen == OddfolkAgentSampleScreen.Shop ? _scope.Root.Q<Button>("shop-item-" + _presenter.SelectedItemId) : _scope.Root.Q<Button>("abandon-open")));
        }
        private void ResetDemo()
        {
            if (_demo == null || _presenter.Pending != null) return;
            startEmpty = !startEmpty; _presenter.Dispose(); _demo = new OddfolkDemoAgentAdapter(startEmpty); Connect(_demo);
            _noticeState.Reset(); Build();
        }
        private string[] ThemeNames() => new[] { T("skinEmber"), T("skinMoss"), T("skinDusk") };
        private string[] SizeNames() => new[] { T("sizeStandard"), T("sizeLarge"), T("sizeLargest") };
        private OddfolkSettings Appearance()
        { var s = OddfolkSettings.Defaults; s.locale = locale; s.skin = skin; s.textSize = textSize; s.highContrast = highContrast; s.reducedMotion = reducedMotion; return s.Normalized(); }
        public void ApplyAppearance(OddfolkSettings value)
        {
            value = value.Normalized(); locale = value.locale; skin = value.skin; textSize = value.textSize; highContrast = value.highContrast; reducedMotion = value.reducedMotion;
            if (_scope == null) return;
            _scope.ApplyAppearance(value); _scope.Root.EnableInClassList("locale-russian", locale == OddfolkLocale.Russian);
            _scope.Root.EnableInClassList("sample-stacked", _scope.Root.contentRect.width < 850 || textSize == 2);
            Render(); _scope.RefreshStructure();
        }
        private void Render()
        {
            if (_scope == null) return;
            _heading.text = T(_screen == OddfolkAgentSampleScreen.Launcher ? "sample.launcher.title" : _screen == OddfolkAgentSampleScreen.Shop ? "sample.shop.title" : _screen == OddfolkAgentSampleScreen.AbandonConfirmation ? "sample.abandon.title" : "sample.journal.title");
            _hint.text = T(_demo != null ? "sample.demo.hint" : "sample.adapter.hint");
            _appearance.text = T("sample.appearance"); _language.label = T("sample.language"); _language.SetValueWithoutNotify(LanguageNames[(int)locale]);
            _theme.label = T("sample.theme"); _scope.SetDropdownOptionsWithoutNotify(_theme, ThemeNames(), (int)skin);
            _size.label = T("sample.text.size"); _scope.SetDropdownOptionsWithoutNotify(_size, SizeNames(), textSize);
            _contrast.label = T("sample.contrast"); _contrast.SetValueWithoutNotify(highContrast);
            if (_demo != null)
            {
                _failNext.label = T("sample.fail.next"); _failNext.SetValueWithoutNotify(_demo.FailNext); _failNext.SetEnabled(_presenter.Pending == null);
                _longCopy.label = T("sample.demo.long.confirmation"); _longCopy.SetValueWithoutNotify(longConfirmationCopy);
                _emptyDemo.text = T(startEmpty ? "sample.demo.restore" : "sample.demo.empty"); _emptyDemo.SetEnabled(_presenter.Pending == null);
            }
            if (_openJournal != null) _openJournal.text = T("sample.journal.title");
            if (_openShop != null) _openShop.text = T("sample.shop.title");
            if (_openAbandon != null) _openAbandon.text = T("sample.abandon.title");
            _close.text = T("sample.back"); _close.style.display = _screen == OddfolkAgentSampleScreen.Launcher ? DisplayStyle.None : DisplayStyle.Flex;
            _journal?.Render(); _shop?.Render(); _abandon?.Render(); _notices?.Render();
        }
        private void OnOperationFinished(SampleOperation operation, bool accepted, string key)
        {
            // Replace only this host's own result; preserve the shared state's priority semantics.
            _noticeState.Dismiss("sample-result");
            _noticeState.Show(OddfolkNotice.Localized("sample-result", accepted ? OddfolkNoticeKind.Success : OddfolkNoticeKind.Error, key, locale), Time.unscaledTimeAsDouble); Render();
        }
        private void Update() { if (_noticeState.Tick(Time.unscaledTimeAsDouble)) _notices?.Render(); }
        private void OnGeometry(GeometryChangedEvent evt) => _scope?.Root.EnableInClassList("sample-stacked", evt.newRect.width < 850 || textSize == 2);
        private void SetModalOpen(bool open)
        { _noticeState.SetDeferred(open, Time.unscaledTimeAsDouble); _notices?.Render(); }
        private bool HasOpenDropdown()
        {
            bool found = false;
            _scope?.Root.panel?.visualTree.Query<VisualElement>(className: GenericDropdownMenu.ussClassName).ForEach(popup =>
            { if (popup.ClassListContains("component-popup") && popup.resolvedStyle.display != DisplayStyle.None && popup.resolvedStyle.visibility != Visibility.Hidden) found = true; });
            return found;
        }
        private void OnKeyDown(KeyDownEvent evt)
        { if (evt.keyCode != KeyCode.Escape || HasOpenDropdown()) return; evt.StopPropagation(); Open(OddfolkAgentSampleScreen.Launcher); }
        private void OnNavigationCancel(NavigationCancelEvent evt)
        { if (HasOpenDropdown()) return; evt.StopPropagation(); Open(OddfolkAgentSampleScreen.Launcher); }
        private void FocusAfterLayout(VisualElement target)
        {
            _focusJob?.Pause(); if (target == null || _scope == null) return;
            _focusJob = _scope.Root.schedule.Execute(() => { if (target.panel != null && target.enabledInHierarchy && target.resolvedStyle.display != DisplayStyle.None) target.Focus(); });
        }
        private void OnFocusIn(FocusInEvent evt)
        { var focused = evt.target as VisualElement; if (focused != null && !string.IsNullOrEmpty(focused.name)) _focusNames[_screen] = focused.name; }
        private void RememberFocus()
        { var focused = _scope?.Root.panel?.focusController.focusedElement as VisualElement; if (focused != null && _scope.Root.Contains(focused)) _focusNames[_screen] = focused.name; }
        private void ClearVisuals()
        {
            _focusJob?.Pause(); _focusJob = null;
            _appearance?.UnregisterValueChangedCallback(OnAppearanceExpansionChanged); _appearance = null;
            if (_abandon != null && _abandon.IsOpen) _reopenConfirmation = _abandon.ConfirmedQuestId;
            _journal?.Dispose(); _journal = null; _shop?.Dispose(); _shop = null; _abandon?.Dispose(); _abandon = null;
            _notices?.Dispose(); _notices = null;
            if (_scope != null)
            {
                _scope.Root.UnregisterCallback<KeyDownEvent>(OnKeyDown); _scope.Root.UnregisterCallback<NavigationCancelEvent>(OnNavigationCancel);
                _scope.Root.UnregisterCallback<GeometryChangedEvent>(OnGeometry); _scope.Root.UnregisterCallback<FocusInEvent>(OnFocusIn); _scope.Dispose(); _scope = null;
            }
            GetComponent<OddfolkUISounds>()?.BindRoot(null);
            _host?.RemoveFromHierarchy(); _host = null; _openJournal = _openShop = _openAbandon = null; _failNext = null; _longCopy = null; _emptyDemo = null;
        }
        private void OnAppearanceExpansionChanged(ChangeEvent<bool> evt)
        { if (evt.target == _appearance) _appearanceExpanded = evt.newValue; }
        private void OnCatalogChanged() => ApplyAppearance(Appearance());
        private void OnDisable() { OddfolkLocalization.CatalogChanged -= OnCatalogChanged; RememberFocus(); ClearVisuals(); }
        private void OnDestroy() { _presenter?.Dispose(); _presenter = null; }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    public enum OddfolkExpeditionPanel { Inventory, Map, Dialogue }
    public enum OddfolkDialoguePresentation { Scene, Portrait }
    public enum OddfolkExpeditionCommand { Inventory, Map, Dialogue, NextFocus, PreviousFocus, Submit, Back }

    /// <summary>
    /// Optional native UI sample. Owns only its root, paint and callbacks. No global input, movement,
    /// audio ownership, PlayerPrefs, scenes or settings persistence. Dispose from the host's OnDisable.
    /// </summary>
    public sealed class OddfolkExpeditionView : IDisposable
    {
        public VisualElement Root { get; }
        public OddfolkExpeditionStore Store { get; }
        public bool IsDisposed { get; private set; }
        public OddfolkExpeditionPanel Panel { get; private set; } = OddfolkExpeditionPanel.Dialogue;
        public OddfolkDialoguePresentation DialoguePresentation { get; private set; } = OddfolkDialoguePresentation.Portrait;
        /// <summary>A value copy of the current preview preferences, for a host to retain across remounts.</summary>
        public OddfolkSettings Appearance => _appearance;
        public event Action CloseRequested;
        private readonly Func<OddfolkExpeditionWorld, string, Texture2D> _art;
        private readonly bool _usesDefaultArt;
        private readonly List<Action> _unbind = new List<Action>();
        private readonly List<Button> _buttons = new List<Button>();
        private readonly List<OddfolkExpeditionNavIcon> _navIcons = new List<OddfolkExpeditionNavIcon>();
        private readonly Dictionary<Button, Action> _actions = new Dictionary<Button, Action>();
        private readonly Button[] _worlds = new Button[3], _tabs = new Button[3], _slots = new Button[6], _nodes = new Button[3];
        private readonly Label[] _slotNames = new Label[6], _slotKinds = new Label[6], _slotCounts = new Label[6], _fallbacks = new Label[6];
        private readonly Label[] _nodeNames = new Label[3], _nodeStatuses = new Label[3], _nodeActions = new Label[3];
        private readonly Label[] _mapLegendNames = new Label[3], _mapLegendStatuses = new Label[3];
        private readonly VisualElement[] _mapLegendRows = new VisualElement[3];
        // Top-left normalized coordinates are shared with the optional, text-free atlas artwork.
        private static readonly Vector2[] MapAnchors = { new Vector2(.18f, .62f), new Vector2(.55f, .37f), new Vector2(.83f, .22f) };
        private readonly VisualElement[] _routeLinks = new VisualElement[2];
        private readonly Image[] _slotArt = new Image[6];
        private readonly Image[] _nodeArt = new Image[3];
        private readonly VisualElement[] _inventoryRows = new VisualElement[6];
        private readonly VisualElement[] _panels = new VisualElement[3];
        private readonly Dictionary<Label, string> _labels = new Dictionary<Label, string>();
        private readonly Dictionary<Button, string> _copyButtons = new Dictionary<Button, string>();
        private readonly Button[] _languages = new Button[OddfolkLocales.Count], _presentations = new Button[2];
        private Image _backdrop, _detailArt, _portrait, _sceneKeeper, _mapArt, _landmarkArt;
        private Label _title, _windowTitle, _genre, _objective, _location, _energy, _detailTitle, _detailCopy, _detailCount, _detailReason;
        private Label _landmarkTitle, _landmarkStatus, _landmarkReason, _keeper, _role, _speech, _feedback;
        private Button _equip, _use, _find, _visit, _collect, _resolve, _ask, _accept, _return, _later, _meetKeeper;
        private VisualElement _resetPrompt, _presentationOptions, _sceneStage, _sceneContact, _previewControls;
        private VisualElement _inventory, _inventoryGrid, _map, _mapRoute, _gameFrame, _preview, _windowChrome, _summary;
        private int _inventoryColumns;
        private Label _sceneFallback;
        private Button _close;
        private Button _resetButton, _resetCancel, _previewToggle;
        private ProgressBar _progress;
        private ScrollView _scroll, _pageScroll;
        private IVisualElementScheduledItem _pendingPreviewScroll;
        private IVisualElementScheduledItem _pendingWindowFocusScroll;
        private OddfolkControlStyling _styling;
        private OddfolkSettings _appearance;
        private bool _asking, _previewExpanded;
        private int _backFrame = -1;
        private OddfolkExpeditionWorld _renderedWorld;
        private OddfolkExpeditionPack Pack => OddfolkExpeditionContent.Pack(Store.World);
        private string T(string key) => OddfolkExpeditionContent.Text(key, _appearance.locale);
        private string P(string key) => Pack.Text(key, _appearance.locale);
        private string Name(OddfolkExpeditionLandmark id) => Pack.Landmark(id, _appearance.locale);

        /// <param name="art">Optional art resolver keys: tool, key, resource, tonic, reward, empty, portrait, sceneKeeper, background, map. Map art has no baked labels or markers. Null images retain readable text.</param>
        /// <param name="fontStyle">The host's generated Underdog TextCore stylesheet. PanelSettings/TextSettings remain host-owned.</param>
        public static OddfolkExpeditionView Mount(VisualElement host, OddfolkExpeditionStore store = null,
            OddfolkSettings? appearance = null, Func<OddfolkExpeditionWorld, string, Texture2D> art = null, StyleSheet fontStyle = null) =>
            new OddfolkExpeditionView(host, store ?? new OddfolkExpeditionStore(), appearance ?? OddfolkSettings.Defaults, art, fontStyle);

        private OddfolkExpeditionView(VisualElement host, OddfolkExpeditionStore store, OddfolkSettings appearance,
            Func<OddfolkExpeditionWorld, string, Texture2D> art, StyleSheet fontStyle)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            var common = Resources.Load<StyleSheet>("OddfolkUI/Oddfolk");
            var extension = Resources.Load<StyleSheet>("OddfolkUI/OddfolkExpedition");
            if (common == null || extension == null)
                throw new InvalidOperationException("Keep Oddfolk.uss and OddfolkExpedition.uss in Resources/OddfolkUI.");
            Store = store;
            _usesDefaultArt = art == null;
            _art = art ?? DefaultArt;
            _appearance = appearance.Normalized();
            Root = new VisualElement { name = "oddExpedition", focusable = true };
            Root.AddToClassList("odd-root");
            Root.AddToClassList("expedition-root");
            Root.styleSheets.Add(common);
            Root.styleSheets.Add(extension);
            if (fontStyle != null) Root.styleSheets.Add(fontStyle);
            Build();
            ApplyAppearance(_appearance);
            Store.Changed += OnStateChanged;
            OddfolkLocalization.CatalogChanged += Render;
            Root.RegisterCallback<AttachToPanelEvent>(OnAttach);
            Root.RegisterCallback<DetachFromPanelEvent>(OnDetach);
            Root.RegisterCallback<GeometryChangedEvent>(OnGeometry);
            Root.RegisterCallback<KeyDownEvent>(OnKeyDown);
            Root.RegisterCallback<NavigationCancelEvent>(OnCancel);
            host.Add(Root);
        }

        private void Build()
        {
            _backdrop = Art(Root, "expedition-backdrop");
            _backdrop.scaleMode = ScaleMode.ScaleAndCrop;
            var scroll = _scroll = new ScrollView(ScrollViewMode.Vertical) { name = "expeditionScroll" };
            scroll.AddToClassList("settings-scroll");
            scroll.AddToClassList("expedition-scroll");
            Root.Add(scroll);
            var preview = _preview = Box(scroll.contentContainer, "expedition-preview", "expedition-reading-zone");
            preview.name = "expeditionPreview";
            _previewToggle = Button(preview, "togglePreviewControls", TogglePreviewControls);
            _previewToggle.AddToClassList("expedition-preview-toggle");
            _previewToggle.AddToClassList("compact");
            _previewToggle.AddToClassList("subtle");
            _previewToggle.RegisterCallback<FocusInEvent>(OnPreviewFocus);
            scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(OnPreviewScrollGeometry);
            scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(OnWindowGeometry);
            _previewToggle.RegisterCallback<GeometryChangedEvent>(OnWindowGeometry);
            scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(OnPreviewScrollGeometry);
            _unbind.Add(() => _previewToggle.UnregisterCallback<FocusInEvent>(OnPreviewFocus));
            _unbind.Add(() => scroll.contentViewport.UnregisterCallback<GeometryChangedEvent>(OnPreviewScrollGeometry));
            _unbind.Add(() => scroll.contentViewport.UnregisterCallback<GeometryChangedEvent>(OnWindowGeometry));
            _unbind.Add(() => _previewToggle.UnregisterCallback<GeometryChangedEvent>(OnWindowGeometry));
            _unbind.Add(() => scroll.contentContainer.UnregisterCallback<GeometryChangedEvent>(OnPreviewScrollGeometry));
            _previewControls = Box(preview, "expedition-preview-controls", "expedition-hidden");
            _previewControls.name = "expeditionPreviewControls";
            Text(_previewControls, "expedition-small", "preview");
            var previewRow = Box(_previewControls, "expedition-preview-row");
            var worldGroup = Box(previewRow, "expedition-preview-world");
            Text(worldGroup, "expedition-small", "world");
            var worldRow = Box(worldGroup, "expedition-row");
            for (var i = 0; i < 3; i++)
            {
                var world = (OddfolkExpeditionWorld)i;
                _worlds[i] = Button(worldRow, "world" + world, () => Store.SelectWorld(world));
            }
            var languageGroup = Box(previewRow, "expedition-preview-language");
            Text(languageGroup, "expedition-small", "language");
            var languageRow = Box(languageGroup, "expedition-row");
            for (var i = 0; i < OddfolkLocales.Count; i++)
            {
                var locale = (OddfolkLocale)i;
                _languages[i] = Button(languageRow, "preview" + locale, () => SetPreviewLocale(locale));
                _languages[i].text = OddfolkLocales.DisplayNames()[i];
            }
            _presentationOptions = Box(_previewControls, "expedition-presentation-options");
            Text(_presentationOptions, "expedition-small", "presentation");
            var presentationRow = Box(_presentationOptions, "expedition-row");
            _presentations[0] = Button(presentationRow, "dialogueScene", () => SetDialoguePresentation(OddfolkDialoguePresentation.Scene), "sceneDialogue");
            _presentations[1] = Button(presentationRow, "dialoguePortrait", () => SetDialoguePresentation(OddfolkDialoguePresentation.Portrait), "portraitDialogue");
            Text(_previewControls, "expedition-small", "mapNote");
            var footer = Box(_previewControls, "expedition-preview-footer");
            Text(footer, "expedition-small", "memoryOnly");
            _resetButton = Button(footer, "requestReset", () => { SetHidden(_resetPrompt, false); _resetCancel.Focus(); }, "reset");
            _resetPrompt = Box(_previewControls, "expedition-reset", "expedition-reading-zone", "expedition-hidden");
            Text(_resetPrompt, "expedition-copy", "resetCopy");
            var resetActions = Box(_resetPrompt, "expedition-row");
            _resetCancel = Button(resetActions, "cancelReset", CloseReset, "cancel");
            Button(resetActions, "confirmReset", () => { CloseReset(); Dispatch(OddfolkExpeditionAction.Reset); }, "resetConfirm");
            var gameFrame = _gameFrame = Box(scroll.contentContainer, "expedition-game-frame");
            gameFrame.name = "expeditionGameFrame";
            var panel = Box(gameFrame, "paper-panel", "expedition-panel");
            panel.name = "expeditionWindow";
            var chrome = _windowChrome = Box(panel, "expedition-window-chrome");
            chrome.name = "expeditionWindowChrome";
            Box(chrome, "settings-lantern-emblem", "expedition-window-emblem").pickingMode = PickingMode.Ignore;
            var heading = Box(chrome, "expedition-window-heading");
            _title = Text(heading, "expedition-small");
            _windowTitle = Text(heading, "expedition-title");
            _close = Button(chrome, "closeExpedition", () => CloseRequested?.Invoke());
            _close.AddToClassList("expedition-window-close");
            _close.AddToClassList("icon-button");
            _close.AddToClassList("quiet-action");
            Box(_close, "ui-icon", "icon-x").pickingMode = PickingMode.Ignore;
            var summary = _summary = Box(panel, "expedition-summary");
            summary.name = "expeditionSummary";
            chrome.Insert(chrome.childCount - 1, summary);
            _genre = Text(_previewControls, "expedition-small");
            _objective = Text(summary, "expedition-copy");
            _progress = new ProgressBar { lowValue = 0, highValue = OddfolkExpeditionState.Required };
            _progress.AddToClassList("progress");
            summary.Add(_progress);
            var summaryMeta = Box(summary, "expedition-summary-meta");
            _location = Text(summaryMeta, "expedition-small");
            _energy = Text(summaryMeta, "expedition-small");
            var tabs = Box(panel, "expedition-hud-navigation");
            tabs.name = "expeditionHudNavigation";
            Divider(panel, "expedition-header-divider");
            tabs.RegisterCallback<KeyDownEvent>(OnNavigationKeyDown);
            tabs.RegisterCallback<NavigationMoveEvent>(OnNavigationMove);
            _unbind.Add(() => tabs.UnregisterCallback<KeyDownEvent>(OnNavigationKeyDown));
            _unbind.Add(() => tabs.UnregisterCallback<NavigationMoveEvent>(OnNavigationMove));
            _pageScroll = new ScrollView(ScrollViewMode.Vertical) { name = "expeditionPageScroll" };
            _pageScroll.AddToClassList("settings-scroll");
            _pageScroll.AddToClassList("expedition-page-scroll");
            _pageScroll.verticalScrollerVisibility = ScrollerVisibility.AlwaysVisible;
            panel.Add(_pageScroll);
            panel.RegisterCallback<FocusInEvent>(OnWindowFocus, TrickleDown.TrickleDown);
            _unbind.Add(() => panel.UnregisterCallback<FocusInEvent>(OnWindowFocus, TrickleDown.TrickleDown));
            var keys = new[] { "inventory", "map", "dialogue" };
            var shortKeys = new[] { "navBag", "navMap", "navTalk" };
            for (var i = 0; i < 3; i++)
            {
                var target = (OddfolkExpeditionPanel)i;
                var tab = _tabs[i] = Button(tabs, "tab" + target, () => ShowPanel(target));
                tab.AddToClassList("subtle");
                tab.AddToClassList("expedition-hud-action");
                if (i == 2) tab.AddToClassList("expedition-hud-action-last");
                var emblem = Box(tab, "expedition-hud-emblem");
                emblem.pickingMode = PickingMode.Ignore;
                var icon = new OddfolkExpeditionNavIcon(target) { name = "tab" + target + "Icon" };
                emblem.Add(icon);
                _navIcons.Add(icon);
                Text(tab, "expedition-hud-label", i == 1 ? "navMap" : keys[i]).AddToClassList("expedition-hud-label-full");
                Text(tab, "expedition-hud-label", shortKeys[i]).AddToClassList("expedition-hud-label-short");
                _panels[i] = Box(_pageScroll.contentContainer, "expedition-section");
            }
            _panels[0].AddToClassList("expedition-inventory");
            BuildInventory(_panels[0]);
            BuildMap(_panels[1]);
            BuildDialogue(_panels[2]);
            _feedback = Text(_pageScroll.contentContainer, "expedition-copy");
            _feedback.name = "expeditionFeedback";
            _feedback.AddToClassList("expedition-feedback");
        }
        private void BuildInventory(VisualElement parent)
        {
            _inventory = parent;
            parent.name = "expeditionInventory";
            var grid = _inventoryGrid = Box(parent, "expedition-grid");
            grid.name = "expeditionInventoryGrid";
            // Explicit, content-sized rows keep the full grid in normal flow at every text size.
            // A wrapped grid inside a wrapped inventory can stretch rows beyond its measured height.
            for (var i = 0; i < _inventoryRows.Length; i++)
            {
                _inventoryRows[i] = Box(grid, "expedition-inventory-row");
                _inventoryRows[i].name = "expeditionInventoryRow" + i;
            }
            for (var i = 0; i < 6; i++)
            {
                var item = (OddfolkExpeditionItem)i;
                var slot = _slots[i] = Button(_inventoryRows[i / 3], "item" + item, () => Dispatch(OddfolkExpeditionAction.SelectItem, item));
                slot.AddToClassList("expedition-slot");
                slot.AddToClassList("material-card");
                _slotKinds[i] = Text(slot, "expedition-slot-kind");
                _slotArt[i] = Art(slot, "expedition-art");
                _fallbacks[i] = Text(slot, "expedition-art-fallback");
                _slotNames[i] = Text(slot, "expedition-slot-text");
                _slotNames[i].AddToClassList("expedition-slot-name");
                _slotCounts[i] = Text(slot, "expedition-slot-text");
                _slotCounts[i].AddToClassList("expedition-slot-count");
            }
            SetInventoryColumns(3);
            var detail = Box(parent, "expedition-detail");
            detail.name = "expeditionInventoryDetail";
            var copy = Box(detail, "expedition-detail-copy");
            _detailArt = Art(copy, "expedition-detail-art");
            _detailArt.name = "expeditionSelectedItemArt";
            _detailTitle = Text(copy, "expedition-title");
            _detailCount = Text(copy, "expedition-small");
            _detailCopy = Text(copy, "expedition-copy");
            Divider(copy, "expedition-detail-divider");
            _detailReason = Text(copy, "expedition-small");
            var actions = Box(copy, "expedition-action-list");
            _equip = Button(actions, "equipTool", () => Dispatch(OddfolkExpeditionAction.Equip));
            _use = Button(actions, "useTonic", () => Dispatch(OddfolkExpeditionAction.UseTonic), "use");
            _find = Button(actions, "findResource", () => { Dispatch(OddfolkExpeditionAction.SelectLandmark, landmark: OddfolkExpeditionLandmark.Resource); ShowPanel(OddfolkExpeditionPanel.Map); }, "showMap");
            _equip.AddToClassList("primary");
            _use.AddToClassList("primary");
            parent.RegisterCallback<GeometryChangedEvent>(OnInventoryGeometry);
            grid.RegisterCallback<GeometryChangedEvent>(OnInventoryGeometry);
            _unbind.Add(() => parent.UnregisterCallback<GeometryChangedEvent>(OnInventoryGeometry));
            _unbind.Add(() => grid.UnregisterCallback<GeometryChangedEvent>(OnInventoryGeometry));
        }
        private void BuildMap(VisualElement parent)
        {
            _map = parent;
            parent.name = "expeditionMap";
            parent.AddToClassList("expedition-map");
            var atlas = Box(parent, "expedition-map-atlas");
            var route = _mapRoute = Box(atlas, "expedition-map-route");
            route.name = "expeditionMapRoute";
            _mapArt = Art(route, "expedition-map-canvas");
            _mapArt.name = "expeditionMapArt";
            _mapArt.scaleMode = ScaleMode.StretchToFill;
            for (var i = 0; i < 3; i++)
            {
                if (i > 0)
                {
                    var link = _routeLinks[i - 1] = Box(route, "expedition-map-connector");
                    link.name = "routeLink" + i;
                    link.pickingMode = PickingMode.Ignore;
                    Box(link, "expedition-route-segment").pickingMode = PickingMode.Ignore;
                    Box(link, "expedition-route-joint").pickingMode = PickingMode.Ignore;
                    Box(link, "expedition-route-segment").pickingMode = PickingMode.Ignore;
                }
                var landmark = (OddfolkExpeditionLandmark)i;
                var node = _nodes[i] = Button(route, "node" + landmark, () => Dispatch(OddfolkExpeditionAction.SelectLandmark, landmark: landmark));
                // A native Button remains the complete map target. Its small marker and caption
                // are styled together without painting a rectangular inventory card over the atlas.
                node.RemoveFromClassList("button");
                node.AddToClassList("expedition-map-node");
                node.AddToClassList("expedition-map-node-" + landmark.ToString().ToLowerInvariant());
                var visual = Box(node, "expedition-map-visual");
                visual.pickingMode = PickingMode.Ignore;
                _nodeArt[i] = Art(visual, "expedition-map-art");
                _nodeArt[i].name = "node" + landmark + "Art";
                Text(visual, "expedition-map-number").text = (i + 1).ToString("00");
                var copy = Box(node, "expedition-map-copy", "expedition-map-caption");
                copy.pickingMode = PickingMode.Ignore;
                _nodeNames[i] = Text(copy, "expedition-map-name");
                _nodeStatuses[i] = Text(copy, "expedition-map-status");
                _nodeActions[i] = Text(copy, "expedition-map-action");
            }
            var legend = Box(atlas, "expedition-map-legend");
            legend.name = "expeditionMapLegend";
            for (var i = 0; i < 3; i++)
            {
                var row = _mapLegendRows[i] = Box(legend, "expedition-map-legend-row");
                Text(row, "expedition-map-legend-number").text = (i + 1).ToString("00");
                var copy = Box(row, "expedition-map-legend-copy");
                _mapLegendNames[i] = Text(copy, "expedition-map-name");
                _mapLegendStatuses[i] = Text(copy, "expedition-map-status");
            }
            var detail = Box(parent, "expedition-map-detail");
            detail.name = "expeditionMapDetail";
            _landmarkArt = Art(detail, "expedition-landmark-art");
            _landmarkArt.name = "expeditionLandmarkArt";
            _landmarkArt.scaleMode = ScaleMode.ScaleAndCrop;
            _landmarkTitle = Text(detail, "expedition-title");
            _landmarkTitle.name = "expeditionLandmarkTitle";
            _landmarkStatus = Text(detail, "expedition-small");
            _landmarkStatus.name = "expeditionLandmarkStatus";
            Divider(detail, "expedition-detail-divider");
            _landmarkReason = Text(detail, "expedition-copy");
            _landmarkReason.name = "expeditionLandmarkReason";
            var actions = Box(detail, "expedition-action-list");
            _meetKeeper = Button(actions, "meetKeeper", () =>
            {
                ShowPanel(OddfolkExpeditionPanel.Dialogue);
                var firstAnswer = _accept.enabledInHierarchy ? _accept : _ask;
                _pageScroll.ScrollTo(firstAnswer);
                firstAnswer.Focus();
            }, "meetKeeper");
            _visit = Button(actions, "visitLandmark", () => Dispatch(OddfolkExpeditionAction.Visit, landmark: Store.State.SelectedLandmark), "visit");
            _collect = Button(actions, "collectResource", () => Dispatch(OddfolkExpeditionAction.Collect));
            _resolve = Button(actions, "resolveGoal", () => Dispatch(OddfolkExpeditionAction.Resolve));
            _visit.AddToClassList("primary");
            _resolve.AddToClassList("primary");
            parent.RegisterCallback<GeometryChangedEvent>(OnMapGeometry);
            route.RegisterCallback<GeometryChangedEvent>(OnMapGeometry);
            _unbind.Add(() => parent.UnregisterCallback<GeometryChangedEvent>(OnMapGeometry));
            _unbind.Add(() => route.UnregisterCallback<GeometryChangedEvent>(OnMapGeometry));
        }
        private void BuildDialogue(VisualElement parent)
        {
            parent.AddToClassList("expedition-conversation-section");
            _sceneStage = Box(parent, "expedition-scene-stage");
            _sceneStage.name = "expeditionSceneStage";
            var actor = Box(_sceneStage, "expedition-scene-actor");
            actor.pickingMode = PickingMode.Ignore;
            _sceneContact = Box(actor, "expedition-scene-contact");
            _sceneContact.pickingMode = PickingMode.Ignore;
            _sceneKeeper = Art(actor, "expedition-scene-keeper");
            _sceneKeeper.tintColor = new Color(0.88f, 0.88f, 0.90f, 1f);
            _sceneKeeper.name = "expeditionSceneKeeper";
            _sceneFallback = Text(_sceneStage, "expedition-scene-fallback");
            var dialogue = Box(parent, "expedition-dialogue");
            dialogue.name = "expeditionConversation";
            _portrait = Art(dialogue, "expedition-portrait");
            var copy = Box(dialogue, "expedition-speech");
            _keeper = Text(copy, "expedition-title");
            _keeper.AddToClassList("expedition-speaker-name");
            _role = Text(copy, "expedition-small");
            _role.AddToClassList("expedition-speaker-role");
            Divider(copy, "expedition-dialogue-divider");
            _speech = Text(copy, "expedition-copy");
            _speech.name = "expeditionSpeech";
            var actions = Box(copy, "expedition-action-list", "expedition-dialogue-actions");
            actions.name = "expeditionDialogueActions";
            _ask = Button(actions, "askKeeper", () => { _asking = true; Render(); }, "ask");
            _ask.AddToClassList("subtle");
            _accept = Button(actions, "acceptQuest", () => { _asking = false; Dispatch(OddfolkExpeditionAction.Accept); }, "accept");
            _return = Button(actions, "returnQuest", () => { _asking = false; Dispatch(OddfolkExpeditionAction.Return); }, "return");
            _accept.AddToClassList("primary");
            _return.AddToClassList("primary");
            _later = Button(actions, "leaveConversation", () => { _asking = false; ShowPanel(OddfolkExpeditionPanel.Map); }, "later");
            _later.AddToClassList("expedition-final-answer");
            _later.AddToClassList("subtle");
        }

        /// <summary>Designer style only; game data, preferences, audio and panel ownership stay with the host.</summary>
        public void ApplyDesignProfile(OddfolkAppearanceProfile profile)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(OddfolkExpeditionView));
            _designProfile?.RemoveFrom(Root);
            _designProfile = profile;
            _designProfile?.ApplyTo(Root);
            _styling?.Refresh();
        }
        private OddfolkAppearanceProfile _designProfile;

        public void ApplyAppearance(OddfolkSettings appearance)
        {
            ThrowIfDisposed();
            _appearance = appearance.Normalized();
            foreach (OddfolkSkin skin in Enum.GetValues(typeof(OddfolkSkin)))
                Root.EnableInClassList(OddfolkSkins.ClassName(skin), skin == _appearance.skin);
            Root.EnableInClassList("high-contrast", _appearance.highContrast);
            Root.EnableInClassList("reduced-motion", _appearance.reducedMotion);
            Root.EnableInClassList("text-large", _appearance.textSize == 1);
            Root.EnableInClassList("text-largest", _appearance.textSize == 2);
            Root.EnableInClassList("locale-russian", _appearance.locale == OddfolkLocale.Russian);
            _designProfile?.RefreshScope(Root);
            UpdateResponsiveLayout();
            Render();
        }
        public void ShowPanel(OddfolkExpeditionPanel panel)
        {
            ThrowIfDisposed();
            if ((int)panel < 0 || (int)panel > 2) throw new ArgumentOutOfRangeException(nameof(panel));
            Panel = panel;
            _asking = false;
            Render();
            _pageScroll.scrollOffset = Vector2.zero;
            _tabs[(int)panel].Focus();
        }
        /// <summary>Call after the host makes this view visible. Does not change the current conversation or model.</summary>
        public void FocusCurrentPanel()
        {
            ThrowIfDisposed();
            _tabs[(int)Panel].Focus();
        }
        /// <summary>View-only layout choice. Keeps the current speaker branch, world and reducer state.</summary>
        public void SetDialoguePresentation(OddfolkDialoguePresentation presentation)
        {
            ThrowIfDisposed();
            if (presentation != OddfolkDialoguePresentation.Scene && presentation != OddfolkDialoguePresentation.Portrait)
                throw new ArgumentOutOfRangeException(nameof(presentation));
            DialoguePresentation = presentation;
            Render();
        }
        private void SetPreviewLocale(OddfolkLocale locale)
        {
            var appearance = _appearance;
            appearance.locale = locale;
            ApplyAppearance(appearance);
        }
        private void TogglePreviewControls()
        {
            _previewExpanded = !_previewExpanded;
            var focused = Root.panel?.focusController.focusedElement as VisualElement;
            var restoreFocus = !_previewExpanded && focused != null && _previewControls.Contains(focused);
            if (!_previewExpanded) SetHidden(_resetPrompt, true);
            RenderPreviewControls();
            _styling?.Refresh();
            if (restoreFocus) _previewToggle.Focus();
            SchedulePreviewScrollToStart();
        }
        private void OnPreviewFocus(FocusInEvent evt)
        {
            if (evt.target == _previewToggle) SchedulePreviewScrollToStart();
        }
        private void OnWindowFocus(FocusInEvent evt)
        {
            _pendingWindowFocusScroll?.Pause();
            var target = evt.target as VisualElement;
            _pendingWindowFocusScroll = Root.schedule.Execute(() =>
            {
                _pendingWindowFocusScroll = null;
                if (IsDisposed || target == null || Root.panel?.focusController.focusedElement != target) return;
                // The native inner ScrollView reveals its child, but does not reveal
                // that viewport through the outer preview scroller. Resolve inside out.
                if (_pageScroll.Contains(target)) _pageScroll.ScrollTo(target);
                _scroll.ScrollTo(target);
            });
        }
        private void OnPreviewScrollGeometry(GeometryChangedEvent evt)
        {
            if (Root.panel?.focusController.focusedElement == _previewToggle) SchedulePreviewScrollToStart();
        }
        private void SchedulePreviewScrollToStart()
        {
            _pendingPreviewScroll?.Pause();
            _pendingPreviewScroll = Root.schedule.Execute(() =>
            {
                _pendingPreviewScroll = null;
                if (IsDisposed || Root.panel?.focusController.focusedElement != _previewToggle) return;
                // Preserve the first control's focus-ring padding after native focus scrolling and layout.
                _scroll.scrollOffset = new Vector2(_scroll.scrollOffset.x, 0f);
            });
        }
        private void RenderPreviewControls()
        {
            SetHidden(_previewControls, !_previewExpanded);
            _previewToggle.text = T(_previewExpanded ? "hidePreview" : "showPreview");
            _previewToggle.EnableInClassList("selected-tab", _previewExpanded);
        }
        private void OnStateChanged()
        {
            if (_renderedWorld != Store.World) { _asking = false; SetHidden(_resetPrompt, true); }
            Render();
        }
        private void Dispatch(OddfolkExpeditionAction action, OddfolkExpeditionItem item = OddfolkExpeditionItem.Tool,
            OddfolkExpeditionLandmark landmark = OddfolkExpeditionLandmark.Keeper) => Store.Dispatch(action, item, landmark);

        private void Render()
        {
            var focus = Root.panel?.focusController.focusedElement as Button;
            var state = Store.State;
            _renderedWorld = Store.World;
            for (var i = 0; i < 3; i++)
            {
                var world = (OddfolkExpeditionWorld)i;
                _worlds[i].text = OddfolkExpeditionContent.Pack(world).Text("title", _appearance.locale);
                _worlds[i].EnableInClassList("selected-tab", world == Store.World);
                Root.EnableInClassList("expedition-" + world.ToString().ToLowerInvariant(), world == Store.World);
                _tabs[i].EnableInClassList("is-current", i == (int)Panel);
                _tabs[i].EnableInClassList("selected-tab", i == (int)Panel);
                _tabs[i].tooltip = T(i == 0 ? "inventory" : i == 1 ? "map" : "dialogue") + ", " +
                    T(i == 0 ? "navBag" : i == 1 ? "navMap" : "navTalk");
                SetHidden(_panels[i], i != (int)Panel);
            }
            foreach (var entry in _labels) entry.Key.text = T(entry.Value);
            foreach (var entry in _copyButtons) entry.Key.text = T(entry.Value);
            RenderPreviewControls();
            var sceneDialogue = Panel == OddfolkExpeditionPanel.Dialogue && DialoguePresentation == OddfolkDialoguePresentation.Scene;
            Root.EnableInClassList("expedition-scene-dialogue", sceneDialogue);
            Root.EnableInClassList("expedition-dialogue-active", Panel == OddfolkExpeditionPanel.Dialogue);
            SetHidden(_presentationOptions, Panel != OddfolkExpeditionPanel.Dialogue);
            SetHidden(_sceneStage, !sceneDialogue || state.Location != OddfolkExpeditionLandmark.Keeper);
            for (var i = 0; i < _languages.Length; i++)
                _languages[i].EnableInClassList("selected-tab", i == (int)_appearance.locale);
            for (var i = 0; i < _presentations.Length; i++)
                _presentations[i].EnableInClassList("selected-tab", i == (int)DialoguePresentation);
            _title.text = P("title");
            _windowTitle.text = T(Panel == OddfolkExpeditionPanel.Inventory ? "inventory" : Panel == OddfolkExpeditionPanel.Map ? "map" : "dialogue");
            _close.text = string.Empty;
            _close.tooltip = T("close");
            _genre.text = P("genre");
            // Keep the progress fraction together when long localized context wraps.
            var progressCount = state.Progress + "\u00A0/\u00A0" + OddfolkExpeditionState.Required;
            _objective.text = P("quest") + " · " + T(Objective(state)) + " · " + progressCount;
            _progress.value = state.Progress;
            _progress.title = progressCount;
            _location.text = T("location") + ": " + Name(state.Location);
            _energy.text = P("energy") + ": " + state.Charge + " / 100";
            _backdrop.image = _usesDefaultArt && sceneDialogue
                ? DefaultArt(Store.World, "sceneBackground") : _art(Store.World, "background");
            _portrait.image = _art(Store.World, "portrait");
            SetHidden(_backdrop, _backdrop.image == null);
            SetHidden(_portrait, sceneDialogue || _portrait.image == null);
            Root.EnableInClassList("expedition-has-portrait", !sceneDialogue && _portrait.image != null);
            _sceneKeeper.image = _art(Store.World, "sceneKeeper");
            SetHidden(_sceneKeeper, _sceneKeeper.image == null);
            SetHidden(_sceneContact, _sceneKeeper.image == null);
            _sceneFallback.text = P("keeper") + " · " + P("role");
            SetHidden(_sceneFallback, _sceneKeeper.image != null);
            RenderInventory(state);
            RenderMap(state);
            _keeper.text = P("keeper");
            _role.text = P("role");
            _speech.text = state.Location != OddfolkExpeditionLandmark.Keeper ? T("away") : _asking ? P("answer") + "\n\n" + P("hint") :
                state.Phase == OddfolkExpeditionPhase.Unmet ? P("intro") : state.Phase == OddfolkExpeditionPhase.Complete ? P("thanks") :
                state.Phase == OddfolkExpeditionPhase.Restored ? T("returnDialogue") : state.Ready ? T("readyDialogue") : T("progressDialogue");
            _ask.text = P("ask");
            _accept.text = P("accept");
            _ask.SetEnabled(state.Location == OddfolkExpeditionLandmark.Keeper);
            _accept.SetEnabled(state.CanAccept);
            _return.SetEnabled(state.CanReturn);
            SetHidden(_accept, state.Phase != OddfolkExpeditionPhase.Unmet);
            SetHidden(_return, state.Phase != OddfolkExpeditionPhase.Restored);
            _later.text = T(state.Phase == OddfolkExpeditionPhase.Complete ? "goodbye" : "later");
            _feedback.text = Feedback(Store.LastEvent);
            SetHidden(_feedback, string.IsNullOrEmpty(_feedback.text));
            _feedback.EnableInClassList("expedition-error", Store.LastError);
            _styling?.Refresh();
            foreach (var icon in _navIcons) icon.MarkDirtyRepaint();
            if (focus != null && Root.Contains(focus) && !CanFocus(focus)) _tabs[(int)Panel].Focus();
        }
        private void RenderInventory(OddfolkExpeditionState state)
        {
            var kinds = new[] { "equipment", "key", "material", "consumable", "keepsake", "empty" };
            for (var i = 0; i < 6; i++)
            {
                var item = (OddfolkExpeditionItem)i;
                _slotNames[i].text = Pack.Item(item, _appearance.locale);
                _slotKinds[i].text = T(kinds[i]);
                _slotCounts[i].text = item == OddfolkExpeditionItem.Reward && state.Count(item) == 0 ? T("locked") :
                    item == OddfolkExpeditionItem.Empty ? T("noItem") :
                    item == OddfolkExpeditionItem.Tool && state.Equipped ? T("equipped") : T("quantity") + ": " + state.Count(item);
                _slots[i].EnableInClassList("is-selected", state.SelectedItem == item);
                _slots[i].EnableInClassList("is-equipped", item == OddfolkExpeditionItem.Tool && state.Equipped);
                _slots[i].EnableInClassList("is-locked", item == OddfolkExpeditionItem.Reward && state.Count(item) == 0);
                _slots[i].EnableInClassList("is-empty", item == OddfolkExpeditionItem.Empty);
                _slots[i].tooltip = _slotNames[i].text + " · " + _slotKinds[i].text + " · " + _slotCounts[i].text + " · " + T("inspect");
                _slotArt[i].image = _art(Store.World, item.ToString().ToLowerInvariant());
                _slotArt[i].EnableInClassList("expedition-art-unowned", item == OddfolkExpeditionItem.Reward && state.Count(item) == 0);
                SetHidden(_slotArt[i], _slotArt[i].image == null);
                SetHidden(_fallbacks[i], _slotArt[i].image != null);
                _fallbacks[i].text = item == OddfolkExpeditionItem.Tonic ? "+40" : item == OddfolkExpeditionItem.Reward ? "?" : item == OddfolkExpeditionItem.Empty ? "—" : (i + 1).ToString();
            }
            var selected = state.SelectedItem;
            _detailTitle.text = Pack.Item(selected, _appearance.locale);
            _detailCopy.text = Pack.Description(selected, _appearance.locale);
            _detailCount.text = T(kinds[(int)selected]) + " · " + T("quantity") + ": " + state.Count(selected);
            _detailArt.image = _art(Store.World, selected.ToString().ToLowerInvariant());
            SetHidden(_detailArt, _detailArt.image == null);
            _detailArt.EnableInClassList("expedition-art-unowned", selected == OddfolkExpeditionItem.Reward && state.Count(selected) == 0);
            _detailReason.text = selected == OddfolkExpeditionItem.Key ? T("keyKept") :
                selected == OddfolkExpeditionItem.Tonic ? T(state.Tonics == 0 ? "emptyStack" : state.Charge == 100 ? "full" : "restoreHint") :
                selected == OddfolkExpeditionItem.Reward && state.Count(selected) == 0 ? T("rewardLocked") :
                selected == OddfolkExpeditionItem.Empty ? T("noItem") : string.Empty;
            SetHidden(_detailReason, string.IsNullOrEmpty(_detailReason.text));
            _equip.text = T(state.Equipped ? "unequip" : "equip");
            SetHidden(_equip, selected != OddfolkExpeditionItem.Tool);
            SetHidden(_use, selected != OddfolkExpeditionItem.Tonic);
            _use.SetEnabled(state.CanUseTonic);
            SetHidden(_find, selected != OddfolkExpeditionItem.Resource);
        }
        private void RenderMap(OddfolkExpeditionState state)
        {
            _mapArt.image = _art(Store.World, "map");
            SetHidden(_mapArt, _mapArt.image == null);
            Root.EnableInClassList("expedition-map-has-art", _mapArt.image != null);
            for (var i = 0; i < 3; i++)
            {
                var id = (OddfolkExpeditionLandmark)i;
                var current = state.Location == id;
                var locked = state.IsLocked(id);
                var selectedNode = state.SelectedLandmark == id;
                var status = T(current ? "current" : locked ? "locked" : state.HasVisited(id) ? "visited" : "available");
                _nodeNames[i].text = Name(id);
                _nodeStatuses[i].text = status;
                _nodeActions[i].text = T(selectedNode ? "selected" : "inspect");
                _mapLegendNames[i].text = Name(id);
                _mapLegendStatuses[i].text = status + (selectedNode ? " · " + T("selected") : string.Empty);
                _mapLegendRows[i].EnableInClassList("is-selected", selectedNode);
                _nodeArt[i].image = _art(Store.World, i == 0 ? "portrait" : i == 1 ? "resource" : "key");
                SetHidden(_nodeArt[i], _nodeArt[i].image == null);
                // Inspection is intentionally available for locked nodes; travel stays model-gated below.
                _nodes[i].EnableInClassList("is-selected", selectedNode);
                _nodes[i].EnableInClassList("is-current", current);
                _nodes[i].EnableInClassList("is-locked", locked);
                _nodes[i].EnableInClassList("is-visited", state.HasVisited(id));
                _nodes[i].tooltip = (i + 1) + " · " + Name(id) + " · " + status + " · " + T("inspect");
                if (i > 0)
                {
                    _routeLinks[i - 1].EnableInClassList("is-locked", locked);
                    _routeLinks[i - 1].EnableInClassList("is-visited", state.HasVisited(id));
                }
            }
            var selected = state.SelectedLandmark;
            _landmarkTitle.text = Name(selected);
            _landmarkStatus.text = T(state.Location == selected ? "current" : state.IsLocked(selected) ? "locked" : state.HasVisited(selected) ? "visited" : "available");
            _landmarkArt.image = _mapArt.image;
            SetHidden(_landmarkArt, _landmarkArt.image == null);
            var anchor = MapAnchors[(int)selected];
            // Image UVs start at the bottom left; the art/layout contract starts at the top left.
            var landmarkUv = new Rect(Mathf.Clamp(anchor.x - .23f, 0f, .54f), Mathf.Clamp(1f - anchor.y - .23f, 0f, .54f), .46f, .46f);
            if (_landmarkArt.uv != landmarkUv)
            {
                _landmarkArt.uv = landmarkUv;
                // Unity 6000.5 Image.uv does not invalidate its painted mesh. The atlas
                // texture stays the same between landmarks, so request the repaint here.
                _landmarkArt.MarkDirtyRepaint();
            }
            _landmarkReason.text = state.IsLocked(selected) ? T(state.Phase == OddfolkExpeditionPhase.Unmet ? "beginHint" : "needHint") :
                selected == OddfolkExpeditionLandmark.Resource ? CollectReason(state) : selected == OddfolkExpeditionLandmark.Goal ?
                (state.Restored ? T("returnHint") : T(state.Location == OddfolkExpeditionLandmark.Goal ? "atGoalHint" : "readyHint") + " · " + T("requirement")) :
                T(state.CanReturn ? "returnHint" : state.Phase == OddfolkExpeditionPhase.Complete ? "completeHint" :
                state.Phase == OddfolkExpeditionPhase.Unmet ? "beginHint" : state.Ready ? "readyHint" : "progressHint");
            _visit.SetEnabled(!state.IsLocked(selected) && state.Location != selected);
            SetHidden(_meetKeeper, state.Phase != OddfolkExpeditionPhase.Unmet || !state.IsLocked(selected));
            _collect.text = P("collect") + " · " + T("cost");
            _resolve.text = P("goalVerb");
            SetHidden(_collect, selected != OddfolkExpeditionLandmark.Resource);
            SetHidden(_resolve, selected != OddfolkExpeditionLandmark.Goal);
            _collect.SetEnabled(state.CanCollect);
            _resolve.SetEnabled(state.CanResolve);
            UpdateMapLayout();
        }
        private string CollectReason(OddfolkExpeditionState state) => T(state.Restored ? "done" : state.Resources >= OddfolkExpeditionState.Required ? "enough" :
            state.Location != OddfolkExpeditionLandmark.Resource ? "visitResource" : !state.Equipped ? "equipTool" : state.Charge < OddfolkExpeditionState.CollectCost ? "lowEnergy" : "collectReady");
        private static string Objective(OddfolkExpeditionState state) => state.Phase == OddfolkExpeditionPhase.Unmet ? "unmet" :
            state.Phase == OddfolkExpeditionPhase.Restored ? "restored" : state.Phase == OddfolkExpeditionPhase.Complete ? "complete" : state.Ready ? "ready" : "gathering";
        private string Feedback(string outcome)
        {
            switch (outcome)
            {
                case null: case "item-selected": case "landmark-selected": return string.Empty;
                case "equipped": return T("toolEquipped"); case "unequipped": return T("putAway");
                case "tonic-used": return T("tonicUsed"); case "quest-accepted": return T("accepted");
                case "visited": return T("arrived"); case "collected": return T("gathered");
                case "supplies-ready": return T("suppliesReady"); case "goal-restored": return T("goalRestored");
                case "quest-complete": return T("returned"); case "reset": return T("resetDone");
                case "empty-stack": return T("emptyStack"); case "already-full": return T("full");
                case "return-to-keeper": return T("away"); case "accept-first": return T("beginHint");
                case "need-resources": return T("needHint"); case "visit-resource": return T("visitResource");
                case "enough-resources": return T("enough"); case "equip-tool": return T("equipTool");
                case "insufficient-charge": return T("lowEnergy"); case "visit-goal": return T("readyHint");
                case "finish-goal": return T("progressHint");
                case "already-restored": case "already-complete": return T("done");
                default: return T("invalidAction");
            }
        }

        /// <summary>Host input seam. Wire only while this UI owns input; never map Submit twice with native navigation.</summary>
        public bool HandleCommand(OddfolkExpeditionCommand command)
        {
            ThrowIfDisposed();
            // Hosts can route keyboard/gamepad commands here without dispatching native events.
            // Programmatic presentation changes use ShowPanel / ApplyAppearance instead.
            if ((int)command >= (int)OddfolkExpeditionCommand.Inventory && (int)command <= (int)OddfolkExpeditionCommand.Back)
                OddfolkFocusVisibility.NavigationInput(Root);
            switch (command)
            {
                case OddfolkExpeditionCommand.Inventory: OddfolkUISoundScope.PlayCommand(Root); ShowPanel(OddfolkExpeditionPanel.Inventory); return true;
                case OddfolkExpeditionCommand.Map: OddfolkUISoundScope.PlayCommand(Root); ShowPanel(OddfolkExpeditionPanel.Map); return true;
                case OddfolkExpeditionCommand.Dialogue: OddfolkUISoundScope.PlayCommand(Root); ShowPanel(OddfolkExpeditionPanel.Dialogue); return true;
                case OddfolkExpeditionCommand.NextFocus: OddfolkUISoundScope.PlayCommand(Root, OddfolkUISoundCue.Hover); MoveFocus(1); return true;
                case OddfolkExpeditionCommand.PreviousFocus: OddfolkUISoundScope.PlayCommand(Root, OddfolkUISoundCue.Hover); MoveFocus(-1); return true;
                case OddfolkExpeditionCommand.Submit:
                    var focused = Root.panel?.focusController.focusedElement as Button;
                    if (focused != null && CanFocus(focused) && _actions.TryGetValue(focused, out var action)) { OddfolkUISoundScope.PlayCommand(focused); action(); return true; }
                    return false;
                case OddfolkExpeditionCommand.Back:
                    // UI Toolkit can deliver Escape and navigation cancel for one physical press.
                    if (_backFrame == Time.frameCount) return true;
                    _backFrame = Time.frameCount;
                    OddfolkUISoundScope.PlayCommand(Root, OddfolkUISoundCue.Back);
                    if (!_resetPrompt.ClassListContains("expedition-hidden")) CloseReset();
                    else if (Panel != OddfolkExpeditionPanel.Inventory) ShowPanel(OddfolkExpeditionPanel.Inventory);
                    else CloseRequested?.Invoke();
                    return true;
                default: return false;
            }
        }
        private void MoveFocus(int direction)
        {
            var available = _buttons.FindAll(CanFocus);
            if (available.Count == 0) { Root.Focus(); return; }
            var focused = Root.panel?.focusController.focusedElement as Button;
            var current = available.IndexOf(focused);
            var next = current < 0 ? direction > 0 ? 0 : available.Count - 1 : (current + direction + available.Count) % available.Count;
            available[next].Focus();
        }
        private bool CanFocus(Button button)
        {
            if (!button.enabledInHierarchy || !Root.Contains(button)) return false;
            for (VisualElement parent = button; parent != null; parent = parent.parent)
                if (parent.ClassListContains("expedition-hidden")) return false;
            return true;
        }
        private void CloseReset() { SetHidden(_resetPrompt, true); _resetButton.Focus(); }
        private void OnNavigationKeyDown(KeyDownEvent evt)
        {
            var focused = Root.panel?.focusController.focusedElement as Button;
            var index = Array.IndexOf(_tabs, focused);
            if (index < 0) return;
            int next;
            switch (evt.keyCode)
            {
                case KeyCode.LeftArrow: next = (index + 2) % 3; break;
                case KeyCode.RightArrow: next = (index + 1) % 3; break;
                case KeyCode.Home: next = 0; break;
                case KeyCode.End: next = 2; break;
                default: return;
            }
            _tabs[next].Focus();
            evt.StopPropagation();
            (evt.target as VisualElement)?.panel?.focusController?.IgnoreEvent(evt);
        }
        private void OnNavigationMove(NavigationMoveEvent evt)
        {
            var focused = Root.panel?.focusController.focusedElement as Button;
            var index = Array.IndexOf(_tabs, focused);
            if (index < 0) return;
            var direction = evt.direction == NavigationMoveEvent.Direction.Left ? -1 :
                evt.direction == NavigationMoveEvent.Direction.Right ? 1 : 0;
            if (direction == 0) return;
            _tabs[(index + direction + 3) % 3].Focus();
            evt.StopPropagation();
            (evt.target as VisualElement)?.panel?.focusController?.IgnoreEvent(evt);
        }
        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode != KeyCode.Escape) return;
            HandleCommand(OddfolkExpeditionCommand.Back);
            evt.StopPropagation();
            (evt.target as VisualElement)?.panel?.focusController?.IgnoreEvent(evt);
        }
        private void OnCancel(NavigationCancelEvent evt)
        { HandleCommand(OddfolkExpeditionCommand.Back); evt.StopPropagation(); (evt.target as VisualElement)?.panel?.focusController?.IgnoreEvent(evt); }
        private void OnGeometry(GeometryChangedEvent evt)
        { if (evt.target == Root) UpdateResponsiveLayout(); }
        private void UpdateResponsiveLayout()
        {
            var narrow = Root.contentRect.width < 760f;
            Root.EnableInClassList("expedition-narrow", narrow);
            if (_summary != null && _windowChrome != null)
            {
                if (narrow && _summary.parent == _windowChrome)
                    _windowChrome.parent.Insert(_windowChrome.parent.IndexOf(_windowChrome) + 1, _summary);
                else if (!narrow && _summary.parent != _windowChrome) _windowChrome.Insert(_windowChrome.childCount - 1, _summary);
            }
            Root.EnableInClassList("expedition-compact-navigation", Root.contentRect.width < 520f);
            Root.EnableInClassList("expedition-short", Root.contentRect.height < 760f);
            UpdateWindowLayout();
            UpdateInventoryLayout();
            UpdateMapLayout();
        }
        private void OnWindowGeometry(GeometryChangedEvent evt) => UpdateWindowLayout();
        private void UpdateWindowLayout()
        {
            if (_gameFrame == null || _scroll == null || !(_scroll.contentViewport.layout.height > 0f)) return;
            var contentStyle = _scroll.contentContainer.resolvedStyle;
            var available = _scroll.contentViewport.layout.height - contentStyle.paddingTop - contentStyle.paddingBottom
                - _previewToggle.layout.height - _preview.resolvedStyle.marginBottom;
            var maximum = OddfolkStyleTokens.ReadPixels(Root, "--of-expedition-frame-height", 760f);
            var height = Mathf.Clamp(available, 320f, maximum);
            if (Mathf.Abs(_gameFrame.resolvedStyle.height - height) > .5f) _gameFrame.style.height = height;
        }
        private void OnInventoryGeometry(GeometryChangedEvent evt) => UpdateInventoryLayout();
        private void UpdateInventoryLayout()
        {
            if (_inventory == null || _inventoryGrid == null) return;
            var width = _inventory.contentRect.width;
            if (!(width > 0f)) return; // Hidden sections resolve when they enter layout.
            // Each card retains its art and inner padding. The detail moves below before
            // any column is squeezed by larger type or a narrower host.
            var cardWidth = 176f + 16f * _appearance.textSize;
            _inventory.EnableInClassList("expedition-inventory-stacked", width < cardWidth * 3f + 32f + 320f + 32f);
            var gridWidth = _inventoryGrid.contentRect.width;
            if (!(gridWidth > 0f)) return;
            SetInventoryColumns(gridWidth >= cardWidth * 3f + 32f ? 3 : gridWidth >= cardWidth * 2f + 16f ? 2 : 1);
        }
        private void OnMapGeometry(GeometryChangedEvent evt) => UpdateMapLayout();
        private void UpdateMapLayout()
        {
            if (_map == null || _mapRoute == null) return;
            // A wide, short host budgets a whole 3:2 atlas and the two resource actions
            // together. Larger text and narrow hosts retain their scrollable layout.
            Root.EnableInClassList("expedition-map-first-view", Panel == OddfolkExpeditionPanel.Map &&
                _mapArt.image != null && _appearance.textSize == 0 &&
                Root.contentRect.width >= 1040f && Root.contentRect.height < 760f);
            var width = _map.contentRect.width;
            if (!(width > 0f)) return;
            Root.EnableInClassList("expedition-map-stacked", width < (_appearance.textSize > 0 ? 920f : 840f));
            var routeWidth = _mapRoute.contentRect.width;
            if (!(routeWidth > 0f)) return;
            var texture = _mapArt.image;
            if (texture == null)
            {
                Root.RemoveFromClassList("expedition-map-compact");
                _mapRoute.style.height = StyleKeyword.Auto;
                return;
            }
            // Keep the live landmarks registered to the artwork; never crop or stretch the atlas.
            var height = routeWidth * texture.height / texture.width;
            if (Mathf.Abs(_mapRoute.resolvedStyle.height - height) > .25f)
                _mapRoute.style.height = height;
            Root.EnableInClassList("expedition-map-compact",
                routeWidth < (_appearance.textSize > 0 ? 740f : 600f) || !MapCaptionsFit(routeWidth, height));
        }
        private bool MapCaptionsFit(float width, float height)
        {
            if (Root.panel == null) return true; // Typography resolves once the host is attached.
            var captionWidth = OddfolkStyleTokens.ReadPixels(Root, "--of-expedition-marker-caption-width",
                Root.ClassListContains("expedition-map-first-view") ? 160f : 176f);
            var markerSize = OddfolkStyleTokens.ReadPixels(Root, "--of-expedition-marker-size", 56f);
            var padding = OddfolkStyleTokens.ReadPixels(Root, "--of-card-padding", 24f);
            var captionGap = OddfolkStyleTokens.ReadPixels(Root, "--of-space-2", 8f);
            var statusGap = OddfolkStyleTokens.ReadPixels(Root, "--of-space-1", 4f);
            // The painted caption has no native border; High Contrast has one pixel per
            // edge. Use that nominal frame, not Yoga's zero border while display is none.
            var border = _appearance.highContrast ? 2f : 0f;
            var textWidth = captionWidth - padding * 2f - border;
            if (!(textWidth > 0f)) return false;
            var targets = new Rect[MapAnchors.Length];
            for (var i = 0; i < targets.Length; i++)
            {
                var name = _nodeNames[i];
                var status = _nodeStatuses[i];
                // Explicit measurement width is independent of whether a previous layout hid
                // the caption. Switching to the legend therefore cannot oscillate on resize.
                var titleSize = name.MeasureTextSize(name.text, textWidth, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
                var statusSize = status.MeasureTextSize(status.text, textWidth, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
                if (!(titleSize.y > 0f) || !(statusSize.y > 0f)) return false;
                foreach (var label in new[] { name, status })
                    foreach (var word in label.text.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                        if (label.MeasureTextSize(word, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x > textWidth)
                            return false; // Keep words intact instead of fitting them by breaking letters.
                var targetHeight = markerSize + captionGap + padding * 2f + border +
                    Mathf.Ceil(titleSize.y) + statusGap + Mathf.Ceil(statusSize.y);
                var anchor = MapAnchors[i];
                var target = targets[i] = new Rect(anchor.x * width - captionWidth * .5f,
                    anchor.y * height - markerSize * .5f, captionWidth, targetHeight);
                // Leave a pixel for native panel rounding at the atlas boundary.
                if (target.xMin < 1f || target.yMin < 1f || target.xMax > width - 1f || target.yMax > height - 1f)
                    return false;
                for (var other = 0; other < i; other++)
                    if (target.Overlaps(targets[other])) return false;
            }
            return true;
        }
        private void SetInventoryColumns(int columns)
        {
            if (_inventoryColumns == columns) return;
            _inventoryColumns = columns;
            var focused = Root.panel?.focusController.focusedElement as VisualElement;
            var restoreFocus = focused != null && _inventoryGrid.Contains(focused);
            // Button paint is grouped under its parent. Remove those groups before moving slots,
            // then recreate them once so neither hidden rows nor painter children own stale slots.
            var rebuildStyling = _styling != null;
            _styling?.Dispose();
            _styling = null;
            var rows = (_slots.Length + columns - 1) / columns;
            for (var i = 0; i < _inventoryRows.Length; i++)
            {
                _inventoryRows[i].EnableInClassList("expedition-hidden", i >= rows);
                _inventoryRows[i].EnableInClassList("expedition-inventory-row-last", i == rows - 1);
            }
            for (var i = 0; i < _slots.Length; i++)
            {
                var row = _inventoryRows[i / columns];
                if (_slots[i].parent != row || row.IndexOf(_slots[i]) != i % columns)
                    row.Insert(i % columns, _slots[i]);
                _slots[i].EnableInClassList("expedition-slot-last", i % columns == columns - 1 || i == _slots.Length - 1);
            }
            if (restoreFocus) focused.Focus();
            if (rebuildStyling && Root.panel != null && !IsDisposed)
            {
                _styling = new OddfolkControlStyling(Root);
                _styling.Refresh();
            }
        }
        private void OnAttach(AttachToPanelEvent evt)
        {
            if (evt.target != Root || IsDisposed) return;
            _styling?.Dispose();
            _styling = new OddfolkControlStyling(Root);
            _styling.Refresh();
        }
        private void OnDetach(DetachFromPanelEvent evt)
        {
            if (evt.target != Root) return;
            _pendingPreviewScroll?.Pause();
            _pendingPreviewScroll = null;
            _pendingWindowFocusScroll?.Pause();
            _pendingWindowFocusScroll = null;
            _styling?.Dispose();
            _styling = null;
        }
        private static VisualElement Box(VisualElement parent, params string[] classes)
        {
            var box = new VisualElement();
            foreach (var name in classes) box.AddToClassList(name);
            parent.Add(box);
            return box;
        }
        private static void Divider(VisualElement parent, string className)
        {
            var divider = Box(parent, "painted-divider", className);
            divider.pickingMode = PickingMode.Ignore;
            Box(divider, "divider-left").pickingMode = PickingMode.Ignore;
            Box(divider, "divider-center").pickingMode = PickingMode.Ignore;
            Box(divider, "divider-right").pickingMode = PickingMode.Ignore;
        }
        private Label Text(VisualElement parent, string className, string key = null)
        {
            var label = new Label { enableRichText = false, pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            if (key != null) _labels.Add(label, key);
            parent.Add(label);
            return label;
        }
        private Button Button(VisualElement parent, string name, Action clicked, string key = null)
        {
            var button = new Button { name = name, enableRichText = false };
            button.AddToClassList("button");
            Action callback = () => { if (!IsDisposed) clicked(); };
            button.clicked += callback;
            _unbind.Add(() => button.clicked -= callback);
            _buttons.Add(button);
            _actions.Add(button, callback);
            if (key != null) _copyButtons.Add(button, key);
            parent.Add(button);
            return button;
        }
        private static Image Art(VisualElement parent, string className)
        {
            var image = new Image { pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.ScaleToFit };
            image.AddToClassList(className);
            parent.Add(image);
            return image;
        }
        private static void SetHidden(VisualElement element, bool hidden) => element.EnableInClassList("expedition-hidden", hidden);
        private static Texture2D DefaultArt(OddfolkExpeditionWorld world, string kind)
        {
            if (kind == "map") return Resources.Load<Texture2D>("OddfolkUI/Painted/ExpeditionMap" + world);
            if (kind == "background" && world == OddfolkExpeditionWorld.Woods)
            {
                var backdrop = Resources.Load<Texture2D>("OddfolkUI/Painted/ApprovedLanternBackground");
                if (backdrop != null) return backdrop;
            }
            if (kind == "portrait" && world == OddfolkExpeditionWorld.Woods)
            {
                var portrait = Resources.Load<Texture2D>("OddfolkUI/Painted/MaraPortrait");
                if (portrait != null) return portrait;
            }
            var resource = kind == "tool" ? world == OddfolkExpeditionWorld.Woods ? "LanternTool" : world == OddfolkExpeditionWorld.Garden ? "PowerCellTool" : "RelicTool" :
                kind == "key" ? world == OddfolkExpeditionWorld.Woods ? "OldKeyTool" : "ExpeditionKey" + world :
                kind == "resource" ? world == OddfolkExpeditionWorld.Woods ? "SeedPouchTool" : "ExpeditionResource" + world :
                kind == "tonic" ? "ExpeditionTonic" + world :
                kind == "reward" ? "ExpeditionReward" + world : kind == "empty" ? "ExpeditionEmpty" + world : kind == "portrait" ? "Keeper" + world :
                kind == "sceneKeeper" ? "SceneKeeper" + world : kind == "background" || kind == "sceneBackground" ? "Expedition" + world : null;
            return resource == null ? null : Resources.Load<Texture2D>("OddfolkUI/" + resource);
        }
        private void ThrowIfDisposed() { if (IsDisposed) throw new ObjectDisposedException(nameof(OddfolkExpeditionView)); }
        public void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;
            _pendingPreviewScroll?.Pause();
            _pendingPreviewScroll = null;
            _pendingWindowFocusScroll?.Pause();
            _pendingWindowFocusScroll = null;
            Store.Changed -= OnStateChanged;
            OddfolkLocalization.CatalogChanged -= Render;
            Root.UnregisterCallback<AttachToPanelEvent>(OnAttach);
            Root.UnregisterCallback<DetachFromPanelEvent>(OnDetach);
            Root.UnregisterCallback<GeometryChangedEvent>(OnGeometry);
            Root.UnregisterCallback<KeyDownEvent>(OnKeyDown);
            Root.UnregisterCallback<NavigationCancelEvent>(OnCancel);
            foreach (var unbind in _unbind) unbind();
            _unbind.Clear();
            _buttons.Clear();
            _actions.Clear();
            _labels.Clear();
            _copyButtons.Clear();
            foreach (var icon in _navIcons) icon.Dispose();
            _navIcons.Clear();
            _styling?.Dispose();
            _styling = null;
            CloseRequested = null;
            Root.RemoveFromHierarchy();
        }
    }
}

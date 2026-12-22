using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    /// <summary>Isolated, memory-only component example. It does not load a menu, game driver or settings storage.</summary>
    [DefaultExecutionOrder(20)]
    [RequireComponent(typeof(UIDocument))]
    [DisallowMultipleComponent]
    public sealed partial class OddfolkComponentShowcase : MonoBehaviour
    {
        [SerializeField] private OddfolkAppearanceProfile appearanceProfile;
        [SerializeField] private OddfolkLocale locale = OddfolkLocale.English;
        private OddfolkComponentScope _scope;
        private OddfolkSettings _appearance;
        private readonly List<OddfolkComponentScope> _comparisons = new List<OddfolkComponentScope>();
        private ScrollView _comparisonScroll;
        private VisualElement _comparisonRoot, _comparisonToolbar;
        private OddfolkControlStyling _comparisonToolbarStyling;
        private readonly List<Button> _comparisonTabs = new List<Button>();
        private readonly List<System.Action> _comparisonUnbind = new List<System.Action>();
        private int _comparisonIndex;
        private IVisualElementScheduledItem _focusAfterRebuild;
        private TextField _name;
        private RadioButtonGroup _marker;
        private Slider _charge;
        private SliderInt _stops;
        private DropdownField _route;
        private Toggle _enabled;
        private ProgressBar _progress;
        private Label _preview;
        private Label _progressReadout, _previewRoute;
        private Image _previewArt;
        private VisualElement _previewShade;
        private MarkerGlyph _previewGlyph;
        private readonly List<VisualElement> _waypointDots = new List<VisualElement>();
        private Texture2D[] _routeArt;
        private bool _initialized;
        private bool _appearanceExpanded;
        private string _nameValue;
        private int _markerValue, _routeValue, _stopsValue = 3;
        private bool _enabledValue = true;
        private float _chargeValue = 75f;

        private string T(string key) => OddfolkLocalization.Get(key, locale);
        private void OnEnable()
        {
            locale = OddfolkLocales.Normalize(locale);
            OddfolkLocalization.CatalogChanged += RefreshCatalog;
            if (!_initialized)
            {
                _appearance = OddfolkSettings.Defaults;
                _appearance.locale = OddfolkLocales.Normalize(locale);
                _nameValue = T("showcase.quiet.woods");
                _initialized = true;
            }
            ShowWorkbench();
        }
        private void ShowWorkbench()
        {
            var restoreFocus = _comparisonScroll != null;
            ClearView();
            _scope = new OddfolkComponentScope(GetComponent<UIDocument>().rootVisualElement, _appearance, appearanceProfile);
            _scope.Root.AddToClassList("component-workbench");
            _scope.Root.RegisterCallback<GeometryChangedEvent>(OnWorkbenchGeometry);
            var appearance = _scope.AddPanel(T("showcase.component.workbench"));
            appearance.name = "componentAppearance";
            appearance.AddToClassList("component-appearance");
            _scope.AddText(appearance, T("showcase.adjust.the.controls.and.see.your.trail.marker.change.preview.only.noth"));
            var disclosure = new Foldout { name = "workbenchAppearanceDisclosure", text = T("showcase.appearance.controls"), value = _appearanceExpanded };
            disclosure.AddToClassList("odd-foldout");
            disclosure.RegisterValueChangedCallback(evt => { if (evt.target == disclosure) _appearanceExpanded = evt.newValue; });
            appearance.Add(disclosure);
            _scope.AddDropdown(disclosure, OddfolkLocalization.Get("languageGroup", locale), OddfolkLocales.DisplayNames(), (int)locale, value =>
            {
                CaptureWorkbenchValues();
                locale = OddfolkLocales.Normalize((OddfolkLocale)System.Array.IndexOf(OddfolkLocales.DisplayNames(), value));
                _appearance.locale = locale;
                ShowWorkbench();
                FocusAfterLayout(_scope.Root.Q<DropdownField>("workbenchLanguage"));
            }).name = "workbenchLanguage";
            var choices = Box(disclosure, "component-appearance-choices");
            _scope.AddChoices(choices, T("showcase.color.theme"), new[] {
                OddfolkLocalization.Get("skinEmber", locale), OddfolkLocalization.Get("skinMoss", locale), OddfolkLocalization.Get("skinDusk", locale)
            }, (int)_appearance.skin, value => { _appearance.skin = (OddfolkSkin)value; ApplyWorkbenchAppearance(); }).name = "workbenchTheme";
            _scope.AddChoices(choices, T("showcase.text.size"), new[] {
                OddfolkLocalization.Get("sizeStandard", locale), OddfolkLocalization.Get("sizeLarge", locale), OddfolkLocalization.Get("sizeLargest", locale)
            }, _appearance.textSize, value => { _appearance.textSize = value; ApplyWorkbenchAppearance(); }).name = "workbenchTextSize";
            var toggles = Box(disclosure, "component-appearance-toggles");
            _scope.AddToggle(toggles, T("showcase.high.contrast"), _appearance.highContrast,
                value => { _appearance.highContrast = value; ApplyWorkbenchAppearance(); }).name = "workbenchContrast";
            _scope.AddToggle(toggles, T("showcase.reduce.motion"), _appearance.reducedMotion,
                value => { _appearance.reducedMotion = value; ApplyWorkbenchAppearance(); }).name = "workbenchMotion";
            var appearanceActions = Box(appearance, "component-appearance-actions");
            appearanceActions.name = "workbenchAppearanceActions";
            _scope.AddButton(appearanceActions, T("showcase.compare.color.themes"), ShowComparison).name = "compareThemes";

            var panel = _scope.AddPanel(T("showcase.trail.marker.preview"));
            panel.name = "componentMarkerPanel";
            var layout = Box(panel, "component-preview-layout");
            BuildMarkerSpecimen(layout);
            var fields = Box(layout, "component-preview-fields");
            _name = _scope.AddTextField(fields, T("showcase.marker.name"), _nameValue,
                changed: value => RefreshPreview());
            _name.name = "markerName";
            _marker = _scope.AddChoices(fields, T("showcase.marker"), new[] { T("showcase.camp"), T("showcase.water"), T("showcase.lookout") }, _markerValue,
                value => RefreshPreview());
            _marker.name = "markerKind";
            _route = _scope.AddDropdown(fields, T("showcase.trail"), RouteChoices(), _routeValue, value => RefreshPreview());
            _route.name = "markerTrail";
            _stops = _scope.AddSliderInt(fields, T("showcase.waypoints"), 1, 5, _stopsValue, value => RefreshPreview());
            _stops.name = "markerStops";
            _enabled = _scope.AddToggle(fields, T("showcase.show.marker"), _enabledValue, value => RefreshPreview());
            _enabled.name = "markerEnabled";
            _charge = _scope.AddSlider(fields, T("showcase.preview.light"), 0f, 100f, _chargeValue, value => RefreshPreview());
            _charge.name = "markerLight";
            var reset = _scope.AddButton(fields, T("showcase.reset.preview"), ResetPreview, primary: true);
            reset.name = "resetPreview";
            AddDisabledSamples(_scope);
            BuildComponentGallery();
            _scope.Root.EnableInClassList("locale-russian", locale == OddfolkLocale.Russian);
            _scope.RefreshStructure();
            UpdateWorkbenchLayout();
            RefreshPreview();
            if (restoreFocus) FocusAfterLayout(_scope.Root.Q<Button>("compareThemes"));
        }
        private void RefreshPreview()
        {
            if (_preview == null) return;
            CaptureWorkbenchValues();
            var title = _name.value.Trim();
            var marker = _marker.value == 1 ? T("showcase.water") : _marker.value == 2 ? T("showcase.lookout") : T("showcase.camp");
            _progress.value = _charge.value;
            _progress.title = OddfolkLocalization.Format("lightValue", locale, Mathf.RoundToInt(_charge.value), 100);
            _progressReadout.text = _progress.title;
            _previewRoute.text = _route.value + " · " + OddfolkLocalization.Format("showcase.waypoints.count", locale, _stops.value);
            _previewArt.image = _routeArt[Mathf.Clamp(_route.index, 0, _routeArt.Length - 1)];
            _previewShade.style.backgroundColor = new Color(.055f, .045f, .09f, .5f * (1f - _charge.value / 100f));
            _previewGlyph.SetKind(_marker.value);
            _previewGlyph.style.display = _enabled.value && !string.IsNullOrWhiteSpace(title) ? DisplayStyle.Flex : DisplayStyle.None;
            for (var i = 0; i < _waypointDots.Count; i++)
                _waypointDots[i].EnableInClassList("component-waypoint-active", i < _stops.value);
            _preview.text = !_enabled.value ? T("showcase.marker.hidden") : string.IsNullOrWhiteSpace(title)
                ? T("showcase.enter.a.name.to.preview.the.marker")
                : title + " · " + marker;
        }
        private void BuildMarkerSpecimen(VisualElement parent)
        {
            if (_routeArt == null) _routeArt = new[] {
                Resources.Load<Texture2D>("OddfolkUI/ExpeditionWoods"),
                Resources.Load<Texture2D>("OddfolkUI/ExpeditionCauseway"),
                Resources.Load<Texture2D>("OddfolkUI/ExpeditionGarden")
            };
            var specimen = Box(parent, "component-marker-specimen");
            specimen.name = "markerSpecimen";
            var scene = Box(specimen, "component-marker-scene");
            _previewArt = new Image { name = "markerRouteArt", scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore };
            _previewArt.AddToClassList("component-marker-art");
            scene.Add(_previewArt);
            _previewShade = Box(scene, "component-marker-shade");
            _previewShade.pickingMode = PickingMode.Ignore;
            var anchor = Box(scene, "component-marker-anchor");
            anchor.pickingMode = PickingMode.Ignore;
            _previewGlyph = new MarkerGlyph { name = "markerGlyph" };
            anchor.Add(_previewGlyph);
            var caption = Box(specimen, "component-marker-caption");
            _preview = _scope.AddText(caption, string.Empty);
            _preview.name = "markerPreview";
            _preview.AddToClassList("notice-title");
            _previewRoute = _scope.AddText(caption, string.Empty);
            _previewRoute.name = "markerRouteCaption";
            _previewRoute.AddToClassList("component-specimen-detail");
            var waypoints = Box(caption, "component-waypoints");
            for (var i = 0; i < 5; i++)
            {
                var dot = new Label((i + 1).ToString()) { name = "markerWaypoint" + (i + 1), pickingMode = PickingMode.Ignore };
                dot.AddToClassList("component-waypoint");
                waypoints.Add(dot);
                _waypointDots.Add(dot);
            }
            _progressReadout = _scope.AddText(caption, string.Empty);
            _progressReadout.name = "markerProgressReadout";
            _progressReadout.AddToClassList("component-progress-caption");
            _progress = _scope.AddProgress(caption, 100, _chargeValue);
            _progress.name = "markerProgress";
        }
        private static VisualElement Box(VisualElement parent, string className)
        {
            var box = new VisualElement();
            box.AddToClassList(className);
            parent.Add(box);
            return box;
        }
        private string ThemeName(OddfolkSkin skin) => OddfolkLocalization.Get("skin" + skin, locale);
        private void ApplyWorkbenchAppearance()
        {
            _scope.ApplyAppearance(_appearance);
            foreach (var name in new[] { "workbenchTheme", "galleryTheme" })
                _scope.Root.Q<RadioButtonGroup>(name)?.SetValueWithoutNotify((int)_appearance.skin);
            foreach (var name in new[] { "workbenchTextSize", "galleryTextSize" })
                _scope.Root.Q<RadioButtonGroup>(name)?.SetValueWithoutNotify(_appearance.textSize);
            foreach (var name in new[] { "workbenchContrast", "galleryContrast" })
                _scope.Root.Q<Toggle>(name)?.SetValueWithoutNotify(_appearance.highContrast);
            foreach (var name in new[] { "workbenchMotion", "galleryMotion" })
                _scope.Root.Q<Toggle>(name)?.SetValueWithoutNotify(_appearance.reducedMotion);
            UpdateWorkbenchLayout();
        }
        private void OnWorkbenchGeometry(GeometryChangedEvent evt)
        {
            if (_scope != null && evt.target == _scope.Root) UpdateWorkbenchLayout();
        }
        private void UpdateWorkbenchLayout()
        {
            if (_scope == null) return;
            _scope.Root.EnableInClassList("component-workbench-stacked", _scope.Root.contentRect.width < (_appearance.textSize == 2 ? 1060f : 900f));
        }
        private void ResetPreview()
        {
            _name.SetValueWithoutNotify(T("showcase.quiet.woods"));
            _marker.SetValueWithoutNotify(0);
            _route.SetValueWithoutNotify(_route.choices[0]);
            _stops.SetValueWithoutNotify(3);
            _enabled.SetValueWithoutNotify(true);
            _charge.SetValueWithoutNotify(75f);
            RefreshPreview();
            _name.Focus();
        }
        private string[] RouteChoices() => new[] { T("showcase.quiet.woods"), T("showcase.old.crossing"), T("showcase.hill.garden") };
        private void CaptureWorkbenchValues()
        {
            if (_name == null || _marker == null || _route == null || _stops == null || _enabled == null || _charge == null) return;
            _nameValue = _name.value;
            _markerValue = _marker.value;
            _routeValue = Mathf.Clamp(_route.index, 0, 2);
            _stopsValue = _stops.value;
            _enabledValue = _enabled.value;
            _chargeValue = _charge.value;
        }
        private void AddDisabledSamples(OddfolkComponentScope scope)
        {
            var panel = scope.AddPanel(T("showcase.unavailable.controls"));
            scope.AddText(panel, T("showcase.these.examples.cannot.be.changed.and.are.skipped.by.keyboard.navigatio"));
            var controls = new VisualElement();
            panel.Add(controls);
            scope.AddTextField(controls, T("showcase.marker.name"), T("showcase.quiet.woods"));
            scope.AddDropdown(controls, T("showcase.trail"), RouteChoices(), 0);
            scope.AddToggle(controls, T("showcase.show.marker"), true);
            scope.AddSlider(controls, T("showcase.preview.light"), 0, 100, 75);
            scope.AddSliderInt(controls, T("showcase.waypoints"), 1, 5, 3);
            scope.AddChoices(controls, T("showcase.marker"), new[] { T("showcase.camp"), T("showcase.water") }, 0);
            scope.AddButton(controls, T("showcase.unavailable.example"));
            controls.SetEnabled(false);
        }
        private void ShowComparison()
        {
            ClearView();
            _comparisonIndex = 0;
            _comparisonRoot = new VisualElement { name = "componentComparisonRoot" };
            _comparisonRoot.styleSheets.Add(Resources.Load<StyleSheet>("OddfolkUI/Oddfolk"));
            _comparisonRoot.styleSheets.Add(Resources.Load<StyleSheet>("OddfolkUI/OddfolkComponents"));
            _comparisonRoot.AddToClassList("odd-root");
            // Keep sibling theme scopes independent: an ancestor skin selector would
            // recolor panels and field popups belonging to a different column.
            _comparisonRoot.AddToClassList("component-comparison-root");
            _comparisonRoot.EnableInClassList("high-contrast", _appearance.highContrast);
            _comparisonRoot.EnableInClassList("reduced-motion", _appearance.reducedMotion);
            _comparisonRoot.EnableInClassList("text-large", _appearance.textSize == 1);
            _comparisonRoot.EnableInClassList("text-largest", _appearance.textSize == 2);
            var help = new Label(T("showcase.tab.to.inspect.focus.each.theme.keeps.its.own.scroll.and.values")) { enableRichText = false };
            help.AddToClassList("component-comparison-help");
            _comparisonRoot.Add(help);
            _comparisonToolbar = new VisualElement { name = "comparisonThemeSelector" };
            _comparisonToolbar.AddToClassList("odd-root");
            _comparisonToolbar.AddToClassList(OddfolkSkins.ClassName(_appearance.skin));
            _comparisonToolbar.EnableInClassList("text-large", _appearance.textSize == 1);
            _comparisonToolbar.EnableInClassList("text-largest", _appearance.textSize == 2);
            _comparisonToolbar.AddToClassList("component-comparison-toolbar");
            _comparisonRoot.Add(_comparisonToolbar);
            for (var i = 0; i < 3; i++)
            {
                var index = i;
                var tab = new Button { name = "compare" + (OddfolkSkin)i, text = ThemeName((OddfolkSkin)i), enableRichText = false };
                tab.AddToClassList("button");
                tab.AddToClassList("component-comparison-tab");
                System.Action choose = () => SelectComparison(index);
                tab.clicked += choose;
                _comparisonUnbind.Add(() => tab.clicked -= choose);
                _comparisonTabs.Add(tab);
                _comparisonToolbar.Add(tab);
            }
            _comparisonScroll = new ScrollView(ScrollViewMode.Vertical) { name = "componentThemeComparison" };
            _comparisonScroll.AddToClassList("component-comparison-scroll");
            _comparisonRoot.Add(_comparisonScroll);
            _comparisonRoot.RegisterCallback<GeometryChangedEvent>(OnComparisonGeometry);
            _comparisonScroll.RegisterCallback<FocusInEvent>(OnComparisonFocus);
            GetComponent<UIDocument>().rootVisualElement.Add(_comparisonRoot);
            foreach (var skin in new[] { OddfolkSkin.Ember, OddfolkSkin.Moss, OddfolkSkin.Dusk })
            {
                var settings = _appearance;
                settings.skin = skin;
                var scope = new OddfolkComponentScope(_comparisonScroll.contentContainer, settings, appearanceProfile);
                scope.Root.AddToClassList("component-comparison-column");
                _comparisons.Add(scope);
                var panel = scope.AddPanel(ThemeName(skin));
                var heading = panel.Q<Label>(className: "heading");
                var headingIndex = panel.IndexOf(heading);
                var headingRow = Box(panel, "component-palette-heading");
                panel.Insert(headingIndex, headingRow);
                headingRow.Add(heading);
                var swatches = Box(headingRow, "component-palette-swatches");
                foreach (var role in new[] { "base", "raised", "accent" }) Box(swatches, "component-swatch-" + role).AddToClassList("component-palette-swatch");
                scope.AddButton(panel, T("showcase.back.to.workbench"), ShowWorkbench).name = "backWorkbench";
                scope.AddText(panel, settings.highContrast ? T("showcase.high.contrast") : T("showcase.standard.contrast"));
                scope.AddButton(panel, T("showcase.primary.action"), primary: true);
                scope.AddButton(panel, T("showcase.secondary.action"));
                scope.AddTextField(panel, T("showcase.marker.name"), T("showcase.quiet.woods"));
                scope.AddDropdown(panel, T("showcase.trail"), RouteChoices(), 0);
                scope.AddToggle(panel, T("showcase.show.marker"), true);
                ProgressBar lightProgress = null;
                Label lightReadout = null;
                scope.AddSlider(panel, T("showcase.preview.light"), 0, 100, 75,
                    value => UpdateComparisonProgress(lightProgress, lightReadout, value)).name = "comparisonLight";
                scope.AddSliderInt(panel, T("showcase.waypoints"), 1, 5, 3);
                scope.AddChoices(panel, T("showcase.marker"), new[] { T("showcase.camp"), T("showcase.water") }, 0);
                lightReadout = scope.AddText(panel, string.Empty);
                lightReadout.name = "comparisonProgressReadout";
                lightReadout.AddToClassList("component-progress-caption");
                lightProgress = scope.AddProgress(panel, 100, 75);
                lightProgress.name = "comparisonProgress";
                UpdateComparisonProgress(lightProgress, lightReadout, 75);
                AddDisabledSamples(scope);
            }
            _comparisonToolbarStyling = new OddfolkControlStyling(_comparisonToolbar);
            UpdateComparisonLayout();
            FocusAfterLayout(_comparisons[0].Root.Q<Button>("backWorkbench"));
        }
        private void OnComparisonGeometry(GeometryChangedEvent evt)
        {
            if (evt.target == _comparisonRoot) UpdateComparisonLayout();
        }
        private void UpdateComparisonProgress(ProgressBar progress, Label readout, float value)
        {
            if (progress == null) return;
            progress.value = value;
            progress.title = OddfolkLocalization.Format("lightValue", locale, Mathf.RoundToInt(value), 100);
            if (readout != null) readout.text = progress.title;
        }
        private void OnComparisonFocus(FocusInEvent evt)
        {
            var target = evt.target as VisualElement;
            for (var i = 0; i < _comparisons.Count; i++)
                if (target != null && _comparisons[i].Root.Contains(target))
                {
                    _comparisonIndex = i;
                    return;
                }
        }
        private void SelectComparison(int index)
        {
            _comparisonIndex = index;
            UpdateComparisonLayout();
        }
        private void UpdateComparisonLayout()
        {
            if (_comparisonRoot == null) return;
            // Logical panel pixels, so the same responsive rule also works with scaled PanelSettings.
            var narrow = _comparisonRoot.contentRect.width < (_appearance.textSize == 2 ? 1260f : _appearance.textSize == 1 ? 1140f : 1020f);
            var focused = _comparisonRoot.panel?.focusController.focusedElement as VisualElement;
            var toolbarHadFocus = focused != null && _comparisonToolbar.Contains(focused);
            _comparisonRoot.EnableInClassList("component-comparison-single", narrow);
            for (var i = 0; i < _comparisons.Count; i++)
            {
                _comparisons[i].Root.EnableInClassList("component-comparison-inactive", narrow && i != _comparisonIndex);
                _comparisonTabs[i].EnableInClassList("selected-tab", i == _comparisonIndex);
            }
            _comparisonToolbarStyling?.Refresh();
            if (!narrow && toolbarHadFocus)
                FocusAfterLayout(_comparisons[_comparisonIndex].Root.Q<Button>("backWorkbench"));
        }
        private void FocusAfterLayout(VisualElement target)
        {
            _focusAfterRebuild?.Pause();
            if (target == null) return;
            _focusAfterRebuild = target.schedule.Execute(() =>
            {
                _focusAfterRebuild = null;
                var current = target.panel?.focusController.focusedElement as VisualElement;
                // Rebuilding detached the old field; restore only while that focus vacancy remains.
                // A newer viable native leaf (including a descendant input) always wins.
                if (CanRestoreFocus(current)) return;
                if (CanRestoreFocus(target)) { target.Focus(); return; }
                if (target.name != "workbenchLanguage") return;
                var header = _scope?.Root.Q<Foldout>("workbenchAppearanceDisclosure")?.Q<Toggle>(className: "unity-foldout__toggle");
                if (CanRestoreFocus(header)) header.Focus();
            });
        }
        private static bool CanRestoreFocus(VisualElement target)
        {
            if (target == null || target.panel == null || !target.enabledInHierarchy || !target.canGrabFocus) return false;
            for (var current = target; current != null; current = current.parent)
            {
                if (current is Foldout disclosure && !disclosure.value && disclosure.contentContainer.Contains(target)) return false;
                if (current.style.display == DisplayStyle.None || current.style.visibility == Visibility.Hidden
                    || current.resolvedStyle.display == DisplayStyle.None || current.resolvedStyle.visibility != Visibility.Visible) return false;
            }
            return true;
        }
        private void RefreshCatalog()
        {
            CaptureWorkbenchValues();
            if (_comparisonScroll != null) ShowComparison(); else ShowWorkbench();
        }
        private void OnDisable() { OddfolkLocalization.CatalogChanged -= RefreshCatalog; ClearView(); }
        private void ClearView()
        {
            // View changes and disable/enable are navigation, not a reset of the preview.
            CaptureWorkbenchValues();
            _focusAfterRebuild?.Pause();
            _focusAfterRebuild = null;
            _comparisonRoot?.UnregisterCallback<GeometryChangedEvent>(OnComparisonGeometry);
            _comparisonScroll?.UnregisterCallback<FocusInEvent>(OnComparisonFocus);
            foreach (var unbind in _comparisonUnbind) unbind();
            _comparisonUnbind.Clear();
            _comparisonToolbarStyling?.Dispose();
            _comparisonToolbarStyling = null;
            foreach (var scope in _comparisons) scope.Dispose();
            _comparisons.Clear();
            _comparisonTabs.Clear();
            _comparisonRoot?.RemoveFromHierarchy();
            _comparisonRoot = null;
            _comparisonToolbar = null;
            _comparisonScroll = null;
            _previewGlyph?.Dispose();
            _previewGlyph = null;
            _waypointDots.Clear();
            _scope?.Root.UnregisterCallback<GeometryChangedEvent>(OnWorkbenchGeometry);
            _scope?.Dispose();
            _scope = null;
            _name = null;
            _marker = null;
            _enabled = null;
            _charge = null;
            _stops = null;
            _route = null;
            _progress = null;
            _preview = null;
            _progressReadout = null;
            _previewRoute = null;
            _previewArt = null;
            _previewShade = null;
        }
        private sealed class MarkerGlyph : VisualElement, System.IDisposable
        {
            private int _kind;
            private readonly OddfolkStyleTokens _tokens;
            public MarkerGlyph()
            {
                AddToClassList("component-marker-glyph");
                pickingMode = PickingMode.Ignore;
                generateVisualContent += Draw;
                _tokens = new OddfolkStyleTokens(this, MarkDirtyRepaint);
            }
            public void SetKind(int kind) { _kind = kind; MarkDirtyRepaint(); }
            private void Draw(MeshGenerationContext context)
            {
                if (contentRect.width < 1 || contentRect.height < 1) return;
                var scale = Mathf.Min(contentRect.width, contentRect.height) / 32f;
                var origin = contentRect.center - Vector2.one * 16f * scale;
                Vector2 P(float x, float y) => origin + new Vector2(x, y) * scale;
                var p = context.painter2D;
                p.fillColor = OddfolkStyleTokens.ReadColor(this, "--of-accent", Color.white);
                p.strokeColor = OddfolkStyleTokens.ReadColor(this, "--of-on-accent", Color.black);
                p.lineWidth = 1.5f * scale;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                p.BeginPath();
                p.MoveTo(P(16, 31));
                p.BezierCurveTo(P(13, 27), P(3, 20), P(3, 13));
                p.BezierCurveTo(P(3, -3), P(29, -3), P(29, 13));
                p.BezierCurveTo(P(29, 20), P(19, 27), P(16, 31));
                p.ClosePath(); p.Fill(); p.Stroke();
                p.BeginPath();
                if (_kind == 1)
                {
                    p.MoveTo(P(16, 6));
                    p.BezierCurveTo(P(9, 13), P(10, 20), P(16, 20));
                    p.BezierCurveTo(P(22, 20), P(23, 13), P(16, 6));
                    p.ClosePath();
                }
                else if (_kind == 2)
                {
                    p.MoveTo(P(8, 19)); p.LineTo(P(16, 7)); p.LineTo(P(24, 19));
                    p.MoveTo(P(12, 14)); p.LineTo(P(20, 14));
                    p.MoveTo(P(16, 7)); p.LineTo(P(16, 19));
                }
                else
                {
                    p.MoveTo(P(8, 20)); p.LineTo(P(16, 7)); p.LineTo(P(24, 20)); p.ClosePath();
                    p.MoveTo(P(16, 7)); p.LineTo(P(16, 20));
                }
                p.Stroke();
            }
            public void Dispose() { _tokens.Dispose(); generateVisualContent -= Draw; }
        }
    }
}

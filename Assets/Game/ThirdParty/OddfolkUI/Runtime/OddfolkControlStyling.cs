using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    /// <summary>Non-picking ink geometry behind native controls. Input, labels and focus stay native.</summary>
    public sealed class OddfolkControlStyling : IDisposable
    {
        private readonly VisualElement _root;
        private readonly List<InkSurface> _surfaces = new List<InkSurface>();
        private readonly List<ControlState> _states = new List<ControlState>();
        private readonly OddfolkFocusVisibility _focusVisibility;
        private VisualElement _readingZone;
        private InkSurface _readingScrim;
        private ScrollView _readingScroll;

        public OddfolkControlStyling(VisualElement root)
        {
            _root = root;
            _focusVisibility = new OddfolkFocusVisibility(root, RepaintFocus);
            _root.RegisterCallback<GeometryChangedEvent>(RootGeometryChanged);
            UpdateLayoutClass();
            _readingZone = FindOwned<VisualElement>(className: "hud-left");
            if (_readingZone != null)
            {
                _readingScrim = AddSurface(root, SurfaceKind.HudScrim);
                _readingScrim.readingZone = _readingZone;
                _readingZone.RegisterCallback<GeometryChangedEvent>(ReadingGeometryChanged);
                _readingScroll = FindOwned<ScrollView>("gameScreen");
                if (_readingScroll != null) _readingScroll.verticalScroller.valueChanged += ReadingScrollChanged;
            }
            foreach (var panel in root.Query<VisualElement>(className: "paper-panel").ToList())
                if (OddfolkStyleTokens.Owns(_root, panel)) AddSurface(panel, SurfaceKind.Panel);
            foreach (var panel in root.Query<VisualElement>(className: "hud-material").ToList())
                if (OddfolkStyleTokens.Owns(_root, panel)) AddSurface(panel, SurfaceKind.Grain);
            foreach (var divider in root.Query<VisualElement>(className: "painted-divider").ToList())
                if (OddfolkStyleTokens.Owns(_root, divider)) AddSurface(divider, SurfaceKind.Divider);
            var windowMaterials = new HashSet<VisualElement>();
            foreach (var className in new[] { "glass-backdrop-tint", "hud-reading-group", "hud-context", "notice-card", "expedition-map-caption" })
                foreach (var panel in root.Query<VisualElement>(className: className).ToList())
                    if (OddfolkStyleTokens.Owns(_root, panel) && !panel.ClassListContains("paper-panel") && windowMaterials.Add(panel))
                        AddSurface(panel, SurfaceKind.WindowMaterial);
            var buttonParents = new Dictionary<VisualElement, InkSurface>();
            foreach (var button in root.Query<Button>().ToList())
            {
                if (!OddfolkStyleTokens.Owns(_root, button) || !button.ClassListContains("button")) continue;
                if (!buttonParents.TryGetValue(button.parent, out var surface))
                {
                    surface = AddSurface(button.parent, SurfaceKind.Buttons);
                    buttonParents.Add(button.parent, surface);
                }
                AddState(button, surface);
            }
            foreach (var slider in root.Query<Slider>().ToList()) AddSlider(slider);
            foreach (var slider in root.Query<SliderInt>().ToList()) AddSlider(slider);
            foreach (var toggle in root.Query<Toggle>().ToList())
            {
                // Foldout headers also contain native Toggles; only explicit switches get switch paint.
                if (!OddfolkStyleTokens.Owns(_root, toggle) || !toggle.ClassListContains("toggle")) continue;
                var input = toggle.Q(className: "unity-toggle__input");
                if (input != null) AddState(toggle, AddSurface(input, SurfaceKind.Toggle));
            }
            foreach (var radio in root.Query<RadioButton>().ToList())
            {
                if (!OddfolkStyleTokens.Owns(_root, radio)) continue;
                var check = radio.Q(className: "unity-radio-button__checkmark-background");
                if (check != null) AddState(radio, AddSurface(check, SurfaceKind.Radio));
            }
            foreach (var progress in root.Query<ProgressBar>().ToList())
            {
                if (!OddfolkStyleTokens.Owns(_root, progress)) continue;
                var background = progress.Q(className: "unity-progress-bar__background");
                if (background != null) AddState(progress, AddSurface(background, SurfaceKind.Progress));
            }
        }

        private T FindOwned<T>(string name = null, string className = null) where T : VisualElement
        {
            foreach (var candidate in _root.Query<T>(name, className).ToList())
                if (OddfolkStyleTokens.Owns(_root, candidate)) return candidate;
            return null;
        }

        private void RootGeometryChanged(GeometryChangedEvent evt)
        {
            UpdateLayoutClass();
            _readingScrim?.MarkDirtyRepaint();
        }
        private void ReadingGeometryChanged(GeometryChangedEvent evt) => _readingScrim?.MarkDirtyRepaint();
        private void ReadingScrollChanged(float value) => _readingScrim?.MarkDirtyRepaint();
        private void UpdateLayoutClass()
        {
            _root.EnableInClassList("compact-hud", _root.contentRect.width < 1100f);
        }
        private void AddSlider(VisualElement slider)
        {
            if (!OddfolkStyleTokens.Owns(_root, slider) || !slider.ClassListContains("slider")) return;
            var container = slider.Q(className: "unity-base-slider__drag-container");
            if (container != null) AddState(slider, AddSurface(container, SurfaceKind.Slider));
        }
        private InkSurface AddSurface(VisualElement parent, SurfaceKind kind)
        {
            var surface = new InkSurface(kind);
            var index = kind != SurfaceKind.Panel && kind != SurfaceKind.WindowMaterial && parent.childCount > 0 && parent[0] is InkSurface ? 1 : 0;
            if (kind == SurfaceKind.HudScrim)
            {
                var backdrop = FindOwned<Image>("sceneBackdrop");
                index = backdrop != null && backdrop.parent == parent ? parent.IndexOf(backdrop) + 1 : 0;
            }
            parent.Insert(index, surface);
            _surfaces.Add(surface);
            return surface;
        }
        private void AddState(VisualElement owner, InkSurface surface)
        {
            var state = new ControlState(owner, surface, _focusVisibility);
            surface.states.Add(state);
            _states.Add(state);
        }
        public void Refresh()
        {
            OddfolkAppearanceProfile.RefreshOwnedRoot(_root);
            OddfolkPaintedAssets.RefreshIcons(_root);
            foreach (var state in _states) state.RefreshContentWidth();
            foreach (var surface in _surfaces) surface.RefreshColors();
        }
        private void RepaintFocus()
        {
            foreach (var surface in _surfaces) surface.MarkDirtyRepaint();
        }
        public void Dispose()
        {
            _focusVisibility.Dispose();
            _root.UnregisterCallback<GeometryChangedEvent>(RootGeometryChanged);
            _readingZone?.UnregisterCallback<GeometryChangedEvent>(ReadingGeometryChanged);
            _readingZone = null;
            if (_readingScroll != null) _readingScroll.verticalScroller.valueChanged -= ReadingScrollChanged;
            _readingScroll = null;
            _readingScrim = null;
            _root.RemoveFromClassList("compact-hud");
            foreach (var state in _states) state.Dispose();
            foreach (var surface in _surfaces)
            {
                surface.Dispose();
                surface.RemoveFromHierarchy();
            }
            _states.Clear();
            _surfaces.Clear();
        }

        private enum SurfaceKind { Grain, HudScrim, Panel, Buttons, Slider, Toggle, Radio, Progress, WindowMaterial, Divider }
        private sealed class ControlState : IDisposable
        {
            public readonly VisualElement owner;
            private readonly InkSurface _surface;
            private readonly OddfolkFocusVisibility _focusVisibility;
            public bool hovered, pressed, focused;
            public bool showFocus => focused && _focusVisibility.IsVisible;
            private IVisualElementScheduledItem _pressReset;
            private readonly StyleLength _initialMinWidth;
            private bool _ownsContentWidth;
            public ControlState(VisualElement element, InkSurface surface, OddfolkFocusVisibility focusVisibility)
            {
                owner = element; _surface = surface;
                _initialMinWidth = owner.style.minWidth;
                _focusVisibility = focusVisibility;
                // A repaint layer may be rebuilt while native focus stays on the same control.
                var currentFocus = owner.panel?.focusController.focusedElement as VisualElement;
                focused = currentFocus != null && (currentFocus == owner || owner.Contains(currentFocus));
                owner.RegisterCallback<PointerEnterEvent>(Enter);
                owner.RegisterCallback<PointerLeaveEvent>(Leave);
                owner.RegisterCallback<PointerDownEvent>(Down);
                owner.RegisterCallback<PointerUpEvent>(Up);
                owner.RegisterCallback<PointerCaptureOutEvent>(CaptureOut);
                owner.RegisterCallback<FocusInEvent>(FocusIn);
                owner.RegisterCallback<FocusOutEvent>(FocusOut);
                owner.RegisterCallback<NavigationSubmitEvent>(Submit);
                owner.RegisterCallback<KeyDownEvent>(KeyDown);
                owner.RegisterCallback<KeyUpEvent>(KeyUp);
                owner.RegisterCallback<ChangeEvent<float>>(FloatChanged);
                owner.RegisterCallback<ChangeEvent<int>>(IntChanged);
                owner.RegisterCallback<ChangeEvent<bool>>(BoolChanged);
                owner.RegisterCallback<GeometryChangedEvent>(GeometryChanged);
                owner.RegisterCallback<CustomStyleResolvedEvent>(StyleResolved);
            }
            private void Enter(PointerEnterEvent evt) { hovered = true; Repaint(); }
            private void Leave(PointerLeaveEvent evt) { hovered = false; SetPressed(false); }
            private void Down(PointerDownEvent evt) { if (evt.button == 0) SetPressed(true); }
            private void Up(PointerUpEvent evt) => SetPressed(false);
            private void CaptureOut(PointerCaptureOutEvent evt) => SetPressed(false);
            private void FocusIn(FocusInEvent evt) { focused = true; Repaint(); }
            private void FocusOut(FocusOutEvent evt) { focused = false; SetPressed(false); }
            private void KeyDown(KeyDownEvent evt)
            {
                if (evt.keyCode == KeyCode.Space || evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter) SetPressed(true);
            }
            private void KeyUp(KeyUpEvent evt) => SetPressed(false);
            private void Submit(NavigationSubmitEvent evt)
            {
                SetPressed(true);
                _pressReset?.Pause();
                _pressReset = owner.schedule.Execute(() => SetPressed(false)).StartingIn(100);
            }
            private void FloatChanged(ChangeEvent<float> evt) => Repaint();
            private void IntChanged(ChangeEvent<int> evt) => Repaint();
            private void BoolChanged(ChangeEvent<bool> evt) => Repaint();
            private void GeometryChanged(GeometryChangedEvent evt) { RefreshContentWidth(); Repaint(); }
            private void StyleResolved(CustomStyleResolvedEvent evt) { RefreshContentWidth(); Repaint(); }
            public void RefreshContentWidth()
            {
                if (!(owner is Button button) || !owner.ClassListContains("content-sized")) return;
                // Absolute icon children prevent Yoga from measuring the Button's own text.
                // Size this reusable role from the actual localized font, then round to the grid.
                var measured = button.MeasureTextSize(button.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                var style = button.resolvedStyle;
                var width = measured.x + style.paddingLeft + style.paddingRight + style.borderLeftWidth + style.borderRightWidth;
                if (float.IsNaN(width) || float.IsInfinity(width) || measured.x <= 0) return;
                width = Mathf.Ceil(width / 4f) * 4f;
                if (!_ownsContentWidth || Mathf.Abs(owner.style.minWidth.value.value - width) > .1f)
                    owner.style.minWidth = width;
                _ownsContentWidth = true;
            }
            private void SetPressed(bool value)
            {
                pressed = value;
                owner.EnableInClassList("ink-pressed", value && owner is Button);
                Repaint();
            }
            private void Repaint() => _surface.MarkDirtyRepaint();
            public void Dispose()
            {
                _pressReset?.Pause();
                if (_ownsContentWidth) owner.style.minWidth = _initialMinWidth;
                owner.RemoveFromClassList("ink-pressed");
                owner.UnregisterCallback<PointerEnterEvent>(Enter);
                owner.UnregisterCallback<PointerLeaveEvent>(Leave);
                owner.UnregisterCallback<PointerDownEvent>(Down);
                owner.UnregisterCallback<PointerUpEvent>(Up);
                owner.UnregisterCallback<PointerCaptureOutEvent>(CaptureOut);
                owner.UnregisterCallback<FocusInEvent>(FocusIn);
                owner.UnregisterCallback<FocusOutEvent>(FocusOut);
                owner.UnregisterCallback<NavigationSubmitEvent>(Submit);
                owner.UnregisterCallback<KeyDownEvent>(KeyDown);
                owner.UnregisterCallback<KeyUpEvent>(KeyUp);
                owner.UnregisterCallback<ChangeEvent<float>>(FloatChanged);
                owner.UnregisterCallback<ChangeEvent<int>>(IntChanged);
                owner.UnregisterCallback<ChangeEvent<bool>>(BoolChanged);
                owner.UnregisterCallback<GeometryChangedEvent>(GeometryChanged);
                owner.UnregisterCallback<CustomStyleResolvedEvent>(StyleResolved);
            }
        }

        private sealed class InkSurface : VisualElement, IDisposable
        {
            public readonly List<ControlState> states = new List<ControlState>();
            private readonly SurfaceKind _kind;
            private readonly OddfolkStyleTokens _styleTokens;
            public VisualElement readingZone;
            private const int ScrimBands = 14;
            private const int ScrimColumns = ScrimBands + 2;
            private const float ScrimFalloff = 140f;
            private readonly Vertex[] _scrimVertices;
            private readonly ushort[] _scrimIndices;
            private Color _scrimSurface;
            private readonly Texture2D _grain;
            private readonly Vertex[] _materialVertices = new Vertex[4];
            private readonly Vertex[] _paintVertices = new Vertex[36];
            private readonly ushort[] _paintIndices = new ushort[54];
            private static readonly ushort[] MaterialIndices = { 0, 1, 2, 2, 3, 0 };
            private Color _accent;
            private Color _accentHover;
            private Color _face;
            private Color _hover;
            private Color _selected;
            private Color _selectedHover;
            private Color _onSelected;
            private Color _recovery;
            private Color _recoveryHover;
            private Color _thumbEdge;
            private Color _focusBacking;
            private Color _hudSurface;
            private Color _toolSelection;
            private Color _rangeFill;
            private Color _progressFill;
            private Color _materialEdge;
            private Color _disabledText;
            private Color _cardFace, _cardHover, _cardSelected, _cardSelectedHover, _cardSelectionEdge;
            private Color _cardLockedSelected, _cardLockedSelectedHover, _dangerFace, _dangerHover, _dangerPressed;
            private float _cardSelectedEdgeWidth = 2f;
            private Color _focus;
            private Color _disabled;
            private Color _edge;
            private Color _panelFace;
            private Color _panelEdge;
            private Color _shadow;
            private Color _primaryEdge;
            private Color _selectedEdge;
            private Color _controlPaper;
            private Color _toggleOff;
            private Color _toggleEdge;
            private Color _railMuted;
            private Color _hudRail;
            private Color _hudEdge;
            private float _decorationOpacity = 1f;
            private float _edgeWidth = 1.15f;
            public InkSurface(SurfaceKind kind)
            {
                _kind = kind;
                if (kind == SurfaceKind.HudScrim)
                {
                    AddToClassList("hud-reading-scrim");
                    _scrimVertices = new Vertex[ScrimColumns * ScrimColumns];
                    _scrimIndices = new ushort[(ScrimColumns - 1) * (ScrimColumns - 1) * 6];
                    var index = 0;
                    for (var row = 0; row < ScrimColumns - 1; row++)
                        for (var column = 0; column < ScrimColumns - 1; column++)
                        {
                            var topLeft = row * ScrimColumns + column;
                            _scrimIndices[index++] = (ushort)topLeft;
                            _scrimIndices[index++] = (ushort)(topLeft + 1);
                            _scrimIndices[index++] = (ushort)(topLeft + ScrimColumns + 1);
                            _scrimIndices[index++] = (ushort)(topLeft + ScrimColumns + 1);
                            _scrimIndices[index++] = (ushort)(topLeft + ScrimColumns);
                            _scrimIndices[index++] = (ushort)topLeft;
                        }
                }
                if (kind == SurfaceKind.Buttons) _grain = Resources.Load<Texture2D>("OddfolkUI/MineralSatinGrain");
                pickingMode = PickingMode.Ignore;
                focusable = false;
                AddToClassList("ink-surface");
                if (kind == SurfaceKind.Grain) AddToClassList("ink-grain-only");
                if (kind == SurfaceKind.Panel || kind == SurfaceKind.Grain)
                {
                    var mask = new VisualElement { pickingMode = PickingMode.Ignore, focusable = false };
                    mask.AddToClassList("ink-panel-grain-mask");
                    var grain = new VisualElement { pickingMode = PickingMode.Ignore, focusable = false };
                    grain.AddToClassList("ink-panel-grain");
                    mask.Add(grain);
                    Add(mask);
                }
                generateVisualContent += Draw;
                _styleTokens = new OddfolkStyleTokens(this, RefreshColors);
                ResolveColors(this);
            }
            public void RefreshColors()
            {
                ResolveColors(this);
                MarkDirtyRepaint();
            }
            public void Dispose() => _styleTokens.Dispose();
            private void ResolveColors(VisualElement scope)
            {
                _accent = OddfolkStyleTokens.ReadColor(scope, "--of-accent", new Color32(233, 183, 126, 255));
                _accentHover = OddfolkStyleTokens.ReadColor(scope, "--of-accent-hover", new Color32(246, 204, 154, 255));
                _face = OddfolkStyleTokens.ReadColor(scope, "--of-button-face", new Color32(81, 70, 95, 255));
                _hover = OddfolkStyleTokens.ReadColor(scope, "--of-button-hover", new Color32(110, 73, 74, 255));
                _selected = OddfolkStyleTokens.ReadColor(scope, "--of-selected-face", new Color32(185, 169, 211, 255));
                _selectedHover = OddfolkStyleTokens.ReadColor(scope, "--of-selected-hover", new Color32(206, 190, 231, 255));
                _onSelected = OddfolkStyleTokens.ReadColor(scope, "--of-on-selected", new Color32(37, 31, 48, 255));
                _recovery = OddfolkStyleTokens.ReadColor(scope, "--of-recovery-face", new Color32(185, 169, 211, 255));
                _recoveryHover = OddfolkStyleTokens.ReadColor(scope, "--of-recovery-hover", new Color32(206, 190, 231, 255));
                _focus = OddfolkStyleTokens.ReadColor(scope, "--of-focus", new Color32(255, 226, 184, 255));
                _focusBacking = OddfolkStyleTokens.ReadColor(scope, "--of-focus-backing", new Color32(33, 25, 44, 255));
                _hudSurface = OddfolkStyleTokens.ReadColor(scope, "--of-hud-surface", new Color(30f / 255f, 25f / 255f, 40f / 255f, 0.86f));
                _scrimSurface = OddfolkStyleTokens.ReadColor(scope, "--of-scene-scrim-surface", new Color(30f / 255f, 25f / 255f, 40f / 255f, 0.74f));
                _rangeFill = OddfolkStyleTokens.ReadColor(scope, "--of-range-fill", new Color32(239, 189, 131, 255));
                // Progress is a control value, not the semantic HUD warning/light resource.
                _progressFill = OddfolkStyleTokens.ReadColor(scope, "--of-progress-fill", _rangeFill);
                _materialEdge = OddfolkStyleTokens.ReadColor(scope, "--of-material-edge", new Color(0.80f, 0.65f, 0.53f, 0.30f));
                _disabledText = OddfolkStyleTokens.ReadColor(scope, "--of-button-disabled-text", new Color32(191, 176, 205, 255));
                _cardFace = OddfolkStyleTokens.ReadColor(scope, "--of-card-face", new Color32(64, 51, 62, 255));
                _cardHover = OddfolkStyleTokens.ReadColor(scope, "--of-card-hover", new Color32(82, 64, 78, 255));
                _cardSelected = OddfolkStyleTokens.ReadColor(scope, "--of-card-selected", new Color32(94, 69, 53, 255));
                _cardSelectedHover = OddfolkStyleTokens.ReadColor(scope, "--of-card-selected-hover", new Color32(109, 79, 59, 255));
                _cardSelectionEdge = OddfolkStyleTokens.ReadColor(scope, "--of-card-selection-edge", _rangeFill);
                _cardLockedSelected = OddfolkStyleTokens.ReadColor(scope, "--of-card-locked-selected", _cardFace);
                _cardLockedSelectedHover = OddfolkStyleTokens.ReadColor(scope, "--of-card-locked-selected-hover", _cardHover);
                _cardSelectedEdgeWidth = Mathf.Max(1f, OddfolkStyleTokens.ReadFloat(scope, "--of-card-selected-edge-width", 2f));
                _dangerFace = OddfolkStyleTokens.ReadColor(scope, "--of-danger-face", new Color32(143, 61, 59, 255));
                _dangerHover = OddfolkStyleTokens.ReadColor(scope, "--of-danger-hover", new Color32(168, 77, 70, 255));
                _dangerPressed = OddfolkStyleTokens.ReadColor(scope, "--of-danger-pressed", new Color32(121, 49, 48, 255));
                _toolSelection = OddfolkStyleTokens.ReadColor(scope, "--of-tool-selection", new Color32(239, 189, 131, 255));
                _thumbEdge = OddfolkStyleTokens.ReadColor(scope, "--of-thumb-edge", new Color32(38, 30, 44, 255));
                _disabled = OddfolkStyleTokens.ReadColor(scope, "--of-button-disabled", new Color32(66, 58, 77, 255));
                _edge = OddfolkStyleTokens.ReadColor(scope, "--of-shape-edge", new Color32(157, 139, 168, 255));
                _panelFace = OddfolkStyleTokens.ReadColor(scope, "--of-panel-face", new Color(42f / 255f, 36f / 255f, 55f / 255f, 0.88f));
                _panelEdge = OddfolkStyleTokens.ReadColor(scope, "--of-panel-edge", Color.clear);
                _shadow = OddfolkStyleTokens.ReadColor(scope, "--of-shadow", new Color(0, 0, 0, 0.22f));
                _primaryEdge = OddfolkStyleTokens.ReadColor(scope, "--of-primary-edge", Color.clear);
                _selectedEdge = OddfolkStyleTokens.ReadColor(scope, "--of-selected-edge", Color.clear);
                _controlPaper = OddfolkStyleTokens.ReadColor(scope, "--of-control-paper", new Color32(238, 224, 203, 255));
                _toggleOff = OddfolkStyleTokens.ReadColor(scope, "--of-toggle-off", new Color32(101, 87, 114, 255));
                _toggleEdge = OddfolkStyleTokens.ReadColor(scope, "--of-toggle-edge", _materialEdge);
                _railMuted = OddfolkStyleTokens.ReadColor(scope, "--of-rail-muted", new Color32(107, 94, 123, 255));
                _hudRail = OddfolkStyleTokens.ReadColor(scope, "--of-hud-rail", new Color32(101, 87, 114, 255));
                _hudEdge = OddfolkStyleTokens.ReadColor(scope, "--of-hud-edge", Color.clear);
                _decorationOpacity = Mathf.Clamp01(OddfolkStyleTokens.ReadFloat(scope, "--of-decoration-opacity", 1f));
                _edgeWidth = Mathf.Max(1f, OddfolkStyleTokens.ReadFloat(scope, "--of-edge-width", 1.15f));
            }
            private void Draw(MeshGenerationContext ctx)
            {
                // Resolve after the completed style cascade, including styles applied later than an ancestor event.
                ResolveColors(this);
                if (contentRect.width < 1 || contentRect.height < 1) return;
                var p = ctx.painter2D;
                if (_kind == SurfaceKind.HudScrim) { DrawReadingScrim(ctx); return; }
                if (_kind == SurfaceKind.Grain) return;
                if (_kind == SurfaceKind.Divider) { OddfolkDividerPainter.Draw(ctx, this, contentRect); return; }
                if (_kind == SurfaceKind.WindowMaterial)
                {
                    var style = OddfolkWindowFramePainter.ReadStyle(this);
                    if (style != OddfolkWindowFrameStyle.Original && !parent.ClassListContains("context-compact"))
                        OddfolkWindowFramePainter.Draw(ctx, this, contentRect, style);
                    return;
                }
                if (_kind == SurfaceKind.Panel)
                {
                    var rect = new Rect(2, 2, contentRect.width - 4, contentRect.height - 4);
                    var radius = parent != null ? Mathf.Max(0f, parent.resolvedStyle.borderTopLeftRadius - 2f) : 14f;
                    if (_decorationOpacity > 0)
                        Rounded(p, Offset(rect, 0, 3), radius, _shadow, Color.clear, 0);
                    var frameStyle = OddfolkWindowFramePainter.ReadStyle(this);
                    if (frameStyle != OddfolkWindowFrameStyle.Original)
                    {
                        OddfolkWindowFramePainter.Draw(ctx, this, Expand(rect, 8f), frameStyle);
                        return;
                    }
                    var panelArtwork = OddfolkStyleTokens.ReadFloat(this, "--of-light-panel-art", 0f) > .5f
                        ? OddfolkPaintedAssets.MistPanel : OddfolkPaintedAssets.Panel;
                    if (OddfolkStyleTokens.ReadFloat(this, "--of-dusk-panel-art", 0f) > .5f && OddfolkPaintedAssets.DuskPanel)
                        panelArtwork = OddfolkPaintedAssets.DuskPanel;
                    if (_decorationOpacity > 0 && panelArtwork && OddfolkStyleTokens.ReadFloat(this, "--of-panel-art-enabled", 1f) > .5f)
                    {
                        var artworkTint = OddfolkStyleTokens.ReadColor(this, "--of-panel-art-tint", Color.white);
                        DrawPainted(ctx, panelArtwork, Expand(rect, 10f), artworkTint, 26f, .07f, .0933f);
                        if (OddfolkStyleTokens.ReadFloat(this, "--of-profile-frame", 0f) > .5f)
                            Rounded(p, rect, radius, Color.clear, _panelEdge, _edgeWidth);
                        return;
                    }
                    var painted = _decorationOpacity > 0 && OddfolkPaintedAssets.Frame;
                    Rounded(p, rect, radius, _panelFace, painted ? Color.clear : _panelEdge, _edgeWidth);
                    if (_decorationOpacity > 0 && OddfolkPaintedAssets.Frame)
                    {
                        var rim = _materialEdge;
                        if (OddfolkStyleTokens.ReadFloat(this, "--of-profile-frame", 0f) < .5f)
                            rim.a = Mathf.Max(rim.a, .62f);
                        DrawPainted(ctx, OddfolkPaintedAssets.Frame, rect, rim, 24f, .14f, .14f);
                    }
                    return;
                }
                foreach (var state in states)
                {
                    var owner = state.owner;
                    if (owner.panel == null || owner.resolvedStyle.display == DisplayStyle.None || !owner.visible) continue;
                    // Read the native owner for every control, including ProgressBar and local overrides.
                    // Grouped buttons share a sibling layer; field internals are implementation details.
                    ResolveColors(owner);
                    if (_kind == SurfaceKind.Buttons) DrawButton(ctx, state);
                    else if (_kind == SurfaceKind.Slider) DrawSlider(p, state);
                    else if (_kind == SurfaceKind.Toggle) DrawToggle(p, state);
                    else if (_kind == SurfaceKind.Radio) DrawRadio(p, state);
                    else DrawProgress(p, state);
                }
            }
            private void DrawReadingScrim(MeshGenerationContext ctx)
            {
                if (_decorationOpacity <= 0 || readingZone == null || readingZone.panel == null) return;
                var bounds = this.WorldToLocal(readingZone.worldBound);
                if (float.IsNaN(bounds.xMax) || float.IsNaN(bounds.yMax) || float.IsInfinity(bounds.xMax) || float.IsInfinity(bounds.yMax)) return;
                var right = Mathf.Clamp(bounds.xMax, 0, contentRect.width);
                var bottom = Mathf.Clamp(bounds.yMax, 0, contentRect.height);
                if (right <= 0 || bottom <= 0) return;
                // One flat-alpha core from the scene's top/left through actual reading bounds.
                // A shared grid partitions the exterior right/down falloff into disjoint cells.
                // No grain, stacked fills, rounded per-group cards or fade beneath live text.
                for (var row = 0; row < ScrimColumns; row++)
                {
                    var y = row == 0 ? 0f : bottom + (row - 1) * ScrimFalloff / ScrimBands;
                    var remainingY = row <= 1 ? 1f : 1f - (row - 1f) / ScrimBands;
                    for (var column = 0; column < ScrimColumns; column++)
                    {
                        var x = column == 0 ? 0f : right + (column - 1) * ScrimFalloff / ScrimBands;
                        var remainingX = column <= 1 ? 1f : 1f - (column - 1f) / ScrimBands;
                        var tint = _scrimSurface;
                        tint.a *= remainingX * remainingY;
                        _scrimVertices[row * ScrimColumns + column] = new Vertex
                        {
                            position = new Vector3(x, y, Vertex.nearZ), tint = tint
                        };
                    }
                }
                var mesh = ctx.Allocate(_scrimVertices.Length, _scrimIndices.Length);
                mesh.SetAllVertices(_scrimVertices);
                mesh.SetAllIndices(_scrimIndices);
            }
            private void DrawButton(MeshGenerationContext ctx, ControlState state)
            {
                var p = ctx.painter2D;
                var rect = this.WorldToLocal(state.owner.worldBound);
                if (rect.width < 1 || rect.height < 1 || float.IsNaN(rect.x) || float.IsNaN(rect.y) || float.IsNaN(rect.width) || float.IsNaN(rect.height)) return;
                rect = Expand(rect, -1f);
                var enabled = state.owner.enabledInHierarchy;
                var selectedTab = state.owner.ClassListContains("selected-tab");
                var tool = state.owner.ClassListContains("tool-slot");
                var selectedTool = state.owner.ClassListContains("selected-tool");
                var primary = state.owner.ClassListContains("primary");
                var recovery = state.owner.ClassListContains("recovery-action");
                var danger = state.owner.ClassListContains("danger");
                var card = state.owner.ClassListContains("material-card");
                var cardSelected = card && state.owner.ClassListContains("is-selected");
                var cardLocked = card && state.owner.ClassListContains("is-locked");
                // Several button variants can share one parent's paint surface.
                // Read variant tokens from the native owner, not its shared parent.
                var ordinaryFace = OddfolkStyleTokens.ReadColor(state.owner, "--of-button-face", _face);
                var ordinaryHover = OddfolkStyleTokens.ReadColor(state.owner, "--of-button-hover", _hover);
                var face = selectedTab ? _selected : primary ? _accent : recovery ? _recovery : ordinaryFace;
                if (danger) face = _dangerFace;
                if (!enabled) face = _disabled;
                else if (state.pressed) face = danger ? _dangerPressed : selectedTab ? _selected : primary ? _accent : recovery ? _recovery : ordinaryHover;
                else if (state.hovered) face = danger ? _dangerHover : selectedTab ? _selectedHover : primary ? _accentHover : recovery ? _recoveryHover : ordinaryHover;
                if (tool && (selectedTool || !state.hovered && !state.pressed)) face = _decorationOpacity <= 0 ? _face : _hudSurface;
                if (card && enabled)
                {
                    // Inspection is independent of reachability: a locked selection has its own material.
                    // None of the card states uses the primary-action pigment.
                    var tinted = cardSelected && !cardLocked;
                    face = state.hovered || state.pressed ? (tinted ? _cardSelectedHover : _cardHover)
                        : tinted ? _cardSelected : _cardFace;
                    if (cardSelected && cardLocked)
                        face = state.hovered || state.pressed ? _cardLockedSelectedHover : _cardLockedSelected;
                }
                if (state.owner.ClassListContains("settings-tab"))
                {
                    // The current tab has a restrained fill and a baseline, unlike the
                    // primary brush action, pointer hover, or keyboard focus ring.
                    if (enabled && selectedTab)
                    {
                        var selectedFace = Color.Lerp(ordinaryFace, _selected, state.pressed ? .40f : state.hovered ? .33f : .23f);
                        Rounded(p, rect, 7, selectedFace, Color.clear, 0);
                        Line(p, _focus, _decorationOpacity <= 0 ? 3f : 2f, rect.x + 12, rect.yMax - 3, rect.xMax - 12, rect.yMax - 3);
                    }
                    else if (enabled && (state.hovered || state.pressed))
                        Rounded(p, rect, 7, ordinaryHover, Color.clear, 0);
                    DrawButtonFocus(p, rect, enabled && state.showFocus);
                    return;
                }
                var quiet = state.owner.ClassListContains("quiet-action")
                    || state.owner.ClassListContains("settings-tab") && !selectedTab;
                if (quiet && _decorationOpacity > 0)
                {
                    if (enabled && (state.hovered || state.pressed))
                    {
                        Rounded(p, rect, 7, face, Color.clear, 0);
                        // The same warm painted contour as Done makes a quiet hover
                        // belong to its theme without showing a keyboard focus ring.
                        if (OddfolkPaintedAssets.Frame)
                            DrawPainted(ctx, OddfolkPaintedAssets.Frame, rect,
                                OddfolkStyleTokens.ReadColor(state.owner, "--of-subtle-button-edge", _materialEdge),
                                10f, .14f, .14f);
                    }
                    DrawButtonFocus(p, rect, enabled && state.showFocus);
                    return;
                }
                if (_decorationOpacity <= 0)
                {
                    if (_decorationOpacity <= 0) face.a = 1f;
                    var edge = card && cardSelected ? _cardSelectionEdge : selectedTab ? _selectedEdge : primary ? _primaryEdge : _edge;
                    Rounded(p, rect, 7, face, selectedTool ? _toolSelection : edge, selectedTool ? 2 : cardSelected ? _cardSelectedEdgeWidth : _edgeWidth);
                    if (selectedTool) DrawToolCheck(p, rect);
                    DrawButtonFocus(p, rect, enabled && state.showFocus);
                    return;
                }
                var amberBrush = enabled && (selectedTab || primary) && !danger
                    && OddfolkStyleTokens.ReadFloat(state.owner, "--of-amber-art", 1f) > .5f && OddfolkPaintedAssets.AmberButton;
                if (!amberBrush) Rounded(p, Offset(rect, 0, 2), 9, OddfolkStyleTokens.ReadColor(state.owner, "--of-shadow", _shadow), Color.clear, 0);
                var materialEdge = cardSelected ? _cardSelectionEdge : primary ? _primaryEdge : OddfolkStyleTokens.ReadColor(state.owner, "--of-material-edge", _materialEdge);
                if (!enabled) materialEdge.a *= 0.45f;
                // One closed contour follows the face. No disconnected white top/bottom strokes.
                if (amberBrush)
                {
                    var tint = state.pressed
                        ? OddfolkStyleTokens.ReadColor(state.owner, "--of-amber-pressed-tint", new Color32(232, 222, 204, 255))
                        : state.hovered
                            ? OddfolkStyleTokens.ReadColor(state.owner, "--of-amber-hover-tint", new Color32(255, 245, 214, 255))
                            : Color.white;
                    DrawPainted(ctx, OddfolkPaintedAssets.AmberButton, rect, tint, 9f, .055f, .18f,
                        new Rect(49f / 2172f, 132f / 724f, 2084f / 2172f, 476f / 724f));
                }
                else if ((selectedTab || primary) && !danger && OddfolkPaintedAssets.NeutralBrush)
                    DrawPainted(ctx, OddfolkPaintedAssets.NeutralBrush, rect, face, 9f, .055f, .18f,
                        new Rect(48f / 2171f, 125f / 724f, 2099f / 2171f, 486f / 724f));
                else if (OddfolkPaintedAssets.Button)
                {
                    DrawPainted(ctx, OddfolkPaintedAssets.Button, rect, face, 10f, .07f, .14f);
                    if (OddfolkPaintedAssets.Frame)
                        DrawPainted(ctx, OddfolkPaintedAssets.Frame, rect, selectedTool ? Color.clear : materialEdge, 10f, .14f, .14f);
                }
                else Rounded(p, rect, 9, face, selectedTool ? Color.clear : materialEdge, cardSelected ? _cardSelectedEdgeWidth : _edgeWidth);
                DrawGrain(ctx, Expand(rect, -5), enabled ? 0.016f : 0.008f);
                if (selectedTool) { Rounded(p, rect, 9, Color.clear, _toolSelection, 2); DrawToolCheck(p, rect); }
                DrawButtonFocus(p, rect, enabled && state.showFocus);
            }
            private void DrawButtonFocus(Painter2D p, Rect rect, bool focused)
            {
                if (!focused) return;
                // The entire focus contour stays inside the native target. ScrollTo can
                // reveal it completely without extra, invisible hit area or layout shifts.
                var inset = Expand(rect, -2f);
                Rounded(p, inset, 6, Color.clear, _focusBacking, _decorationOpacity <= 0 ? 4.5f : 3.5f);
                Rounded(p, inset, 6, Color.clear, _focus, _decorationOpacity <= 0 ? 2.5f : 1.5f);
            }
            private void DrawPainted(MeshGenerationContext ctx, Texture2D texture, Rect rect, Color tint, float inset, float uvInsetX, float uvInsetY, Rect? sourceRegion = null)
            {
                if (tint.a <= 0 || rect.width <= 0 || rect.height <= 0) return;
                var sx = Mathf.Min(inset, rect.width * .25f);
                var sy = Mathf.Min(inset, rect.height * .25f);
                for (var row = 0; row < 3; row++)
                for (var col = 0; col < 3; col++)
                {
                    var x0 = col == 0 ? rect.xMin : col == 1 ? rect.xMin + sx : rect.xMax - sx;
                    var x1 = col == 0 ? rect.xMin + sx : col == 1 ? rect.xMax - sx : rect.xMax;
                    var y0 = row == 0 ? rect.yMin : row == 1 ? rect.yMin + sy : rect.yMax - sy;
                    var y1 = row == 0 ? rect.yMin + sy : row == 1 ? rect.yMax - sy : rect.yMax;
                    var u0 = col == 0 ? 0f : col == 1 ? uvInsetX : 1f - uvInsetX;
                    var u1 = col == 0 ? uvInsetX : col == 1 ? 1f - uvInsetX : 1f;
                    var v0 = row == 0 ? 1f : row == 1 ? 1f - uvInsetY : uvInsetY;
                    var v1 = row == 0 ? 1f - uvInsetY : row == 1 ? uvInsetY : 0f;
                    if (sourceRegion.HasValue)
                    {
                        var region = sourceRegion.Value;
                        u0 = region.x + u0 * region.width; u1 = region.x + u1 * region.width;
                        v0 = region.y + v0 * region.height; v1 = region.y + v1 * region.height;
                    }
                    var n = (row * 3 + col) * 4;
                    _paintVertices[n] = new Vertex { position = new Vector3(x0, y0, Vertex.nearZ), tint = tint, uv = new Vector2(u0, v0) };
                    _paintVertices[n+1] = new Vertex { position = new Vector3(x1, y0, Vertex.nearZ), tint = tint, uv = new Vector2(u1, v0) };
                    _paintVertices[n+2] = new Vertex { position = new Vector3(x1, y1, Vertex.nearZ), tint = tint, uv = new Vector2(u1, v1) };
                    _paintVertices[n+3] = new Vertex { position = new Vector3(x0, y1, Vertex.nearZ), tint = tint, uv = new Vector2(u0, v1) };
                    var t = (row * 3 + col) * 6;
                    for (var i = 0; i < 6; i++) _paintIndices[t+i] = (ushort)(n + MaterialIndices[i]);
                }
                var mesh = ctx.Allocate(36, 54, texture);
                mesh.SetAllVertices(_paintVertices);
                mesh.SetAllIndices(_paintIndices);
            }
            private void DrawToolCheck(Painter2D p, Rect rect) =>
                Line(p, _toolSelection, 2.5f, rect.xMax - 24, rect.y + 15, rect.xMax - 20, rect.y + 19, rect.xMax - 12, rect.y + 10);
            private void DrawGrain(MeshGenerationContext ctx, Rect rect, float opacity)
            {
                if (_grain == null || _decorationOpacity <= 0 || rect.width <= 0 || rect.height <= 0) return;
                var mesh = ctx.Allocate(4, 6, _grain);
                var tint = new Color(1, 1, 1, opacity * _decorationOpacity);
                var u = rect.width / 320f;
                var v = rect.height / 320f;
                _materialVertices[0] = new Vertex { position = new Vector3(rect.x, rect.y, Vertex.nearZ), tint = tint, uv = new Vector2(0, v) };
                _materialVertices[1] = new Vertex { position = new Vector3(rect.xMax, rect.y, Vertex.nearZ), tint = tint, uv = new Vector2(u, v) };
                _materialVertices[2] = new Vertex { position = new Vector3(rect.xMax, rect.yMax, Vertex.nearZ), tint = tint, uv = new Vector2(u, 0) };
                _materialVertices[3] = new Vertex { position = new Vector3(rect.x, rect.yMax, Vertex.nearZ), tint = tint, uv = new Vector2(0, 0) };
                mesh.SetAllVertices(_materialVertices);
                mesh.SetAllIndices(MaterialIndices);
            }
            private void DrawSlider(Painter2D p, ControlState state)
            {
                var width = contentRect.width;
                if (width < 36) return;
                var y = contentRect.height * 0.5f;
                float fraction;
                if (state.owner is Slider slider) fraction = Mathf.InverseLerp(slider.lowValue, slider.highValue, slider.value);
                else if (state.owner is SliderInt integer) fraction = Mathf.InverseLerp(integer.lowValue, integer.highValue, integer.value);
                else return;
                var x = 16 + (width - 32) * fraction;
                var rail = new Rect(16, y - 3, width - 32, 6);
                var enabled = state.owner.enabledInHierarchy;
                Capsule(p, rail, enabled ? _railMuted : _disabled, Color.clear, 0);
                if (fraction > 0)
                    Capsule(p, new Rect(rail.x, rail.y, Mathf.Max(2, x - rail.x), rail.height), enabled ? _rangeFill : _disabledText, Color.clear, 0);
                var thumb = new Rect(x - 10, y - 10, 20, 20);
                if (enabled && state.showFocus)
                {
                    Rounded(p, Expand(thumb, 3.5f), 13.5f, Color.clear, _focusBacking, 4);
                    Rounded(p, Expand(thumb, 3.5f), 13.5f, Color.clear, _focus, _decorationOpacity <= 0 ? 2.5f : 1.5f);
                }
                // Keep the contrasting thumb edge even on the filled rail; hover/press strengthen its weight.
                if (_decorationOpacity <= 0)
                    Rounded(p, thumb, 10, enabled ? _controlPaper : _disabled, enabled ? _thumbEdge : _disabledText,
                        enabled && (state.hovered || state.pressed) ? 2 : 1.5f);
                else
                {
                    Diamond(p, thumb, enabled ? _controlPaper : _disabled, enabled ? _thumbEdge : _disabledText,
                        enabled && (state.hovered || state.pressed) ? 2 : 1.2f);
                    var facet = enabled ? _rangeFill : _disabledText;
                    facet.a = .65f;
                    p.fillColor = facet;
                    p.BeginPath(); p.MoveTo(thumb.center);
                    p.LineTo(new Vector2(thumb.xMax, thumb.center.y));
                    p.LineTo(new Vector2(thumb.center.x, thumb.yMax));
                    p.ClosePath(); p.Fill();
                }
            }
            private void DrawToggle(Painter2D p, ControlState state)
            {
                var on = state.owner is Toggle toggle && toggle.value;
                var rect = new Rect(2, 2, contentRect.width - 4, contentRect.height - 4);
                var enabled = state.owner.enabledInHierarchy;
                var trackEdge = _decorationOpacity <= 0 ? (on ? _selected : _edge)
                    : state.hovered || state.pressed ? _rangeFill : _toggleEdge;
                var trackFace = on ? (state.hovered || state.pressed ? _selectedHover : _selected) : _toggleOff;
                if (state.owner.ClassListContains("checkbox"))
                {
                    Rounded(p, rect, 3, enabled ? trackFace : _disabled, enabled ? trackEdge : _disabledText, _edgeWidth);
                    if (on) Line(p, enabled ? _onSelected : _disabledText, 2.5f,
                        rect.x + 6, rect.center.y, rect.center.x - 2, rect.yMax - 7, rect.xMax - 5, rect.y + 7);
                    if (enabled && state.showFocus)
                    {
                        Rounded(p, Expand(rect, -1.5f), 2, Color.clear, _focusBacking, 3);
                        Rounded(p, Expand(rect, -1.5f), 2, Color.clear, _focus, _decorationOpacity <= 0 ? 2 : 1.5f);
                    }
                    return;
                }
                Capsule(p, rect, enabled ? trackFace : _disabled, enabled ? trackEdge : _disabledText, _edgeWidth);
                const float knobDiameter = 22f;
                const float knobInset = 3f;
                var knob = new Rect(on ? rect.xMax - knobInset - knobDiameter : rect.x + knobInset,
                    rect.center.y - knobDiameter * 0.5f, knobDiameter, knobDiameter);
                var knobFace = !enabled ? _disabledText : on ? _onSelected : _controlPaper;
                Capsule(p, knob, knobFace, Color.clear, 0);
                if (on) Line(p, enabled ? _onSelected : _disabledText, 1.8f, rect.x + 8, rect.center.y, rect.x + 12, rect.center.y + 4, rect.x + 20, rect.center.y - 5);
                if (enabled && state.showFocus)
                {
                    Capsule(p, Expand(rect, -1.5f), Color.clear, _focusBacking, 3);
                    Capsule(p, Expand(rect, -1.5f), Color.clear, _focus, _decorationOpacity <= 0 ? 2 : 1.5f);
                }
            }
            private void DrawProgress(Painter2D p, ControlState state)
            {
                if (!(state.owner is ProgressBar progress)) return;
                var rect = new Rect(2, (contentRect.height - 8f) * 0.5f, contentRect.width - 4, 8f);
                var fraction = Mathf.InverseLerp(progress.lowValue, progress.highValue, progress.value);
                Rounded(p, rect, 4, _hudRail, _hudEdge, _edgeWidth);
                if (fraction > 0) Rounded(p, new Rect(rect.x, rect.y, rect.width * fraction, rect.height), 4,
                    state.owner.enabledInHierarchy ? _progressFill : _disabledText, Color.clear, 0);
            }
            private void DrawRadio(Painter2D p, ControlState state)
            {
                var on = state.owner is RadioButton radio && radio.value;
                var rect = new Rect(2, 2, contentRect.width - 4, contentRect.height - 4);
                var enabled = state.owner.enabledInHierarchy;
                // Radio focus belongs to the existing full-target USS outline, not a second glyph ring.
                var face = on ? (state.hovered || state.pressed ? _selectedHover : _selected) : _toggleOff;
                var outlined = !on && enabled && OddfolkStyleTokens.ReadFloat(state.owner, "--of-settings-outline-radio", 0f) > .5f;
                if (outlined && !state.hovered && !state.pressed) face = Color.clear;
                Capsule(p, rect, enabled ? face : _disabled, enabled ? outlined ? _focus : _edge : _disabledText, _edgeWidth);
                if (on) Capsule(p, Expand(rect, -6), enabled ? _onSelected : _disabledText, Color.clear, 0);
            }
            private static void Diamond(Painter2D p, Rect r, Color fill, Color edge, float lineWidth)
            {
                p.fillColor = fill; p.strokeColor = edge; p.lineWidth = lineWidth; p.lineJoin = LineJoin.Round;
                p.BeginPath(); p.MoveTo(new Vector2(r.center.x, r.y));
                p.LineTo(new Vector2(r.xMax, r.center.y));
                p.LineTo(new Vector2(r.center.x, r.yMax));
                p.LineTo(new Vector2(r.x, r.center.y)); p.ClosePath();
                p.Fill(); p.Stroke();
            }
            private static void Rounded(Painter2D p, Rect r, float radius, Color fill, Color edge, float lineWidth)
            {
                if (r.width <= 0 || r.height <= 0) return;
                radius = Mathf.Min(radius, Mathf.Min(r.width, r.height) * 0.5f);
                p.fillColor = fill; p.strokeColor = edge; p.lineWidth = lineWidth; p.lineJoin = LineJoin.Round;
                p.BeginPath();
                p.MoveTo(new Vector2(r.x + radius, r.y));
                p.LineTo(new Vector2(r.xMax - radius, r.y));
                p.ArcTo(new Vector2(r.xMax, r.y), new Vector2(r.xMax, r.y + radius), radius);
                p.LineTo(new Vector2(r.xMax, r.yMax - radius));
                p.ArcTo(new Vector2(r.xMax, r.yMax), new Vector2(r.xMax - radius, r.yMax), radius);
                p.LineTo(new Vector2(r.x + radius, r.yMax));
                p.ArcTo(new Vector2(r.x, r.yMax), new Vector2(r.x, r.yMax - radius), radius);
                p.LineTo(new Vector2(r.x, r.y + radius));
                p.ArcTo(new Vector2(r.x, r.y), new Vector2(r.x + radius, r.y), radius);
                p.ClosePath();
                if (fill.a > 0) p.Fill();
                if (lineWidth > 0 && edge.a > 0) p.Stroke();
            }
            private static void Capsule(Painter2D p, Rect r, Color fill, Color edge, float lineWidth)
            {
                if (r.width <= 0 || r.height <= 0) return;
                var radius = Mathf.Min(r.width, r.height) * 0.5f;
                p.fillColor = fill; p.strokeColor = edge; p.lineWidth = lineWidth; p.lineJoin = LineJoin.Round;
                p.BeginPath();
                for (var side = 0; side < 2; side++)
                {
                    var cx = side == 0 ? r.xMax - radius : r.x + radius;
                    for (var i = 0; i <= 12; i++)
                    {
                        var angle = (-90f + side * 180f + i * 15f) * Mathf.Deg2Rad;
                        var point = new Vector2(cx + Mathf.Cos(angle) * radius, r.center.y + Mathf.Sin(angle) * radius);
                        if (side == 0 && i == 0) p.MoveTo(point); else p.LineTo(point);
                    }
                }
                p.ClosePath();
                if (fill.a > 0) p.Fill();
                if (lineWidth > 0 && edge.a > 0) p.Stroke();
            }
            private static Rect Offset(Rect rect, float x, float y) => new Rect(rect.x + x, rect.y + y, rect.width, rect.height);
            private static Rect Expand(Rect rect, float amount) => new Rect(rect.x - amount, rect.y - amount, rect.width + amount * 2, rect.height + amount * 2);
            private static void Line(Painter2D p, Color color, float width, params float[] points)
            {
                p.strokeColor = color; p.lineWidth = width;
                p.BeginPath(); p.MoveTo(new Vector2(points[0], points[1]));
                for (var i = 2; i < points.Length; i += 2) p.LineTo(new Vector2(points[i], points[i + 1]));
                p.Stroke();
            }
        }
    }
}

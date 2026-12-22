using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    public enum OddfolkLightLabColor { Amber, Cyan, Violet }

    /// <summary>Presentation-only light settings. No progress, settings persistence or audio ownership.</summary>
    [Serializable]
    public struct OddfolkLightLabOptions
    {
        public OddfolkLightLabColor color;
        public float intensity;
        public float radius;
        public bool isOn;
        public float charge;
        public Vector2 anchor;
        public bool useCustomColor;
        public Color customColor;

        public static OddfolkLightLabOptions Default => new OddfolkLightLabOptions
        {
            color = OddfolkLightLabColor.Amber, intensity = 0.65f,
            radius = 56f, isOn = true, charge = 1f,
            anchor = new Vector2(0.5f, 0.5f), useCustomColor = false,
            customColor = new Color32(255, 197, 126, 255)
        };

        internal OddfolkLightLabOptions Normalized()
        {
            var result = this;
            if (color != OddfolkLightLabColor.Amber && color != OddfolkLightLabColor.Cyan && color != OddfolkLightLabColor.Violet)
                result.color = OddfolkLightLabColor.Amber;
            result.intensity = FiniteClamp(intensity, 0f, 1f);
            result.radius = FiniteClamp(radius, 0f, 120f);
            result.charge = FiniteClamp(charge, 0f, 1f);
            result.anchor = new Vector2(FiniteClamp(anchor.x, 0f, 1f, 0.5f), FiniteClamp(anchor.y, 0f, 1f, 0.5f));
            result.customColor = new Color(FiniteClamp(customColor.r, 0f, 1f), FiniteClamp(customColor.g, 0f, 1f),
                FiniteClamp(customColor.b, 0f, 1f), FiniteClamp(customColor.a, 0f, 1f));
            return result;
        }

        private static float FiniteClamp(float value, float min, float max, float nonFinite = 0f) =>
            float.IsNaN(value) || float.IsInfinity(value) ? nonFinite : Mathf.Clamp(value, min, max);
    }

    /// <summary>
    /// LIGHT LAB addendum. Opt-in static, event-driven local spill behind an existing Button.
    /// The button keeps its own text, focus, hit area, Clickable and callbacks. Dispose with its owner.
    /// </summary>
    public sealed class OddfolkLightLabBinding : IDisposable
    {
        private const string OwnerClass = "of-light-lab-owner";
        private static readonly CustomStyleProperty<float> OwnerEnabledProperty =
            new CustomStyleProperty<float>("--of-light-lab-enabled");
        private readonly Button _owner;
        private readonly SpillElement _spill;
        private readonly OddfolkStyleTokens _styleTokens;
        private readonly StyleSheet _styles;
        private readonly bool _addedOwnerStyles;
        private VisualElement _host;
        private OddfolkLightLabOptions _options;
        private bool _attached, _disposed, _hovered, _focused, _pointerPressed, _keyPressed;
        private bool _highContrast, _reducedMotion;
        private float _decorationOpacity = 1f;

        public OddfolkLightLabOptions Options => _options;
        public bool ReducedMotion => _reducedMotion;

        public OddfolkLightLabBinding(Button owner, OddfolkLightLabOptions options)
        {
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
            if (owner.ClassListContains(OwnerClass))
                throw new InvalidOperationException("A button can have only one live Oddfolk Light Lab binding.");
            _styles = Resources.Load<StyleSheet>("OddfolkUI/OddfolkLightLab");
            if (_styles == null)
                throw new InvalidOperationException("Keep OddfolkLightLab.uss under Resources/OddfolkUI.");
            _options = options.Normalized();
            _spill = new SpillElement(this);
            _spill.styleSheets.Add(_styles);
            _addedOwnerStyles = !owner.styleSheets.Contains(_styles);
            if (_addedOwnerStyles) owner.styleSheets.Add(_styles);
            owner.AddToClassList(OwnerClass);
            owner.RegisterCallback<PointerEnterEvent>(OnEnter);
            owner.RegisterCallback<PointerLeaveEvent>(OnLeave);
            owner.RegisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
            owner.RegisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
            owner.RegisterCallback<PointerCancelEvent>(OnCancel);
            owner.RegisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
            owner.RegisterCallback<FocusInEvent>(OnFocusIn);
            owner.RegisterCallback<FocusOutEvent>(OnFocusOut);
            owner.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            owner.RegisterCallback<KeyUpEvent>(OnKeyUp, TrickleDown.TrickleDown);
            owner.RegisterCallback<GeometryChangedEvent>(OnGeometry);
            owner.RegisterCallback<CustomStyleResolvedEvent>(OnOwnerStyle);
            owner.RegisterCallback<AttachToPanelEvent>(OnAttach);
            owner.RegisterCallback<DetachFromPanelEvent>(OnDetach);
            _styleTokens = new OddfolkStyleTokens(_spill, Refresh);
            if (owner.panel != null) Attach();
        }

        public void Apply(OddfolkLightLabOptions options)
        {
            ThrowIfDisposed();
            var next = options.Normalized();
            if (_options.color == next.color && _options.intensity == next.intensity &&
                _options.radius == next.radius && _options.isOn == next.isOn && _options.charge == next.charge &&
                _options.anchor.x == next.anchor.x && _options.anchor.y == next.anchor.y &&
                _options.useCustomColor == next.useCustomColor &&
                _options.customColor.r == next.customColor.r && _options.customColor.g == next.customColor.g &&
                _options.customColor.b == next.customColor.b && _options.customColor.a == next.customColor.a) return;
            _options = next;
            Refresh();
        }

        /// <summary>High contrast removes spill. Reduced motion is static because the whole native lab is static.</summary>
        public void ApplyAppearance(bool highContrast, bool reducedMotion)
        {
            ThrowIfDisposed();
            if (_highContrast == highContrast && _reducedMotion == reducedMotion) return;
            _highContrast = highContrast;
            _reducedMotion = reducedMotion;
            Refresh();
        }

        /// <summary>Call after application-owned visibility/transform changes that do not raise layout or custom-style events.</summary>
        public void Refresh()
        {
            ThrowIfDisposed();
            _decorationOpacity = Mathf.Clamp01(OddfolkStyleTokens.ReadFloat(_spill, "--of-decoration-opacity", 1f));
            if (!_owner.enabledInHierarchy || !IsVisible(_owner)) ResetInteraction();
            _spill.MarkDirtyRepaint();
        }

        private void OnAttach(AttachToPanelEvent evt) => Attach();
        private void Attach()
        {
            if (_disposed) return;
            var nextHost = _owner.parent;
            if (_host != nextHost)
            {
                if (_host != null) _host.UnregisterCallback<GeometryChangedEvent>(OnGeometry);
                _spill.RemoveFromHierarchy();
                _host = nextHost;
                if (_host != null)
                {
                    // Paint before every control/content child; never wrap or reparent the Button.
                    _host.Insert(0, _spill);
                    _host.RegisterCallback<GeometryChangedEvent>(OnGeometry);
                }
            }
            _attached = _host != null;
            ResetInteraction();
            _focused = _owner.panel?.focusController.focusedElement == _owner;
            Refresh();
        }

        private void OnDetach(DetachFromPanelEvent evt)
        {
            _attached = false;
            ResetInteraction();
            _spill.MarkDirtyRepaint();
        }

        private void ResetInteraction() { _hovered = _focused = _pointerPressed = _keyPressed = false; }
        private bool CanInteract => !_disposed && _attached && _owner.enabledInHierarchy;
        private void OnEnter(PointerEnterEvent evt) { _hovered = CanInteract; Refresh(); }
        private void OnLeave(PointerLeaveEvent evt) { _hovered = _pointerPressed = false; Refresh(); }
        private void OnDown(PointerDownEvent evt) { if (evt.button == 0) { _pointerPressed = CanInteract; Refresh(); } }
        private void OnUp(PointerUpEvent evt) { if (evt.button == 0) { _pointerPressed = false; Refresh(); } }
        private void OnCancel(PointerCancelEvent evt) { _pointerPressed = false; Refresh(); }
        private void OnCaptureOut(PointerCaptureOutEvent evt) { _pointerPressed = false; Refresh(); }
        private void OnFocusIn(FocusInEvent evt) { _focused = CanInteract; Refresh(); }
        private void OnFocusOut(FocusOutEvent evt) { _focused = _keyPressed = false; Refresh(); }
        private static bool IsActivationKey(KeyCode key) => key == KeyCode.Space || key == KeyCode.Return || key == KeyCode.KeypadEnter;
        private void OnKeyDown(KeyDownEvent evt) { if (IsActivationKey(evt.keyCode)) { _keyPressed = CanInteract; Refresh(); } }
        private void OnKeyUp(KeyUpEvent evt) { if (IsActivationKey(evt.keyCode)) { _keyPressed = false; Refresh(); } }
        private void OnGeometry(GeometryChangedEvent evt) => Refresh();
        private void OnOwnerStyle(CustomStyleResolvedEvent evt)
        {
            // :disabled changes this token, invalidating cached spill even without input events.
            if (evt.customStyle.TryGetValue(OwnerEnabledProperty, out var enabled) && enabled <= 0f) ResetInteraction();
            Refresh();
        }
        private static bool IsVisible(VisualElement element)
        {
            for (var node = element; node != null; node = node.parent)
                if (node.resolvedStyle.display == DisplayStyle.None || node.resolvedStyle.visibility == Visibility.Hidden ||
                    node.resolvedStyle.opacity <= 0f) return false;
            return element.panel != null;
        }

        private bool Suppressed
        {
            get
            {
                if (!CanInteract || !_options.isOn || _options.intensity <= 0f || _options.radius <= 0f ||
                    _options.charge <= 0f || (_options.useCustomColor && _options.customColor.a <= 0f) ||
                    _decorationOpacity <= 0f || _highContrast || !IsVisible(_owner)) return true;
                for (VisualElement node = _owner; node != null; node = node.parent)
                    if (node.ClassListContains("high-contrast")) return true;
                return false;
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(OddfolkLightLabBinding));
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _attached = false;
            ResetInteraction();
            _owner.UnregisterCallback<PointerEnterEvent>(OnEnter);
            _owner.UnregisterCallback<PointerLeaveEvent>(OnLeave);
            _owner.UnregisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
            _owner.UnregisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
            _owner.UnregisterCallback<PointerCancelEvent>(OnCancel);
            _owner.UnregisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
            _owner.UnregisterCallback<FocusInEvent>(OnFocusIn);
            _owner.UnregisterCallback<FocusOutEvent>(OnFocusOut);
            _owner.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _owner.UnregisterCallback<KeyUpEvent>(OnKeyUp, TrickleDown.TrickleDown);
            _owner.UnregisterCallback<GeometryChangedEvent>(OnGeometry);
            _owner.UnregisterCallback<CustomStyleResolvedEvent>(OnOwnerStyle);
            _owner.UnregisterCallback<AttachToPanelEvent>(OnAttach);
            _owner.UnregisterCallback<DetachFromPanelEvent>(OnDetach);
            if (_host != null) _host.UnregisterCallback<GeometryChangedEvent>(OnGeometry);
            _styleTokens.Dispose();
            _spill.Release();
            _spill.RemoveFromHierarchy();
            _owner.RemoveFromClassList(OwnerClass);
            if (_addedOwnerStyles) _owner.styleSheets.Remove(_styles);
            _host = null;
        }

        private sealed class SpillElement : VisualElement
        {
            private const int Layers = 8;
            private const float MaximumAlpha = 0.24f;
            private readonly OddfolkLightLabBinding _binding;

            public SpillElement(OddfolkLightLabBinding binding)
            {
                _binding = binding;
                name = "oddfolkLightLabSpill";
                pickingMode = PickingMode.Ignore;
                focusable = false;
                AddToClassList("of-light-lab-spill");
                generateVisualContent += Draw;
            }

            public void Release() => generateVisualContent -= Draw;

            private void Draw(MeshGenerationContext context)
            {
                // This callback reads state only. Painter2D geometry is retained until invalidated.
                if (_binding.Suppressed || contentRect.width < 1f || contentRect.height < 1f) return;
                var rect = this.WorldToLocal(_binding._owner.worldBound);
                if (rect.width < 1f || rect.height < 1f) return;
                var options = _binding._options;
                var radius = Mathf.Min(options.radius, 1.2f * Mathf.Max(rect.width, rect.height));
                var strength = (_binding._pointerPressed || _binding._keyPressed) ? 1f :
                    (_binding._hovered || _binding._focused) ? 0.75f : 0.25f;
                var preset = options.color == OddfolkLightLabColor.Cyan ? new Color32(121, 222, 226, 255) :
                    options.color == OddfolkLightLabColor.Violet ? new Color32(189, 155, 242, 255) :
                    new Color32(255, 197, 126, 255);
                var tint = options.useCustomColor ? options.customColor : (Color)preset;
                tint.a *= MaximumAlpha / Layers * options.intensity * options.charge * strength * _binding._decorationOpacity;
                if (tint.a <= 0f) return;
                // The normalized icon anchor shifts the emitter, never the control or its hit area.
                // The centered default is exactly zero offset, retaining the original lab geometry.
                var anchorOffset = new Vector2((options.anchor.x - 0.5f) * rect.width, (options.anchor.y - 0.5f) * rect.height);
                var emitter = new Rect(rect.position + anchorOffset, rect.size);
                var limit = Rect.MinMaxRect(Mathf.Max(contentRect.xMin, rect.xMin - radius),
                    Mathf.Max(contentRect.yMin, rect.yMin - radius),
                    Mathf.Min(contentRect.xMax, rect.xMax + radius),
                    Mathf.Min(contentRect.yMax, rect.yMax + radius));
                var painter = context.painter2D;
                // Eight constant-work solid fills. No gradients, arrays, closures or new reference objects per draw.
                for (var layer = Layers; layer >= 1; layer--)
                {
                    var spread = radius * layer / Layers;
                    var bounds = Rect.MinMaxRect(Mathf.Max(limit.xMin, emitter.xMin - spread),
                        Mathf.Max(limit.yMin, emitter.yMin - spread),
                        Mathf.Min(limit.xMax, emitter.xMax + spread),
                        Mathf.Min(limit.yMax, emitter.yMax + spread));
                    if (bounds.width <= 0f || bounds.height <= 0f) continue;
                    var corner = Mathf.Min(12f + spread, 0.5f * Mathf.Min(bounds.width, bounds.height));
                    painter.fillColor = tint;
                    painter.BeginPath();
                    painter.MoveTo(new Vector2(bounds.xMin + corner, bounds.yMin));
                    painter.LineTo(new Vector2(bounds.xMax - corner, bounds.yMin));
                    painter.ArcTo(new Vector2(bounds.xMax, bounds.yMin), new Vector2(bounds.xMax, bounds.yMin + corner), corner);
                    painter.LineTo(new Vector2(bounds.xMax, bounds.yMax - corner));
                    painter.ArcTo(new Vector2(bounds.xMax, bounds.yMax), new Vector2(bounds.xMax - corner, bounds.yMax), corner);
                    painter.LineTo(new Vector2(bounds.xMin + corner, bounds.yMax));
                    painter.ArcTo(new Vector2(bounds.xMin, bounds.yMax), new Vector2(bounds.xMin, bounds.yMax - corner), corner);
                    painter.LineTo(new Vector2(bounds.xMin, bounds.yMin + corner));
                    painter.ArcTo(new Vector2(bounds.xMin, bounds.yMin), new Vector2(bounds.xMin + corner, bounds.yMin), corner);
                    painter.ClosePath();
                    painter.Fill();
                }
            }
        }
    }
}

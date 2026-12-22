using UnityEngine;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace OddfolkUI
{
    /// <summary>Optional in-window pointer visuals. Does not modify picking, clicks, focus, lock state or OS cursor themes.</summary>
    [DefaultExecutionOrder(45)]
    [AddComponentMenu("Oddfolk UI/Oddfolk Cursor")]
    [RequireComponent(typeof(UIDocument))]
    [DisallowMultipleComponent]
    public sealed class OddfolkCursor : MonoBehaviour
    {
        public const string OverlayName = "odd-cursor-overlay";
        private const float Size = 32f, Hotspot = 3f;
        private static OddfolkCursor _nativeOwner;
        private readonly Texture2D[] _art = new Texture2D[8];
        private UIDocument _document;
        private OddfolkUIController _controller;
        private VisualElement _input, _scope;
        private Image _overlay;
        private Vector2 _lastPointer, _shownAt;
        private bool _hasMouse, _shown, _oldVisibility;
        private bool _renderForCapture;

        /// <summary>For isolated capture/replay. Draws only from received mouse events, without owning or hiding the native cursor.</summary>
        public bool RenderForCapture
        {
            get => _renderForCapture;
            set
            {
                if (_renderForCapture == value) return;
                ReleaseNative();
                _renderForCapture = value;
            }
        }

        private void OnEnable()
        {
            _document = GetComponent<UIDocument>();
            _controller = GetComponent<OddfolkUIController>();
            var names = new[] { "Lantern", "Mist", "Dusk", "HighContrast" };
            for (var i = 0; i < names.Length; i++)
            {
                _art[i * 2] = Resources.Load<Texture2D>("OddfolkUI/Cursors/" + names[i] + "Arrow");
                _art[i * 2 + 1] = Resources.Load<Texture2D>("OddfolkUI/Cursors/" + names[i] + "Pointer");
            }
            if (_controller != null)
            {
                _controller.ViewReady += Bind;
                _controller.ViewUnavailable += Unbind;
                if (_controller.IsReady) Bind();
            }
            else Bind();
        }

        private void Bind()
        {
            Unbind();
            _input = _document.rootVisualElement;
            if (_input == null) return;
            _scope = _input.Q("oddRoot") ?? _input;
            _overlay = new Image
            {
                name = OverlayName,
                pickingMode = PickingMode.Ignore,
                focusable = false,
                scaleMode = ScaleMode.ScaleToFit
            };
            _overlay.style.position = Position.Absolute;
            _overlay.style.left = 0;
            _overlay.style.top = 0;
            _overlay.style.width = Size;
            _overlay.style.height = Size;
            _overlay.style.display = DisplayStyle.None;
            _input.Add(_overlay);
            _input.RegisterCallback<PointerOverEvent>(OnOver, TrickleDown.TrickleDown);
            _input.RegisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
            _input.RegisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
            _input.RegisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
            _input.RegisterCallback<PointerLeaveEvent>(OnLeave, TrickleDown.TrickleDown);
            _input.RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }

        private void OnOver(PointerOverEvent evt) => Track(evt);
        private void OnMove(PointerMoveEvent evt) => Track(evt);
        private void OnDown(PointerDownEvent evt)
        {
            if (evt.pointerId != PointerId.mousePointerId) ClearPointer();
            else Track(evt);
        }
        private void OnUp(PointerUpEvent evt) => Track(evt);
        private void OnLeave(PointerLeaveEvent evt)
        {
            if (evt.pointerId == PointerId.mousePointerId && (evt.target == _input || evt.target == _scope))
                ClearPointer();
        }
        private void OnDetach(DetachFromPanelEvent evt) { if (evt.target == _input) ClearPointer(); }
        private void OnApplicationFocus(bool focused) { if (!focused && !RenderForCapture) ClearPointer(); }
        private void OnApplicationPause(bool paused) { if (paused && !RenderForCapture) ClearPointer(); }

        private void Track(IPointerEvent evt)
        {
            if (evt.pointerId != PointerId.mousePointerId) return;
            _lastPointer = evt.position;
            _hasMouse = true;
        }

        private void LateUpdate()
        {
            if (_input == null || _overlay == null || !_hasMouse || _input.panel == null ||
                (!RenderForCapture && (!Application.isFocused || Cursor.lockState != CursorLockMode.None)))
            {
                HideOverlay();
                return;
            }

            // Re-evaluate after UI changes even when the mouse hasn't moved, e.g. Apply disables
            // itself, Settings previews another palette, or a confirmation displaces the old target.
            var hit = _input.panel.Pick(_lastPointer);
            if (hit == null || (hit != _scope && !_scope.Contains(hit))) { HideOverlay(); return; }
            var interactive = IsInteractive(hit);
            // During actual gameplay, only interactive HUD elements own the pointer.
            if (_controller != null && _controller.CanUseHud && !interactive) { HideOverlay(); return; }
            var appearance = _controller != null ? _controller.PreviewSettings : OddfolkSettings.Defaults;
            var skin = appearance.highContrast ? 3 : (int)appearance.skin;
            var texture = _art[skin * 2 + (interactive ? 1 : 0)];
            if (!texture && skin != 3) texture = _art[interactive ? 1 : 0];
            if (!texture) { HideOverlay(); return; } // A missing texture never leaves the pointer invisible.
            if (!RenderForCapture && !ClaimNative()) { HideOverlay(); return; }
            if (_overlay.image != texture) _overlay.image = texture;
            if (!_shown || _shownAt != _lastPointer)
            {
                var position = _input.WorldToLocal(_lastPointer);
                // Move just this decoration; no UI layout or hit-test geometry changes.
                _overlay.transform.position = new Vector3(position.x - Hotspot, position.y - Hotspot);
                _shownAt = _lastPointer;
            }
            if (!_shown)
            {
                _overlay.style.display = DisplayStyle.Flex;
                _shown = true;
            }
        }

        private bool IsInteractive(VisualElement hit)
        {
            for (var node = hit; node != null; node = node.parent)
            {
                if (!node.enabledInHierarchy) return false;
                if (node is Button || node is Toggle || node is RadioButton || node is Slider ||
                    node is SliderInt || node is DropdownField || node is Scroller) return true;
                if (node == _scope) break;
            }
            return false;
        }

        private bool ClaimNative()
        {
            if (_nativeOwner == this) return true;
            // Respect cursor ownership from another UI scope or a host that has already hidden it.
            if (_nativeOwner != null || !Cursor.visible) return false;
            _oldVisibility = Cursor.visible;
            _nativeOwner = this;
            Cursor.visible = false;
            return true;
        }

        private void ReleaseNative()
        {
            if (_nativeOwner != this) return;
            _nativeOwner = null;
            Cursor.visible = _oldVisibility;
        }

        private void HideOverlay()
        {
            if (_shown && _overlay != null) _overlay.style.display = DisplayStyle.None;
            _shown = false;
            ReleaseNative();
        }

        private void ClearPointer()
        {
            _hasMouse = false;
            HideOverlay();
        }

        private void Unbind()
        {
            ClearPointer();
            if (_input != null)
            {
                _input.UnregisterCallback<PointerOverEvent>(OnOver, TrickleDown.TrickleDown);
                _input.UnregisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
                _input.UnregisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
                _input.UnregisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
                _input.UnregisterCallback<PointerLeaveEvent>(OnLeave, TrickleDown.TrickleDown);
                _input.UnregisterCallback<DetachFromPanelEvent>(OnDetach);
            }
            _overlay?.RemoveFromHierarchy();
            _overlay = null;
            _input = _scope = null;
        }

        private void OnDisable()
        {
            if (_controller != null)
            {
                _controller.ViewReady -= Bind;
                _controller.ViewUnavailable -= Unbind;
            }
            Unbind();
        }
    }
}

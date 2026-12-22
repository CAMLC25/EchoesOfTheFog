using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI.Samples
{
    /// <summary>Retains full wrapped text in a capped native ScrollView; mirrors the shared long-notice contract.</summary>
    internal sealed class OddfolkSampleReader : IDisposable
    {
        private readonly ScrollView _scroll;
        private readonly Label _body;
        private readonly VisualElement _fallback;
        private IVisualElementScheduledItem _measure;
        private bool _disposed;
        public OddfolkSampleReader(ScrollView scroll, Label body, VisualElement fallback)
        {
            _scroll = scroll; _body = body; _fallback = fallback;
            _body.RegisterCallback<GeometryChangedEvent>(OnGeometry);
            _scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(OnGeometry);
            _scroll.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _scroll.RegisterCallback<NavigationMoveEvent>(OnMove, TrickleDown.TrickleDown);
        }
        public void Refresh() { if (_disposed) return; _measure?.Pause(); _measure = _scroll.schedule.Execute(Measure); }
        private void OnGeometry(GeometryChangedEvent evt) => Measure();
        private void Measure()
        {
            if (_disposed || _scroll.panel == null || _scroll.resolvedStyle.display == DisplayStyle.None) return;
            var width = _body.contentRect.width; if (width <= 0 || float.IsNaN(width)) return;
            var size = _body.MeasureTextSize(_body.text, width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined);
            var height = Mathf.Ceil(size.y);
            if (!Mathf.Approximately(_body.style.minHeight.value.value, height)) _body.style.minHeight = height;
            var overflow = height > _scroll.contentViewport.contentRect.height + 1f;
            var focused = _scroll.panel.focusController.focusedElement == _scroll;
            _scroll.focusable = overflow; _scroll.tabIndex = overflow ? 0 : -1;
            if (!overflow && focused && _fallback != null && _fallback.enabledInHierarchy) _fallback.Focus();
        }
        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.target != _scroll || !_scroll.focusable) return;
            var page = Mathf.Max(24, _scroll.contentViewport.contentRect.height - 24); var value = _scroll.verticalScroller.value;
            switch (evt.keyCode)
            {
                case KeyCode.PageDown: value += page; break;
                case KeyCode.PageUp: value -= page; break;
                case KeyCode.Home: value = _scroll.verticalScroller.lowValue; break;
                case KeyCode.End: value = _scroll.verticalScroller.highValue; break;
                default: return;
            }
            _scroll.verticalScroller.value = value; evt.StopPropagation(); _scroll.panel?.focusController?.IgnoreEvent(evt);
        }
        private void OnMove(NavigationMoveEvent evt)
        {
            if (evt.target != _scroll || !_scroll.focusable) return;
            var direction = evt.direction == NavigationMoveEvent.Direction.Up ? -1 : evt.direction == NavigationMoveEvent.Direction.Down ? 1 : 0;
            if (direction == 0) return;
            var bar = _scroll.verticalScroller; var next = Mathf.Clamp(bar.value + direction * 24, bar.lowValue, bar.highValue);
            if (Mathf.Approximately(next, bar.value)) return;
            bar.value = next; evt.StopPropagation(); _scroll.panel?.focusController?.IgnoreEvent(evt);
        }
        public void Dispose()
        {
            if (_disposed) return; _disposed = true; _measure?.Pause();
            _body.UnregisterCallback<GeometryChangedEvent>(OnGeometry); _scroll.contentViewport.UnregisterCallback<GeometryChangedEvent>(OnGeometry);
            _scroll.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown); _scroll.UnregisterCallback<NavigationMoveEvent>(OnMove, TrickleDown.TrickleDown);
        }
    }
}

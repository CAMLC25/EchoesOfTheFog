using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    /// <summary>Optional audio on one owned UI subtree. No action is invoked or input consumed here.</summary>
    public sealed class OddfolkUISoundScope : IDisposable
    {
        private sealed class Binding
        {
            public Action click;
            public EventCallback<DetachFromPanelEvent> detach;
        }
        private static readonly Dictionary<VisualElement, OddfolkUISoundScope> Owners = new Dictionary<VisualElement, OddfolkUISoundScope>();
        private readonly VisualElement _root;
        private readonly Action<OddfolkUISoundCue> _play;
        private readonly Dictionary<Button, Binding> _buttons = new Dictionary<Button, Binding>();
        private readonly Dictionary<VisualElement, HashSet<int>> _captureReceivers = new Dictionary<VisualElement, HashSet<int>>();
        private VisualElement _hovered, _inputControl;
        private int _inputFrame = -1;
        private float _keyboardUntil = -1f;
        private bool _disposed;

        public OddfolkUISoundScope(VisualElement root, Action<OddfolkUISoundCue> play)
        {
            _root = root ?? throw new ArgumentNullException(nameof(root));
            _play = play ?? throw new ArgumentNullException(nameof(play));
            foreach (var owned in Owners.Keys)
                if (owned == root || owned.Contains(root) || root.Contains(owned))
                    throw new InvalidOperationException("Use one sound scope per UI subtree. Nested/duplicate scopes would play twice.");
            Owners.Add(root, this);
            _root.RegisterCallback<PointerOverEvent>(OnPointerOver, TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerLeaveEvent>(OnPointerLeave);
            _root.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerCaptureEvent>(OnPointerCapture, TrickleDown.TrickleDown);
            _root.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut, TrickleDown.TrickleDown);
            _root.RegisterCallback<DetachFromPanelEvent>(OnRootDetach);
            _root.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _root.RegisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
            _root.RegisterCallback<NavigationSubmitEvent>(OnNavigationSubmit, TrickleDown.TrickleDown);
            _root.RegisterCallback<FocusInEvent>(OnFocusIn, TrickleDown.TrickleDown);
            _root.RegisterCallback<ChangeEvent<bool>>(OnBoolean, TrickleDown.TrickleDown);
            _root.RegisterCallback<ChangeEvent<float>>(OnFloat, TrickleDown.TrickleDown);
            _root.RegisterCallback<ChangeEvent<int>>(OnInteger, TrickleDown.TrickleDown);
            RefreshControls();
        }

        public void RefreshControls()
        {
            if (_disposed) return;
            if (_root is Button button) BindButton(button);
            _root.Query<Button>().ForEach(BindButton);
        }

        /// <summary>Feedback for host commands that deliberately bypass native Button activation. Never call for native Submit too.</summary>
        public static void PlayCommand(VisualElement target, OddfolkUISoundCue cue = OddfolkUISoundCue.Click)
        {
            if (target == null) return;
            foreach (var owner in Owners.Values)
                if (!owner._disposed && (target == owner._root || owner._root.Contains(target)) && owner.CanInteract(target))
                {
                    owner._play(target is Button button && cue == OddfolkUISoundCue.Click ? ButtonCue(button) : cue);
                    return;
                }
        }

        private void BindButton(Button button)
        {
            if (_buttons.ContainsKey(button)) return;
            var binding = new Binding();
            // Native clicked means activation was accepted. Business callbacks may already have
            // hidden/disabled this button, so do not re-test its post-action visibility here.
            binding.click = () => { if (!_disposed && !IsSilent(button)) _play(ButtonCue(button)); };
            binding.detach = evt => { if (evt.target == button) UnbindButton(button); };
            _buttons.Add(button, binding);
            button.clicked += binding.click;
            button.RegisterCallback(binding.detach);
        }
        private void UnbindButton(Button button)
        {
            if (!_buttons.TryGetValue(button, out var binding)) return;
            button.clicked -= binding.click;
            button.UnregisterCallback(binding.detach);
            _buttons.Remove(button);
        }
        private static OddfolkUISoundCue ButtonCue(Button button)
        {
            if (button.ClassListContains("odd-sound-confirm")) return OddfolkUISoundCue.Confirm;
            if (button.ClassListContains("odd-sound-back")) return OddfolkUISoundCue.Back;
            switch (button.name)
            {
                case "applyButton": case "modalConfirmButton": case "startButton": return OddfolkUISoundCue.Confirm;
                case "cancelSettingsButton": case "closeSettingsButton": case "modalCancelButton":
                case "resumeButton": case "noticeDismissButton": return OddfolkUISoundCue.Back;
                default: return OddfolkUISoundCue.Click;
            }
        }
        private bool IsSilent(VisualElement element)
        {
            if (element.name == "musicSampleButton" || element.name == "effectsSampleButton" || element.name == "interfaceSampleButton") return true;
            for (var current = element; current != null; current = current.parent)
            {
                if (current.ClassListContains("odd-sound-silent")) return true;
                if (current == _root) break;
            }
            return false;
        }
        private VisualElement Control(IEventHandler target)
        {
            for (var element = target as VisualElement; element != null; element = element.parent)
            {
                if (element is Button || element is Toggle || element is Slider || element is SliderInt || element is RadioButtonGroup)
                    return element;
                if (element == _root) break;
            }
            return null;
        }
        private bool CanInteract(VisualElement element)
        {
            if (element == null || element.panel == null || !element.enabledInHierarchy || IsSilent(element)) return false;
            for (var current = element; current != null; current = current.parent)
            {
                if (current.resolvedStyle.display == DisplayStyle.None || current.resolvedStyle.visibility == Visibility.Hidden) return false;
                if (current == _root) return true;
            }
            return false;
        }
        private void Prepare(VisualElement control)
        {
            if (control is Button button) BindButton(button);
        }
        private void OnPointerOver(PointerOverEvent evt)
        {
            var control = Control(evt.target);
            Prepare(control);
            if (control == _hovered) return;
            _hovered = control;
            if (evt.pointerType == UnityEngine.UIElements.PointerType.mouse && evt.pressedButtons == 0 && CanInteract(control)) _play(OddfolkUISoundCue.Hover);
        }
        private void OnPointerLeave(PointerLeaveEvent evt) { if (evt.target == _root) _hovered = null; }
        private void MarkInput(IEventHandler target)
        {
            _inputControl = Control(target);
            Prepare(_inputControl);
            _inputFrame = CanInteract(_inputControl) ? Time.frameCount : -1;
        }
        private void OnPointerDown(PointerDownEvent evt)
        {
            _inputFrame = -1;
            if (evt.button == 0) MarkInput(evt.target);
        }
        private void OnPointerMove(PointerMoveEvent evt) { if ((evt.pressedButtons & 1) != 0) MarkInput(evt.target); }
        private void OnPointerUp(PointerUpEvent evt)
        {
            _inputFrame = -1;
            if (evt.button == 0) MarkInput(evt.target);
        }
        private void OnPointerCapture(PointerCaptureEvent evt)
        {
            if (_disposed || !(evt.target is VisualElement receiver) || receiver == _root || Control(receiver) == null) return;
            if (!_captureReceivers.TryGetValue(receiver, out var pointers))
            {
                pointers = new HashSet<int>();
                _captureReceivers.Add(receiver, pointers);
                // Captured pointer events bypass ancestor callbacks. Observe the native receiver
                // (including a slider's drag container) before it accepts a value change.
                receiver.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
                receiver.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
                receiver.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
                receiver.RegisterCallback<DetachFromPanelEvent>(OnCapturedReceiverDetach);
            }
            pointers.Add(evt.pointerId);
        }
        private void OnPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            if (!(evt.target is VisualElement receiver) || !_captureReceivers.TryGetValue(receiver, out var pointers)) return;
            pointers.Remove(evt.pointerId);
            if (pointers.Count == 0) UnbindCaptureReceiver(receiver);
        }
        private void OnCapturedReceiverDetach(DetachFromPanelEvent evt)
        {
            if (evt.target is VisualElement receiver) UnbindCaptureReceiver(receiver);
        }
        private void OnRootDetach(DetachFromPanelEvent evt)
        {
            if (evt.target != _root) return;
            ClearCaptureReceivers();
            _inputControl = _hovered = null;
            _inputFrame = -1;
        }
        private void UnbindCaptureReceiver(VisualElement receiver)
        {
            if (!_captureReceivers.Remove(receiver)) return;
            receiver.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            receiver.UnregisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            receiver.UnregisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            receiver.UnregisterCallback<DetachFromPanelEvent>(OnCapturedReceiverDetach);
        }
        private void ClearCaptureReceivers()
        {
            foreach (var receiver in new List<VisualElement>(_captureReceivers.Keys)) UnbindCaptureReceiver(receiver);
        }
        private void OnKeyDown(KeyDownEvent evt)
        {
            _inputFrame = -1;
            if (evt.altKey || evt.ctrlKey || evt.commandKey) return;
            switch (evt.keyCode)
            {
                case KeyCode.Tab: _keyboardUntil = Time.unscaledTime + 0.25f; break;
                case KeyCode.LeftArrow: case KeyCode.RightArrow: case KeyCode.UpArrow: case KeyCode.DownArrow:
                case KeyCode.Home: case KeyCode.End: case KeyCode.PageUp: case KeyCode.PageDown:
                case KeyCode.Space: case KeyCode.Return: case KeyCode.KeypadEnter:
                    _keyboardUntil = Time.unscaledTime + 0.25f;
                    MarkInput(evt.target);
                    break;
            }
        }
        private void OnNavigationMove(NavigationMoveEvent evt) { _keyboardUntil = Time.unscaledTime + 0.25f; MarkInput(evt.target); }
        private void OnNavigationSubmit(NavigationSubmitEvent evt) { MarkInput(evt.target); }
        private void OnFocusIn(FocusInEvent evt)
        {
            var control = Control(evt.target);
            Prepare(control);
            if (Time.unscaledTime <= _keyboardUntil && CanInteract(control)) _play(OddfolkUISoundCue.Hover);
        }
        private bool IsUserChange(VisualElement target) => _inputFrame == Time.frameCount && target == _inputControl && CanInteract(target);
        private void OnBoolean(ChangeEvent<bool> evt)
        {
            if (evt.target is Toggle toggle && evt.previousValue != evt.newValue && IsUserChange(toggle))
                _play(evt.newValue ? OddfolkUISoundCue.ToggleOn : OddfolkUISoundCue.ToggleOff);
        }
        private void OnFloat(ChangeEvent<float> evt)
        {
            if (evt.target is Slider slider && !Mathf.Approximately(evt.previousValue, evt.newValue) && IsUserChange(slider))
                _play(OddfolkUISoundCue.Adjust);
        }
        private void OnInteger(ChangeEvent<int> evt)
        {
            if (evt.previousValue == evt.newValue || !(evt.target is VisualElement target) || !IsUserChange(target)) return;
            if (target is SliderInt) _play(OddfolkUISoundCue.Adjust);
            else if (target is RadioButtonGroup) _play(OddfolkUISoundCue.Click);
        }
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _root.UnregisterCallback<PointerOverEvent>(OnPointerOver, TrickleDown.TrickleDown);
            _root.UnregisterCallback<PointerLeaveEvent>(OnPointerLeave);
            _root.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            _root.UnregisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            _root.UnregisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            _root.UnregisterCallback<PointerCaptureEvent>(OnPointerCapture, TrickleDown.TrickleDown);
            _root.UnregisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut, TrickleDown.TrickleDown);
            _root.UnregisterCallback<DetachFromPanelEvent>(OnRootDetach);
            _root.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _root.UnregisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
            _root.UnregisterCallback<NavigationSubmitEvent>(OnNavigationSubmit, TrickleDown.TrickleDown);
            _root.UnregisterCallback<FocusInEvent>(OnFocusIn, TrickleDown.TrickleDown);
            _root.UnregisterCallback<ChangeEvent<bool>>(OnBoolean, TrickleDown.TrickleDown);
            _root.UnregisterCallback<ChangeEvent<float>>(OnFloat, TrickleDown.TrickleDown);
            _root.UnregisterCallback<ChangeEvent<int>>(OnInteger, TrickleDown.TrickleDown);
            ClearCaptureReceivers();
            foreach (var button in new List<Button>(_buttons.Keys)) UnbindButton(button);
            Owners.Remove(_root);
            _hovered = _inputControl = null;
        }
    }
}

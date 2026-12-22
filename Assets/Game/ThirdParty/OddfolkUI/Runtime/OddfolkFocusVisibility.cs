using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    /// <summary>Shares navigation-ring visibility across the native panel without changing its focus or input.</summary>
    internal sealed class OddfolkFocusVisibility : IDisposable
    {
        internal const string NavigationClass = "odd-keyboard-navigation";
        private static readonly Dictionary<IPanel, PanelInput> Panels = new Dictionary<IPanel, PanelInput>();
        private readonly VisualElement _root;
        private readonly Action _repaint;
        private PanelInput _input;

        internal bool IsVisible => _input != null && _input.Visible;

        internal static void NavigationInput(VisualElement root)
        {
            if (root.panel != null && Panels.TryGetValue(root.panel, out var input)) input.ShowNavigation();
        }

        internal OddfolkFocusVisibility(VisualElement root, Action repaint)
        {
            _root = root;
            _repaint = repaint;
            root.RegisterCallback<AttachToPanelEvent>(Attached);
            root.RegisterCallback<DetachFromPanelEvent>(Detached);
            Bind(root.panel);
        }

        private void Attached(AttachToPanelEvent evt) { if (evt.target == _root) Bind(evt.destinationPanel); }
        private void Detached(DetachFromPanelEvent evt) { if (evt.target == _root) Unbind(); }
        private void Bind(IPanel panel)
        {
            if (panel == null || (_input != null && _input.Panel == panel)) return;
            Unbind();
            if (!Panels.TryGetValue(panel, out _input))
            {
                _input = new PanelInput(panel);
                Panels.Add(panel, _input);
            }
            _input.Add(_repaint);
        }
        private void Unbind()
        {
            if (_input == null) return;
            if (_input.Remove(_repaint))
            {
                Panels.Remove(_input.Panel);
                _input.Dispose();
            }
            _input = null;
        }
        public void Dispose()
        {
            _root.UnregisterCallback<AttachToPanelEvent>(Attached);
            _root.UnregisterCallback<DetachFromPanelEvent>(Detached);
            Unbind();
        }

        private sealed class PanelInput : IDisposable
        {
            internal readonly IPanel Panel;
            private readonly VisualElement _host;
            private event Action Changed;
            private int _users;
            internal bool Visible => _host.ClassListContains(NavigationClass);
            internal PanelInput(IPanel panel)
            {
                Panel = panel;
                _host = panel.visualTree;
                // The class retains the last input mode across a component rebuild on this panel.
                // One shared observer also sees native popups, which live outside their owner's root.
                _host.RegisterCallback<PointerDownEvent>(PointerDown, TrickleDown.TrickleDown);
                _host.RegisterCallback<KeyDownEvent>(KeyDown, TrickleDown.TrickleDown);
                _host.RegisterCallback<NavigationMoveEvent>(Move, TrickleDown.TrickleDown);
                _host.RegisterCallback<NavigationSubmitEvent>(Submit, TrickleDown.TrickleDown);
                _host.RegisterCallback<NavigationCancelEvent>(Cancel, TrickleDown.TrickleDown);
            }
            internal void Add(Action repaint) { Changed += repaint; _users++; }
            internal bool Remove(Action repaint) { Changed -= repaint; return --_users == 0; }
            internal void ShowNavigation() => Set(true);
            private void Set(bool visible)
            {
                if (Visible == visible) return;
                _host.EnableInClassList(NavigationClass, visible);
                Changed?.Invoke();
            }
            private void PointerDown(PointerDownEvent evt) => Set(false);
            private void KeyDown(KeyDownEvent evt) => Set(true);
            private void Move(NavigationMoveEvent evt) => Set(true);
            private void Submit(NavigationSubmitEvent evt) => Set(true);
            private void Cancel(NavigationCancelEvent evt) => Set(true);
            public void Dispose()
            {
                _host.UnregisterCallback<PointerDownEvent>(PointerDown, TrickleDown.TrickleDown);
                _host.UnregisterCallback<KeyDownEvent>(KeyDown, TrickleDown.TrickleDown);
                _host.UnregisterCallback<NavigationMoveEvent>(Move, TrickleDown.TrickleDown);
                _host.UnregisterCallback<NavigationSubmitEvent>(Submit, TrickleDown.TrickleDown);
                _host.UnregisterCallback<NavigationCancelEvent>(Cancel, TrickleDown.TrickleDown);
            }
        }
    }
}

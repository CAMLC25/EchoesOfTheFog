using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    /// <summary>Reads typed tokens from their nearest declaring scope and observes those scopes.</summary>
    internal sealed class OddfolkStyleTokens : IDisposable
    {
        private readonly VisualElement _element;
        private readonly Action _invalidate;
        private readonly List<VisualElement> _scopes = new List<VisualElement>();
        private bool _disposed;

        public OddfolkStyleTokens(VisualElement element, Action invalidate)
        {
            _element = element;
            _invalidate = invalidate;
            element.RegisterCallback<AttachToPanelEvent>(OnAttach);
            element.RegisterCallback<DetachFromPanelEvent>(OnDetach);
            if (element.panel != null) Bind();
        }

        public static Color ReadColor(VisualElement element, string name, Color fallback)
        {
            var property = new CustomStyleProperty<Color>(name);
            // customStyle exposes declarations on this element, unlike inherited USS var() resolution.
            foreach (var scope in OwningScopes(element))
                if (scope.customStyle.TryGetValue(property, out var value)) return value;
            return fallback;
        }

        public static float ReadFloat(VisualElement element, string name, float fallback)
        {
            var property = new CustomStyleProperty<float>(name);
            foreach (var scope in OwningScopes(element))
                if (scope.customStyle.TryGetValue(property, out var value))
                    return float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;
            return fallback;
        }

        public static Texture2D ReadTexture(VisualElement element, string name)
        {
            var property = new CustomStyleProperty<Texture2D>(name);
            foreach (var scope in OwningScopes(element))
                if (scope.customStyle.TryGetValue(property, out var value)) return value;
            return null;
        }

        /// <summary>Reads a USS pixel dimension (or unitless zero), without treating percentages as pixels.</summary>
        public static float ReadPixels(VisualElement element, string name, float fallback)
        {
            // ICustomStyle has no Length overload. Its string overload exports Dimension
            // values with their unit and invariant decimal separator; float access rejects px.
            var property = new CustomStyleProperty<string>(name);
            foreach (var scope in OwningScopes(element))
            {
                if (!scope.customStyle.TryGetValue(property, out var raw)) continue;
                if (string.IsNullOrWhiteSpace(raw)) return fallback;
                var text = raw.Trim();
                var pixels = text.EndsWith("px", StringComparison.OrdinalIgnoreCase);
                if (pixels) text = text.Substring(0, text.Length - 2);
                if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) &&
                    !float.IsNaN(value) && !float.IsInfinity(value) && (pixels || value == 0f))
                    return value;
                return fallback; // An unsupported nearest declaration must not read through to a parent.
            }
            return fallback;
        }

        /// <summary>Tests structural ownership without entering a nested independent kit root.
        /// A local non-root owner (for example a toolbar) still owns its own subtree.</summary>
        internal static bool Owns(VisualElement root, VisualElement element)
        {
            if (root == null) return false;
            for (var current = element; current != null; current = current.parent)
            {
                if (current == root) return true;
                if (current.ClassListContains("odd-root")) return false;
            }
            return false;
        }

        // A nested kit root owns its theme. Never fall through to a parent profile's
        // optional painter flags or subscribe to its token changes.
        private static IEnumerable<VisualElement> OwningScopes(VisualElement element)
        {
            for (var scope = element; scope != null; scope = scope.parent)
            {
                yield return scope;
                if (scope.ClassListContains("odd-root")) yield break;
            }
        }

        private void OnAttach(AttachToPanelEvent evt)
        {
            Bind();
            _invalidate();
        }

        private void OnDetach(DetachFromPanelEvent evt) => Unbind();
        private void OnStyleResolved(CustomStyleResolvedEvent evt) => _invalidate();

        private void Bind()
        {
            Unbind();
            // Unity sends CustomStyleResolvedEvent directly to each declaring element; it does not bubble.
            foreach (var scope in OwningScopes(_element))
            {
                scope.RegisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);
                _scopes.Add(scope);
            }
        }

        private void Unbind()
        {
            foreach (var scope in _scopes) scope.UnregisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);
            _scopes.Clear();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _element.UnregisterCallback<AttachToPanelEvent>(OnAttach);
            _element.UnregisterCallback<DetachFromPanelEvent>(OnDetach);
            Unbind();
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    /// <summary>Copies a matching region of an axis-aligned ScaleAndCrop texture behind a card.</summary>
    /// <remarks>Blur and tint are authored in USS. Call Refresh after changing the source image or visibility.</remarks>
    public sealed class OddfolkGlassBackdrop : IDisposable
    {
        private const string TargetClass = "has-glass-backdrop";
        private const string UnavailableClass = "glass-unavailable";
        private readonly Image _source;
        private readonly VisualElement _target, _clip;
        private readonly SampledImage _image;
        private readonly HashSet<VisualElement> _ancestors = new HashSet<VisualElement>();
        private IVisualElementScheduledItem _pendingRefresh;
        private bool _disposed;

        public OddfolkGlassBackdrop(Image source, VisualElement target)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _target = target ?? throw new ArgumentNullException(nameof(target));
            if (source == target) throw new ArgumentException("A glass target must differ from its source.", nameof(target));

            _clip = new VisualElement { pickingMode = PickingMode.Ignore, focusable = false };
            _clip.AddToClassList("glass-backdrop");
            _clip.AddToClassList(UnavailableClass);
            _image = new SampledImage { pickingMode = PickingMode.Ignore, focusable = false };
            _image.AddToClassList("glass-backdrop-image");
            var tint = new VisualElement { pickingMode = PickingMode.Ignore, focusable = false };
            tint.AddToClassList("glass-backdrop-tint");
            _clip.Add(_image);
            _clip.Add(tint);
            _target.Insert(0, _clip);

            _source.RegisterCallback<GeometryChangedEvent>(OnGeometry);
            _target.RegisterCallback<GeometryChangedEvent>(OnGeometry);
            _image.RegisterCallback<GeometryChangedEvent>(OnGeometry);
            _source.RegisterCallback<AttachToPanelEvent>(OnAttach);
            _target.RegisterCallback<AttachToPanelEvent>(OnAttach);
            _source.RegisterCallback<DetachFromPanelEvent>(OnDetach);
            _target.RegisterCallback<DetachFromPanelEvent>(OnDetach);
            _source.RegisterCallback<CustomStyleResolvedEvent>(OnStyle);
            _target.RegisterCallback<CustomStyleResolvedEvent>(OnStyle);
            Refresh();
        }

        public void Refresh()
        {
            if (_disposed) return;
            UnwatchAncestors();
            WatchAncestors(_source.parent);
            WatchAncestors(_target.parent);
            UpdateImage();
            QueueRefresh();
        }

        private void WatchAncestors(VisualElement ancestor)
        {
            for (; ancestor != null; ancestor = ancestor.parent)
                if (ancestor != _source && ancestor != _target && _ancestors.Add(ancestor))
                    ancestor.RegisterCallback<GeometryChangedEvent>(OnGeometry);
        }

        private void UnwatchAncestors()
        {
            foreach (var ancestor in _ancestors) ancestor.UnregisterCallback<GeometryChangedEvent>(OnGeometry);
            _ancestors.Clear();
        }

        private void OnAttach(AttachToPanelEvent evt) => Refresh();
        private void OnGeometry(GeometryChangedEvent evt) { UpdateImage(); QueueRefresh(); }
        private void OnStyle(CustomStyleResolvedEvent evt) { UpdateImage(); QueueRefresh(); }
        private void OnDetach(DetachFromPanelEvent evt)
        {
            _pendingRefresh?.Pause();
            _pendingRefresh = null;
            UnwatchAncestors();
            Hide();
        }

        private void QueueRefresh()
        {
            if (_disposed || _target.panel == null || _pendingRefresh != null) return;
            _pendingRefresh = _target.schedule.Execute(() =>
            {
                _pendingRefresh = null;
                UpdateImage();
            });
        }

        private void UpdateImage()
        {
            if (_disposed) return;
            var texture = _source.image;
            if (texture == null || _source.scaleMode != ScaleMode.ScaleAndCrop ||
                _source.panel == null || _source.panel != _target.panel ||
                !IsShown(_source) || !IsShown(_target) || !ValidRect(_source.contentRect) ||
                !ValidRect(_image.contentRect) || texture.width <= 0 || texture.height <= 0)
            {
                Hide();
                return;
            }

            var sourceRect = _source.contentRect;
            var sample = _image.ChangeCoordinatesTo(_source, _image.contentRect);
            var sourceUV = _source.uv;
            if (!ValidRect(sample) || !Finite(sourceUV.x) || !Finite(sourceUV.y) ||
                !Finite(sourceUV.width) || !Finite(sourceUV.height) ||
                Mathf.Abs(sourceUV.width) < 0.00001f || Mathf.Abs(sourceUV.height) < 0.00001f)
            {
                Hide();
                return;
            }

            // Cover the source content rectangle, then map the small card region into that crop.
            var scale = Mathf.Max(sourceRect.width / (texture.width * Mathf.Abs(sourceUV.width)),
                sourceRect.height / (texture.height * Mathf.Abs(sourceUV.height)));
            var visibleWidth = sourceRect.width / (texture.width * scale) * Mathf.Sign(sourceUV.width);
            var visibleHeight = sourceRect.height / (texture.height * scale) * Mathf.Sign(sourceUV.height);
            var left = sourceUV.center.x - visibleWidth * 0.5f;
            var bottom = sourceUV.center.y - visibleHeight * 0.5f;
            // UI coordinates run downwards; Image.uv is relative to the texture's bottom-left.
            var uv = new Rect(left + (sample.x - sourceRect.x) / sourceRect.width * visibleWidth,
                bottom + (1f - (sample.yMax - sourceRect.y) / sourceRect.height) * visibleHeight,
                sample.width / sourceRect.width * visibleWidth,
                sample.height / sourceRect.height * visibleHeight);
            if (!Finite(uv.x) || !Finite(uv.y) || !Finite(uv.width) || !Finite(uv.height))
            {
                Hide();
                return;
            }

            _image.image = texture;
            _image.uv = uv;
            var tint = _source.tintColor;
            tint.a *= _source.resolvedStyle.opacity;
            _image.tintColor = tint;
            _image.MarkDirtyRepaint();
            _clip.SendToBack();
            _clip.RemoveFromClassList(UnavailableClass);
            _target.AddToClassList(TargetClass);
        }

        private static bool IsShown(VisualElement element)
        {
            for (; element != null; element = element.parent)
                if (element.resolvedStyle.display == DisplayStyle.None ||
                    element.resolvedStyle.visibility == Visibility.Hidden) return false;
            return true;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool ValidRect(Rect rect) => Finite(rect.x) && Finite(rect.y) &&
            Finite(rect.width) && Finite(rect.height) && rect.width > 0f && rect.height > 0f;

        private void Hide()
        {
            _clip.AddToClassList(UnavailableClass);
            _image.image = null;
            _target.RemoveFromClassList(TargetClass);
        }

        private sealed class SampledImage : VisualElement
        {
            public Texture image;
            public Rect uv;
            public Color tintColor = Color.white;
            private readonly Vertex[] _vertices = new Vertex[4];
            private static readonly ushort[] Indices = { 0, 1, 2, 2, 3, 0 };

            public SampledImage() => generateVisualContent += Draw;

            private void Draw(MeshGenerationContext context)
            {
                if (image == null || !ValidRect(contentRect)) return;
                // This is a cropped copy of an existing scene, not an intrinsically
                // sized Image. Resolve its quad on the current panel pixel grid at
                // paint time, including same-aspect resolution/scale transitions.
                var scale = scaledPixelsPerPoint;
                var rect = contentRect;
                var left = Mathf.Round(rect.xMin * scale) / scale;
                var top = Mathf.Round(rect.yMin * scale) / scale;
                var right = Mathf.Round(rect.xMax * scale) / scale;
                var bottom = Mathf.Round(rect.yMax * scale) / scale;
                _vertices[0] = new Vertex { position = new Vector3(left, top, Vertex.nearZ), tint = tintColor, uv = new Vector2(uv.xMin, uv.yMax) };
                _vertices[1] = new Vertex { position = new Vector3(right, top, Vertex.nearZ), tint = tintColor, uv = new Vector2(uv.xMax, uv.yMax) };
                _vertices[2] = new Vertex { position = new Vector3(right, bottom, Vertex.nearZ), tint = tintColor, uv = new Vector2(uv.xMax, uv.yMin) };
                _vertices[3] = new Vertex { position = new Vector3(left, bottom, Vertex.nearZ), tint = tintColor, uv = new Vector2(uv.xMin, uv.yMin) };
                var mesh = context.Allocate(4, 6, image);
                mesh.SetAllVertices(_vertices);
                mesh.SetAllIndices(Indices);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _pendingRefresh?.Pause();
            _pendingRefresh = null;
            UnwatchAncestors();
            _source.UnregisterCallback<GeometryChangedEvent>(OnGeometry);
            _target.UnregisterCallback<GeometryChangedEvent>(OnGeometry);
            _image.UnregisterCallback<GeometryChangedEvent>(OnGeometry);
            _source.UnregisterCallback<AttachToPanelEvent>(OnAttach);
            _target.UnregisterCallback<AttachToPanelEvent>(OnAttach);
            _source.UnregisterCallback<DetachFromPanelEvent>(OnDetach);
            _target.UnregisterCallback<DetachFromPanelEvent>(OnDetach);
            _source.UnregisterCallback<CustomStyleResolvedEvent>(OnStyle);
            _target.UnregisterCallback<CustomStyleResolvedEvent>(OnStyle);
            Hide();
            _clip.RemoveFromHierarchy();
        }
    }
}

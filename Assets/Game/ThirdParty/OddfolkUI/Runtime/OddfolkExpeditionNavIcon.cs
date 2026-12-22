using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    /// <summary>Original outlined navigation glyphs. No font glyphs, texture imports or input ownership.</summary>
    internal sealed class OddfolkExpeditionNavIcon : VisualElement, IDisposable
    {
        private readonly OddfolkExpeditionPanel _panel;
        private readonly bool _selectionMark;

        public OddfolkExpeditionNavIcon(OddfolkExpeditionPanel panel, bool selectionMark = false)
        {
            _panel = panel;
            _selectionMark = selectionMark;
            pickingMode = PickingMode.Ignore;
            focusable = false;
            AddToClassList(selectionMark ? "expedition-hud-selected-mark" : "expedition-hud-icon");
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(ResolveInk);
        }

        private void ResolveInk(CustomStyleResolvedEvent evt)
        {
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            if (contentRect.width < 1f || contentRect.height < 1f) return;
            var extent = _selectionMark ? 12f : 32f;
            var scale = Mathf.Min(contentRect.width, contentRect.height) / extent;
            var origin = contentRect.center - Vector2.one * extent * scale * 0.5f;
            var p = context.painter2D;
            p.strokeColor = resolvedStyle.color;
            p.lineWidth = 1.6f * scale;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            Vector2 Point(float x, float y) => origin + new Vector2(x, y) * scale;
            void M(float x, float y) => p.MoveTo(Point(x, y));
            void L(float x, float y) => p.LineTo(Point(x, y));
            void C(float x1, float y1, float x2, float y2, float x, float y) => p.BezierCurveTo(Point(x1, y1), Point(x2, y2), Point(x, y));
            void A(float x0, float y0, float x, float y, float radius)
            {
                // SVG circular arc with large-arc=0 and sweep=1, transformed without approximation.
                var start = new Vector2(x0, y0);
                var end = new Vector2(x, y);
                var delta = end - start;
                var offset = Mathf.Sqrt(Mathf.Max(0f, radius * radius / delta.sqrMagnitude - 0.25f));
                var center = (start + end) * 0.5f + new Vector2(-delta.y, delta.x) * offset;
                var first = Mathf.Atan2(start.y - center.y, start.x - center.x) * Mathf.Rad2Deg;
                var last = Mathf.Atan2(end.y - center.y, end.x - center.x) * Mathf.Rad2Deg;
                if (last < first) last += 360f;
                p.Arc(Point(center.x, center.y), radius * scale, Angle.Degrees(first), Angle.Degrees(last), ArcDirection.Clockwise);
            }

            p.BeginPath();
            if (_selectionMark)
            {
                M(2, 6); L(5, 9); L(10, 3);
            }
            else if (_panel == OddfolkExpeditionPanel.Inventory)
            {
                // Assets/Icons/HUD/inventory.svg, expanded into absolute path commands.
                M(11, 5); L(21, 5); L(19, 12); C(23, 15, 26, 18, 26, 22);
                C(26, 27, 22, 29, 16, 29); C(10, 29, 6, 27, 6, 22);
                C(6, 18, 9, 15, 13, 12); p.ClosePath();
                M(11, 12); L(21, 12); M(16, 12); L(16, 20); M(16, 17); L(20, 20);
            }
            else if (_panel == OddfolkExpeditionPanel.Map)
            {
                // Assets/Icons/HUD/map.svg: three folds and a small route stroke.
                M(4, 8); L(12, 4); L(20, 8); L(28, 4); L(28, 25);
                L(20, 29); L(12, 25); L(4, 29); p.ClosePath();
                M(12, 4); L(12, 25); M(20, 8); L(20, 29);
                M(15, 17); L(17, 15); L(20, 18); L(24, 13);
            }
            else
            {
                // Assets/Icons/HUD/dialogue.svg: the same circular arcs and speech tail.
                M(9, 5); L(23, 5); A(23, 5, 28, 10, 5); L(28, 20);
                A(28, 20, 23, 25, 5); L(13, 25); L(6, 30); L(7, 23);
                A(7, 23, 4, 18, 5); L(4, 10); A(4, 10, 9, 5, 5); p.ClosePath();
                M(10, 13); L(22, 13); M(10, 18); L(18, 18);
            }
            p.Stroke();
        }

        public void Dispose()
        {
            generateVisualContent -= Draw;
            UnregisterCallback<CustomStyleResolvedEvent>(ResolveInk);
        }
    }
}

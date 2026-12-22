using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    /// <summary>
    /// Optional window decoration. Samples only the interior of the original panel artwork;
    /// the replaceable frame never contains or changes content, hit areas, focus or layout.
    /// </summary>
    internal static class OddfolkWindowFramePainter
    {
        private const int CornerSteps = 6;
        private const int PerimeterCount = 4 * (CornerSteps + 1);
        // The bundled panels share this safe interior, excluding their baked golden rim.
        private static readonly Rect PanelInterior = new Rect(.10f, .13f, .80f, .74f);

        internal static OddfolkWindowFrameStyle ReadStyle(VisualElement element)
        {
            var value = Mathf.RoundToInt(OddfolkStyleTokens.ReadFloat(element, "--of-window-frame-style", 0));
            return value >= 0 && value <= 4 ? (OddfolkWindowFrameStyle)value : OddfolkWindowFrameStyle.Original;
        }

        internal static void Draw(MeshGenerationContext context, VisualElement element, Rect rect, OddfolkWindowFrameStyle style)
        {
            if (rect.width <= 0 || rect.height <= 0) return;
            var custom = style == OddfolkWindowFrameStyle.CustomTexture;
            var sx = custom ? OddfolkStyleTokens.ReadFloat(element, "--of-window-frame-slice-x", .14f) : .14f;
            var sy = custom ? OddfolkStyleTokens.ReadFloat(element, "--of-window-frame-slice-y", .14f) : .14f;
            var corner = custom ? OddfolkStyleTokens.ReadFloat(element, "--of-window-frame-corner", 24) : 24;
            sx = Mathf.Clamp(sx, .01f, .49f); sy = Mathf.Clamp(sy, .01f, .49f);
            corner = Mathf.Clamp(corner, 4, 64);
            // PainterFrame's visible inner edge is about 69/1254 of the source, not at
            // its transparent canvas boundary. Keep the body inside that edge at every size.
            var insetX = custom ? OddfolkStyleTokens.ReadFloat(element, "--of-window-body-inset-x", .055f) : .055f;
            var insetY = custom ? OddfolkStyleTokens.ReadFloat(element, "--of-window-body-inset-y", .055f) : .055f;
            var dx = Mathf.Min(corner, rect.width * .25f) * Mathf.Clamp(insetX / sx, 0, 1);
            var dy = Mathf.Min(corner, rect.height * .25f) * Mathf.Clamp(insetY / sy, 0, 1);
            var body = new Rect(rect.x + dx, rect.y + dy, rect.width - dx * 2, rect.height - dy * 2);
            var radius = custom ? OddfolkStyleTokens.ReadFloat(element, "--of-window-body-radius", 10) : 10;
            radius = Mathf.Clamp(radius, 0, Mathf.Min(body.width, body.height) * .5f);
            var artwork = OddfolkStyleTokens.ReadFloat(element, "--of-light-panel-art", 0) > .5f
                ? OddfolkPaintedAssets.MistPanel : OddfolkPaintedAssets.Panel;
            if (OddfolkStyleTokens.ReadFloat(element, "--of-dusk-panel-art", 0) > .5f)
                artwork = OddfolkPaintedAssets.DuskPanel;
            if (artwork != null && OddfolkStyleTokens.ReadFloat(element, "--of-panel-art-enabled", 1) > .5f)
                DrawBody(context, artwork, body, rect, radius, OddfolkStyleTokens.ReadColor(element, "--of-panel-art-tint", Color.white));
            else
            {
                var painter = context.painter2D;
                Outline(painter, body, radius);
                painter.fillColor = OddfolkStyleTokens.ReadColor(element, "--of-panel-face", new Color(.15f, .12f, .19f, .96f));
                painter.Fill();
            }
            var color = OddfolkStyleTokens.ReadColor(element, "--of-window-frame-color", Color.clear);
            if (color.a <= 0 || style == OddfolkWindowFrameStyle.None) return;
            if (style == OddfolkWindowFrameStyle.DoubleLine)
            {
                Stroke(context.painter2D, Inset(body, .625f), radius, color, 1.25f);
                color.a *= .45f;
                Stroke(context.painter2D, Inset(body, 3), Mathf.Max(0, radius - 3), color, .75f);
                return;
            }
            var texture = custom ? OddfolkStyleTokens.ReadTexture(element, "--of-window-frame-texture") : OddfolkPaintedAssets.Frame;
            // Missing optional art remains readable, with a plain edge rather than a broken image.
            if (texture == null) { Stroke(context.painter2D, Inset(body, .5f), radius, color, 1); return; }
            DrawFrame(context, texture, rect, color, corner, sx, sy);
        }

        private static void DrawBody(MeshGenerationContext context, Texture2D texture, Rect rect, Rect materialRect, float radius, Color tint)
        {
            // A convex fan clips the sampled material to rounded corners without allocating
            // textures, modifying source pixels, enabling Read/Write or adding a second UI mask.
            var mesh = context.Allocate(PerimeterCount + 1, PerimeterCount * 3, texture);
            mesh.SetNextVertex(BodyVertex(rect.center, materialRect, tint));
            for (var corner = 0; corner < 4; corner++)
            {
                var center = new Vector2(corner == 0 || corner == 3 ? rect.xMax - radius : rect.xMin + radius,
                    corner < 2 ? rect.yMax - radius : rect.yMin + radius);
                for (var step = 0; step <= CornerSteps; step++)
                {
                    var angle = (corner * 90f + step * 90f / CornerSteps) * Mathf.Deg2Rad;
                    var point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    mesh.SetNextVertex(BodyVertex(point, materialRect, tint));
                }
            }
            for (var i = 0; i < PerimeterCount; i++)
            {
                mesh.SetNextIndex(0);
                mesh.SetNextIndex((ushort)(i + 1));
                mesh.SetNextIndex((ushort)((i + 1) % PerimeterCount + 1));
            }
        }

        private static Vertex BodyVertex(Vector2 point, Rect rect, Color tint) => new Vertex {
            position = new Vector3(point.x, point.y, Vertex.nearZ), tint = tint,
            uv = new Vector2(PanelInterior.x + (point.x - rect.x) / rect.width * PanelInterior.width,
                PanelInterior.yMax - (point.y - rect.y) / rect.height * PanelInterior.height)
        };

        private static void DrawFrame(MeshGenerationContext context, Texture2D texture, Rect rect, Color tint, float corner, float sliceX, float sliceY)
        {
            var sx = Mathf.Min(corner, rect.width * .25f);
            var sy = Mathf.Min(corner, rect.height * .25f);
            // Omit the center cell: an imported frame cannot cover the panel's reading surface.
            var mesh = context.Allocate(32, 48, texture);
            var cell = 0;
            for (var row = 0; row < 3; row++)
            for (var col = 0; col < 3; col++)
            {
                if (row == 1 && col == 1) continue;
                var x0 = col == 0 ? rect.x : col == 1 ? rect.x + sx : rect.xMax - sx;
                var x1 = col == 0 ? rect.x + sx : col == 1 ? rect.xMax - sx : rect.xMax;
                var y0 = row == 0 ? rect.y : row == 1 ? rect.y + sy : rect.yMax - sy;
                var y1 = row == 0 ? rect.y + sy : row == 1 ? rect.yMax - sy : rect.yMax;
                var u0 = col == 0 ? 0 : col == 1 ? sliceX : 1 - sliceX;
                var u1 = col == 0 ? sliceX : col == 1 ? 1 - sliceX : 1;
                var v0 = row == 0 ? 1 : row == 1 ? 1 - sliceY : sliceY;
                var v1 = row == 0 ? 1 - sliceY : row == 1 ? sliceY : 0;
                mesh.SetNextVertex(MakeVertex(x0, y0, u0, v0, tint));
                mesh.SetNextVertex(MakeVertex(x1, y0, u1, v0, tint));
                mesh.SetNextVertex(MakeVertex(x1, y1, u1, v1, tint));
                mesh.SetNextVertex(MakeVertex(x0, y1, u0, v1, tint));
                var n = cell++ * 4;
                mesh.SetNextIndex((ushort)n); mesh.SetNextIndex((ushort)(n + 1)); mesh.SetNextIndex((ushort)(n + 2));
                mesh.SetNextIndex((ushort)(n + 2)); mesh.SetNextIndex((ushort)(n + 3)); mesh.SetNextIndex((ushort)n);
            }
        }

        private static Vertex MakeVertex(float x, float y, float u, float v, Color tint) => new Vertex {
            position = new Vector3(x, y, UnityEngine.UIElements.Vertex.nearZ), uv = new Vector2(u, v), tint = tint
        };
        private static Rect Inset(Rect rect, float value) => new Rect(rect.x + value, rect.y + value,
            Mathf.Max(0, rect.width - value * 2), Mathf.Max(0, rect.height - value * 2));
        private static void Stroke(Painter2D painter, Rect rect, float radius, Color color, float width)
        {
            if (rect.width <= 0 || rect.height <= 0) return;
            Outline(painter, rect, radius);
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.Stroke();
        }
        private static void Outline(Painter2D painter, Rect rect, float radius)
        {
            radius = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) * .5f);
            painter.BeginPath();
            painter.MoveTo(new Vector2(rect.x + radius, rect.y));
            painter.LineTo(new Vector2(rect.xMax - radius, rect.y));
            painter.ArcTo(new Vector2(rect.xMax, rect.y), new Vector2(rect.xMax, rect.y + radius), radius);
            painter.LineTo(new Vector2(rect.xMax, rect.yMax - radius));
            painter.ArcTo(new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMax - radius, rect.yMax), radius);
            painter.LineTo(new Vector2(rect.x + radius, rect.yMax));
            painter.ArcTo(new Vector2(rect.x, rect.yMax), new Vector2(rect.x, rect.yMax - radius), radius);
            painter.LineTo(new Vector2(rect.x, rect.y + radius));
            painter.ArcTo(new Vector2(rect.x, rect.y), new Vector2(rect.x + radius, rect.y), radius);
            painter.ClosePath();
        }
    }
}

using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    internal static class OddfolkDividerPainter
    {
        internal static void Draw(MeshGenerationContext context, VisualElement element, Rect rect)
        {
            var style = (OddfolkDividerStyle)Mathf.RoundToInt(OddfolkStyleTokens.ReadFloat(element, "--of-divider-style", 0));
            if (style == OddfolkDividerStyle.Original || style == OddfolkDividerStyle.None) return;
            var color = OddfolkStyleTokens.ReadColor(element, "--of-divider-color", Color.white);
            if (color.a <= 0 || rect.width < 1 || rect.height < 1) return;
            if (style == OddfolkDividerStyle.CustomTexture)
            {
                var texture = OddfolkStyleTokens.ReadTexture(element, "--of-divider-texture");
                if (texture != null) { Quad(context, texture, rect, color); return; }
                // A missing optional dependency still leaves a restrained separator.
            }
            var center = rect.center;
            var halfGap = Mathf.Min(12, rect.width * .1f);
            var lineHeight = style == OddfolkDividerStyle.Brush ? 2f : 1f;
            var left = new Rect(rect.x, center.y - lineHeight * .5f, rect.width * .5f - halfGap, lineHeight);
            var right = new Rect(center.x + halfGap, left.y, left.width, lineHeight);
            if (style == OddfolkDividerStyle.Brush && OddfolkPaintedAssets.NeutralBrush != null)
            {
                Quad(context, OddfolkPaintedAssets.NeutralBrush, left, color);
                Quad(context, OddfolkPaintedAssets.NeutralBrush, right, color);
            }
            else
            {
                var painter = context.painter2D;
                painter.strokeColor = color; painter.lineWidth = 1; painter.lineCap = LineCap.Round;
                painter.BeginPath(); painter.MoveTo(new Vector2(left.x, center.y)); painter.LineTo(new Vector2(left.xMax, center.y));
                painter.MoveTo(new Vector2(right.x, center.y)); painter.LineTo(new Vector2(right.xMax, center.y)); painter.Stroke();
            }
            var p = context.painter2D;
            var height = Mathf.Min(4.5f, rect.height * .4f);
            p.BeginPath();
            p.MoveTo(center + Vector2.up * height);
            p.LineTo(center + Vector2.right * 2.5f);
            p.LineTo(center + Vector2.down * height);
            p.LineTo(center + Vector2.left * 2.5f);
            p.ClosePath(); p.fillColor = color; p.Fill();
        }

        private static void Quad(MeshGenerationContext context, Texture2D texture, Rect rect, Color color)
        {
            var mesh = context.Allocate(4, 6, texture);
            mesh.SetNextVertex(Vertex(rect.x, rect.y, 0, 1, color));
            mesh.SetNextVertex(Vertex(rect.xMax, rect.y, 1, 1, color));
            mesh.SetNextVertex(Vertex(rect.xMax, rect.yMax, 1, 0, color));
            mesh.SetNextVertex(Vertex(rect.x, rect.yMax, 0, 0, color));
            mesh.SetNextIndex(0); mesh.SetNextIndex(1); mesh.SetNextIndex(2);
            mesh.SetNextIndex(2); mesh.SetNextIndex(3); mesh.SetNextIndex(0);
        }
        private static Vertex Vertex(float x, float y, float u, float v, Color color) => new Vertex {
            position = new Vector3(x, y, UnityEngine.UIElements.Vertex.nearZ), uv = new Vector2(u, v), tint = color
        };
    }
}

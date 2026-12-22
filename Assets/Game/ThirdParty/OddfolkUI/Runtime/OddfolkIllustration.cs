using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    /// <summary>Original cut-paper lantern, translated to native paths from the kit's editable SVG.</summary>
    public sealed class OddfolkIllustration : VisualElement
    {
        private Color _accent = new Color32(215, 92, 55, 255);
        private Color _accentShadow = new Color32(170, 65, 43, 255);
        private readonly OddfolkStyleTokens _styleTokens;
        private readonly IVisualElementScheduledItem _animation;
        private bool _reducedMotion, _decorativeVisible = true, _animationRunning, _stopped;
        private float _decorationOpacity = 1f;
        private float _phase, _scale, _offsetX, _offsetY;
        public bool ReducedMotion
        {
            get => _reducedMotion;
            set
            {
                if (_reducedMotion == value) return;
                _reducedMotion = value;
                RefreshVisibility();
            }
        }
        /// <summary>The owner sets this when changing screens/visibility; no polling while hidden.</summary>
        public bool DecorativeVisible
        {
            get => _decorativeVisible;
            set
            {
                if (_decorativeVisible == value) return;
                _decorativeVisible = value;
                RefreshVisibility();
            }
        }
        public OddfolkIllustration()
        {
            pickingMode = PickingMode.Ignore;
            focusable = false;
            generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
            _animation = schedule.Execute(Animate).Every(80);
            _animation.Pause();
            _styleTokens = new OddfolkStyleTokens(this, OnCustomStyleResolved);
        }
        private void Animate()
        {
            // Covers a host hiding itself without notifying us; stop after that invalidation,
            // then require an attach/layout/style event or explicit RefreshVisibility to resume.
            if (!CanAnimate()) { RefreshVisibility(); return; }
            _phase = Mathf.Sin(Time.unscaledTime * 1.3f);
            MarkDirtyRepaint();
        }
        private bool CanAnimate()
        {
            if (_stopped || _reducedMotion || !_decorativeVisible || _decorationOpacity <= 0f || panel == null ||
                contentRect.width < 1f || contentRect.height < 1f) return false;
            for (var node = (VisualElement)this; node != null; node = node.parent)
                if (node.resolvedStyle.display == DisplayStyle.None || node.resolvedStyle.visibility == Visibility.Hidden ||
                    node.resolvedStyle.opacity <= 0f || node.ClassListContains("high-contrast")) return false;
            return true;
        }
        public void RefreshVisibility()
        {
            ResolveColors();
            var animate = CanAnimate();
            if (animate != _animationRunning)
            {
                _animationRunning = animate;
                if (animate) _animation.Resume(); else _animation.Pause();
            }
            if (!animate) _phase = 0f;
            MarkDirtyRepaint();
        }
        private void OnAttach(AttachToPanelEvent evt) => RefreshVisibility();
        private void OnDetach(DetachFromPanelEvent evt)
        {
            _animation.Pause();
            _animationRunning = false;
            _phase = 0f;
        }
        private void OnGeometryChanged(GeometryChangedEvent evt) => RefreshVisibility();
        private void OnCustomStyleResolved() => RefreshVisibility();
        private void ResolveColors()
        {
            _accent = OddfolkStyleTokens.ReadColor(this, "--of-accent", new Color32(215, 92, 55, 255));
            _accentShadow = OddfolkStyleTokens.ReadColor(this, "--of-accent-shadow", new Color32(170, 65, 43, 255));
            _decorationOpacity = Mathf.Clamp01(OddfolkStyleTokens.ReadFloat(this, "--of-decoration-opacity", 1f));
        }
        public void StopAnimation()
        {
            if (_stopped) return;
            _stopped = true;
            RefreshVisibility();
        }
        private Vector2 V(float x, float y) => new Vector2(_offsetX + x * _scale, _offsetY + y * _scale);
        private static Color WithAlpha(Color color, float alpha) { color.a = alpha; return color; }
        private void Draw(MeshGenerationContext context)
        {
            ResolveColors();
            if (!_decorativeVisible || _decorationOpacity <= 0f || contentRect.width < 1 || contentRect.height < 1) return;
            // Crop only unused left sky; preserve the moon, lantern, moths and foreground plants.
            _scale = Mathf.Min(contentRect.width / 740f, contentRect.height / 780f);
            _offsetX = (contentRect.width - 740f * _scale) * 0.5f - 160f * _scale;
            _offsetY = (contentRect.height - 780f * _scale) * 0.5f;
            var p = context.painter2D;
            p.lineJoin = LineJoin.Miter;
            // Cut-paper shape 1.
            p.fillColor = new Color32(214, 221, 168, 255);
            p.BeginPath();
            p.MoveTo(V(523f, 100f));
            p.BezierCurveTo(V(691f, 74f), V(789f, 187f), V(777f, 334f));
            p.BezierCurveTo(V(766f, 492f), V(660f, 570f), V(523f, 550f));
            p.BezierCurveTo(V(371f, 528f), V(308f, 437f), V(325f, 298f));
            p.BezierCurveTo(V(337f, 187f), V(405f, 119f), V(523f, 100f));
            p.ClosePath();
            p.Fill();
            // Fixed grain stays within the moon; no SVG importer or texture is needed.
            for (var i = 0; i < 84; i++)
            {
                var x = 370 + (i * 67 % 360);
                var y = 150 + (i * 43 % 350);
                var dx = (x - 550f) / 185f;
                var dy = (y - 325f) / 195f;
                if (dx * dx + dy * dy < 0.9f) Dot(p, new Color32(25, 28, 36, 35), x, y, 0.9f);
            }
            // Cut-paper shape 2.
            p.fillColor = new Color32(48, 54, 58, 255);
            p.BeginPath();
            p.MoveTo(V(178f, 568f));
            p.LineTo(V(305f, 376f));
            p.LineTo(V(410f, 526f));
            p.LineTo(V(488f, 424f));
            p.LineTo(V(617f, 585f));
            p.LineTo(V(730f, 439f));
            p.LineTo(V(859f, 605f));
            p.LineTo(V(859f, 780f));
            p.LineTo(V(126f, 780f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 3.
            p.fillColor = new Color32(69, 72, 63, 255);
            p.BeginPath();
            p.MoveTo(V(265f, 460f));
            p.LineTo(V(305f, 376f));
            p.LineTo(V(358f, 452f));
            p.LineTo(V(308f, 430f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 4.
            p.fillColor = new Color32(26, 30, 36, 255);
            p.BeginPath();
            p.MoveTo(V(0f, 656f));
            p.BezierCurveTo(V(166f, 614f), V(223f, 637f), V(364f, 619f));
            p.BezierCurveTo(V(553f, 596f), V(666f, 617f), V(900f, 573f));
            p.LineTo(V(900f, 780f));
            p.LineTo(V(0f, 780f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 5.
            p.fillColor = new Color32(61, 64, 59, 255);
            p.BeginPath();
            p.MoveTo(V(333f, 646f));
            p.BezierCurveTo(V(423f, 617f), V(508f, 630f), V(612f, 620f));
            p.BezierCurveTo(V(532f, 653f), V(430f, 671f), V(379f, 709f));
            p.LineTo(V(344f, 762f));
            p.LineTo(V(177f, 762f));
            p.BezierCurveTo(V(213f, 707f), V(274f, 669f), V(333f, 646f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 6.
            p.strokeColor = new Color32(115, 113, 90, 76);
            p.lineWidth = 2f * _scale;
            p.BeginPath();
            p.MoveTo(V(348f, 661f));
            p.LineTo(V(383f, 650f));
            p.MoveTo(V(288f, 703f));
            p.LineTo(V(324f, 693f));
            p.MoveTo(V(439f, 646f));
            p.LineTo(V(476f, 641f));
            p.MoveTo(V(253f, 740f));
            p.LineTo(V(290f, 732f));
            p.Stroke();
            // Cut-paper shape 7.
            p.fillColor = new Color32(220, 171, 98, 26);
            p.BeginPath();
            p.MoveTo(V(537f, 474f));
            p.LineTo(V(591f, 474f));
            p.LineTo(V(663f, 650f));
            p.LineTo(V(471f, 659f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 8.
            p.fillColor = new Color32(244, 221, 160, 31);
            p.BeginPath();
            p.MoveTo(V(548f, 493f));
            p.LineTo(V(581f, 490f));
            p.LineTo(V(609f, 640f));
            p.LineTo(V(513f, 645f));
            p.ClosePath();
            p.Fill();
            if (_decorationOpacity > 0)
            {
                // Static translucent layers suggest lamplight without a blur shader.
                Dot(p, WithAlpha(new Color32(244, 221, 160, 255), 0.016f * _decorationOpacity), 563, 436, 125);
                Dot(p, WithAlpha(new Color32(244, 221, 160, 255), 0.022f * _decorationOpacity), 563, 436, 95);
                Dot(p, WithAlpha(new Color32(248, 222, 155, 255), 0.028f * _decorationOpacity), 563, 436, 74);
                Dot(p, WithAlpha(new Color32(248, 222, 155, 255), (18f / 255f) * _decorationOpacity), 563, 436, 66 + _phase * 3);
            }
            // Cut-paper shape 9.
            p.strokeColor = new Color32(23, 29, 36, 255);
            p.lineWidth = 10f * _scale;
            p.BeginPath();
            p.MoveTo(V(539f, 304f));
            p.LineTo(V(536f, 289f));
            p.BezierCurveTo(V(533f, 266f), V(546f, 251f), V(562f, 253f));
            p.BezierCurveTo(V(580f, 254f), V(592f, 273f), V(590f, 291f));
            p.LineTo(V(587f, 303f));
            p.Stroke();
            // Cut-paper shape 10.
            p.strokeColor = new Color32(110, 112, 89, 255);
            p.lineWidth = 3f * _scale;
            p.BeginPath();
            p.MoveTo(V(543f, 287f));
            p.BezierCurveTo(V(542f, 273f), V(549f, 264f), V(558f, 264f));
            p.Stroke();
            // Cut-paper shape 11.
            p.fillColor = new Color32(210, 112, 67, 255);
            p.strokeColor = new Color32(23, 29, 36, 255);
            p.lineWidth = 4f * _scale;
            p.BeginPath();
            p.MoveTo(V(548f, 299f));
            p.LineTo(V(582f, 295f));
            p.LineTo(V(586f, 310f));
            p.LineTo(V(544f, 312f));
            p.ClosePath();
            p.Fill();
            p.Stroke();
            // Cut-paper shape 12.
            p.fillColor = _accent;
            p.strokeColor = new Color32(23, 29, 36, 255);
            p.lineWidth = 5f * _scale;
            p.BeginPath();
            p.MoveTo(V(533f, 309f));
            p.LineTo(V(589f, 305f));
            p.LineTo(V(614f, 334f));
            p.LineTo(V(510f, 342f));
            p.ClosePath();
            p.Fill();
            p.Stroke();
            // Cut-paper shape 13.
            p.fillColor = new Color32(240, 155, 89, 255);
            p.BeginPath();
            p.MoveTo(V(535f, 316f));
            p.LineTo(V(585f, 311f));
            p.LineTo(V(596f, 324f));
            p.LineTo(V(523f, 331f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 14.
            p.fillColor = _accentShadow;
            p.strokeColor = new Color32(23, 29, 36, 255);
            p.lineWidth = 5f * _scale;
            p.BeginPath();
            p.MoveTo(V(513f, 337f));
            p.LineTo(V(615f, 331f));
            p.LineTo(V(629f, 352f));
            p.LineTo(V(497f, 361f));
            p.ClosePath();
            p.Fill();
            p.Stroke();
            // Cut-paper shape 15.
            p.fillColor = new Color32(23, 29, 36, 255);
            p.BeginPath();
            p.MoveTo(V(534f, 337f));
            p.LineTo(V(542f, 337f));
            p.LineTo(V(540f, 347f));
            p.LineTo(V(532f, 348f));
            p.ClosePath();
            p.MoveTo(V(554f, 335f));
            p.LineTo(V(562f, 335f));
            p.LineTo(V(561f, 345f));
            p.LineTo(V(553f, 346f));
            p.ClosePath();
            p.MoveTo(V(575f, 334f));
            p.LineTo(V(583f, 333f));
            p.LineTo(V(584f, 343f));
            p.LineTo(V(576f, 344f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 16.
            p.fillColor = new Color32(37, 43, 48, 255);
            p.strokeColor = new Color32(23, 29, 36, 255);
            p.lineWidth = 4f * _scale;
            p.BeginPath();
            p.MoveTo(V(497f, 357f));
            p.LineTo(V(629f, 348f));
            p.LineTo(V(635f, 361f));
            p.LineTo(V(507f, 371f));
            p.ClosePath();
            p.Fill();
            p.Stroke();
            // Cut-paper shape 17.
            p.strokeColor = new Color32(240, 155, 89, 255);
            p.lineWidth = 3f * _scale;
            p.BeginPath();
            p.MoveTo(V(506f, 359f));
            p.LineTo(V(623f, 352f));
            p.Stroke();
            // Cut-paper shape 18.
            p.fillColor = new Color32(234, 162, 94, 255);
            p.strokeColor = new Color32(23, 29, 36, 255);
            p.lineWidth = 4f * _scale;
            p.BeginPath();
            p.MoveTo(V(520f, 369f));
            p.LineTo(V(608f, 362f));
            p.LineTo(V(607f, 505f));
            p.LineTo(V(518f, 507f));
            p.ClosePath();
            p.Fill();
            p.Stroke();
            // Cut-paper shape 19.
            p.fillColor = new Color32(248, 222, 155, 255);
            p.BeginPath();
            p.MoveTo(V(534f, 378f));
            p.LineTo(V(590f, 374f));
            p.LineTo(V(598f, 488f));
            p.LineTo(V(533f, 494f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 20.
            p.fillColor = new Color32(215, 131, 72, 255);
            p.BeginPath();
            p.MoveTo(V(520f, 369f));
            p.LineTo(V(534f, 378f));
            p.LineTo(V(533f, 494f));
            p.LineTo(V(518f, 507f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 21.
            p.fillColor = new Color32(243, 192, 117, 255);
            p.BeginPath();
            p.MoveTo(V(590f, 374f));
            p.LineTo(V(608f, 362f));
            p.LineTo(V(607f, 505f));
            p.LineTo(V(598f, 488f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 22.
            p.fillColor = new Color32(255, 240, 188, 255);
            p.BeginPath();
            p.MoveTo(V(534f, 378f));
            p.LineTo(V(590f, 374f));
            p.LineTo(V(579f, 395f));
            p.LineTo(V(535f, 411f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 23.
            p.fillColor = new Color32(255, 245, 205, 255);
            p.BeginPath();
            p.MoveTo(V(542f, 387f));
            p.LineTo(V(547f, 385f));
            p.LineTo(V(544f, 454f));
            p.LineTo(V(540f, 461f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 24.
            p.fillColor = new Color32(255, 240, 189, 255);
            p.BeginPath();
            p.MoveTo(V(585f, 404f));
            p.LineTo(V(589f, 402f));
            p.LineTo(V(593f, 476f));
            p.LineTo(V(589f, 476f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 25.
            p.fillColor = _accent;
            p.BeginPath();
            p.MoveTo(V(558f, 481f));
            p.BezierCurveTo(V(541f, 472f), V(545f, 458f), V(554f, 441f));
            p.BezierCurveTo(V(555f, 453f), V(560f, 453f), V(563f, 446f));
            p.BezierCurveTo(V(566f, 440f), V(568f, 431f), V(567f, 423f));
            p.BezierCurveTo(V(588f, 445f), V(590f, 467f), V(576f, 480f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 26.
            p.fillColor = new Color32(255, 241, 190, 255);
            p.BeginPath();
            p.MoveTo(V(562f, 478f));
            p.BezierCurveTo(V(555f, 471f), V(561f, 461f), V(566f, 455f));
            p.BezierCurveTo(V(566f, 463f), V(574f, 467f), V(571f, 476f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 27.
            p.fillColor = new Color32(23, 29, 36, 255);
            p.BeginPath();
            p.MoveTo(V(512f, 369f));
            p.LineTo(V(523f, 368f));
            p.LineTo(V(522f, 507f));
            p.LineTo(V(508f, 509f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 28.
            p.fillColor = new Color32(23, 29, 36, 255);
            p.BeginPath();
            p.MoveTo(V(606f, 363f));
            p.LineTo(V(615f, 362f));
            p.LineTo(V(621f, 504f));
            p.LineTo(V(607f, 505f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 29.
            p.fillColor = new Color32(96, 102, 92, 255);
            p.BeginPath();
            p.MoveTo(V(516f, 374f));
            p.LineTo(V(518f, 374f));
            p.LineTo(V(517f, 489f));
            p.LineTo(V(514f, 489f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 30.
            p.fillColor = new Color32(97, 97, 81, 255);
            p.BeginPath();
            p.MoveTo(V(609f, 370f));
            p.LineTo(V(612f, 370f));
            p.LineTo(V(615f, 490f));
            p.LineTo(V(612f, 490f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 31.
            p.fillColor = new Color32(214, 221, 168, 255);
            p.BeginPath();
            p.MoveTo(V(616.5f, 389f));
            p.LineTo(V(616.433f, 389.683f));
            p.LineTo(V(616.234f, 390.339f));
            p.LineTo(V(615.91f, 390.944f));
            p.LineTo(V(615.475f, 391.475f));
            p.LineTo(V(614.944f, 391.91f));
            p.LineTo(V(614.339f, 392.234f));
            p.LineTo(V(613.683f, 392.433f));
            p.LineTo(V(613f, 392.5f));
            p.LineTo(V(612.317f, 392.433f));
            p.LineTo(V(611.661f, 392.234f));
            p.LineTo(V(611.056f, 391.91f));
            p.LineTo(V(610.525f, 391.475f));
            p.LineTo(V(610.09f, 390.944f));
            p.LineTo(V(609.766f, 390.339f));
            p.LineTo(V(609.567f, 389.683f));
            p.LineTo(V(609.5f, 389f));
            p.LineTo(V(609.567f, 388.317f));
            p.LineTo(V(609.766f, 387.661f));
            p.LineTo(V(610.09f, 387.056f));
            p.LineTo(V(610.525f, 386.525f));
            p.LineTo(V(611.056f, 386.09f));
            p.LineTo(V(611.661f, 385.766f));
            p.LineTo(V(612.317f, 385.567f));
            p.LineTo(V(613f, 385.5f));
            p.LineTo(V(613.683f, 385.567f));
            p.LineTo(V(614.339f, 385.766f));
            p.LineTo(V(614.944f, 386.09f));
            p.LineTo(V(615.475f, 386.525f));
            p.LineTo(V(615.91f, 387.056f));
            p.LineTo(V(616.234f, 387.661f));
            p.LineTo(V(616.433f, 388.317f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 32.
            p.strokeColor = new Color32(23, 29, 36, 255);
            p.lineWidth = 2.5f * _scale;
            p.BeginPath();
            p.MoveTo(V(615f, 393f));
            p.LineTo(V(628f, 411f));
            p.Stroke();
            // Cut-paper shape 33.
            p.fillColor = new Color32(239, 230, 212, 255);
            p.strokeColor = new Color32(23, 29, 36, 255);
            p.lineWidth = 3f * _scale;
            p.BeginPath();
            p.MoveTo(V(624f, 406f));
            p.LineTo(V(639f, 409f));
            p.LineTo(V(642f, 431f));
            p.LineTo(V(624f, 427f));
            p.LineTo(V(620f, 414f));
            p.ClosePath();
            p.Fill();
            p.Stroke();
            // Cut-paper shape 34.
            p.strokeColor = new Color32(117, 111, 93, 255);
            p.lineWidth = 2f * _scale;
            p.BeginPath();
            p.MoveTo(V(628f, 415f));
            p.LineTo(V(633f, 416f));
            p.MoveTo(V(628f, 421f));
            p.LineTo(V(636f, 423f));
            p.Stroke();
            // Cut-paper shape 35.
            p.fillColor = _accent;
            p.strokeColor = new Color32(23, 29, 36, 255);
            p.lineWidth = 5f * _scale;
            p.BeginPath();
            p.MoveTo(V(509f, 501f));
            p.LineTo(V(620f, 499f));
            p.LineTo(V(631f, 522f));
            p.LineTo(V(497f, 527f));
            p.ClosePath();
            p.Fill();
            p.Stroke();
            // Cut-paper shape 36.
            p.fillColor = new Color32(229, 127, 73, 255);
            p.BeginPath();
            p.MoveTo(V(510f, 506f));
            p.LineTo(V(611f, 504f));
            p.LineTo(V(617f, 513f));
            p.LineTo(V(505f, 517f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 37.
            p.fillColor = new Color32(37, 43, 48, 255);
            p.strokeColor = new Color32(23, 29, 36, 255);
            p.lineWidth = 4f * _scale;
            p.BeginPath();
            p.MoveTo(V(497f, 527f));
            p.LineTo(V(631f, 522f));
            p.LineTo(V(637f, 536f));
            p.LineTo(V(492f, 541f));
            p.ClosePath();
            p.Fill();
            p.Stroke();
            // Cut-paper shape 38.
            p.strokeColor = new Color32(23, 27, 33, 255);
            p.lineWidth = 11f * _scale;
            p.BeginPath();
            p.MoveTo(V(525f, 541f));
            p.LineTo(V(516f, 628f));
            p.MoveTo(V(602f, 541f));
            p.LineTo(V(613f, 622f));
            p.MoveTo(V(520f, 589f));
            p.LineTo(V(609f, 590f));
            p.Stroke();
            // Cut-paper shape 39.
            p.fillColor = new Color32(208, 90, 55, 255);
            p.BeginPath();
            p.MoveTo(V(587f, 559f));
            p.LineTo(V(603f, 553f));
            p.LineTo(V(621f, 587f));
            p.LineTo(V(600f, 582f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 40.
            p.fillColor = new Color32(37, 42, 46, 255);
            p.BeginPath();
            p.MoveTo(V(434f, 265f));
            p.LineTo(V(350.82f, 239.192f));
            p.LineTo(V(371.414f, 275.769f));
            p.LineTo(V(411.609f, 287.531f));
            p.LineTo(V(400.511f, 326.478f));
            p.LineTo(V(431.295f, 297.198f));
            p.LineTo(V(436.047f, 271.694f));
            p.LineTo(V(457.7f, 291.216f));
            p.LineTo(V(499.967f, 296.071f));
            p.LineTo(V(468.031f, 270.281f));
            p.LineTo(V(493.157f, 239.594f));
            p.LineTo(V(485.738f, 194.806f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 41.
            p.strokeColor = new Color32(214, 221, 168, 255);
            p.lineWidth = 5f * _scale;
            p.BeginPath();
            p.MoveTo(V(424.437f, 267.924f));
            p.LineTo(V(382.329f, 256.746f));
            p.LineTo(V(397.74f, 272.949f));
            p.LineTo(V(419.71f, 279.826f));
            p.MoveTo(V(442.314f, 261.412f));
            p.LineTo(V(472.301f, 226.102f));
            p.LineTo(V(470.126f, 249.772f));
            p.LineTo(V(456.05f, 268.716f));
            p.Stroke();
            // Cut-paper shape 42.
            p.strokeColor = new Color32(37, 42, 46, 255);
            p.lineWidth = 4f * _scale;
            p.BeginPath();
            p.MoveTo(V(430.997f, 258.598f));
            p.LineTo(V(442.266f, 288.615f));
            p.MoveTo(V(430.041f, 258.891f));
            p.LineTo(V(416.092f, 247.47f));
            p.MoveTo(V(431.953f, 258.306f));
            p.LineTo(V(436.254f, 238.169f));
            p.Stroke();
            // Cut-paper shape 43.
            p.fillColor = new Color32(37, 42, 46, 255);
            p.BeginPath();
            p.MoveTo(V(725f, 244f));
            p.LineTo(V(706.607f, 216.487f));
            p.LineTo(V(703.942f, 232.213f));
            p.LineTo(V(713f, 245.299f));
            p.LineTo(V(700.408f, 254.147f));
            p.LineTo(V(716.502f, 252.862f));
            p.LineTo(V(724.004f, 246.466f));
            p.LineTo(V(725.73f, 257.41f));
            p.LineTo(V(737.051f, 268.951f));
            p.LineTo(V(733.787f, 253.698f));
            p.LineTo(V(748.546f, 250.644f));
            p.LineTo(V(757.065f, 235.643f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 44.
            p.strokeColor = new Color32(37, 42, 46, 255);
            p.lineWidth = 5f * _scale;
            p.BeginPath();
            p.MoveTo(V(725.644f, 241.391f));
            p.LineTo(V(721.794f, 252.951f));
            p.MoveTo(V(725.292f, 241.249f));
            p.LineTo(V(723.904f, 234.541f));
            p.MoveTo(V(725.996f, 241.534f));
            p.LineTo(V(732.082f, 236.615f));
            p.Stroke();
            // Cut-paper shape 45.
            p.strokeColor = new Color32(15, 21, 27, 255);
            p.lineWidth = 6f * _scale;
            p.BeginPath();
            p.MoveTo(V(757f, 760f));
            p.BezierCurveTo(V(775f, 681.333f), V(788.333f, 606f), V(797f, 534f));
            p.MoveTo(V(778f, 638f));
            p.LineTo(V(726f, 581f));
            p.MoveTo(V(788f, 602f));
            p.LineTo(V(836f, 556f));
            p.MoveTo(V(238f, 780f));
            p.BezierCurveTo(V(232f, 724f), V(217.333f, 667.333f), V(194f, 610f));
            p.MoveTo(V(220f, 701f));
            p.LineTo(V(174f, 683f));
            p.MoveTo(V(208f, 656f));
            p.LineTo(V(225f, 623f));
            p.MoveTo(V(654f, 780f));
            p.LineTo(V(676f, 676f));
            p.LineTo(V(688f, 641f));
            p.Stroke();
            // Cut-paper shape 46.
            p.fillColor = new Color32(15, 21, 27, 255);
            p.BeginPath();
            p.MoveTo(V(731f, 588f));
            p.BezierCurveTo(V(704.333f, 586.667f), V(690.333f, 575.333f), V(689f, 554f));
            p.BezierCurveTo(V(710.333f, 554f), V(724.333f, 565.333f), V(731f, 588f));
            p.MoveTo(V(836f, 557f));
            p.BezierCurveTo(V(834.667f, 532.333f), V(843.667f, 517.667f), V(863f, 513f));
            p.BezierCurveTo(V(867.667f, 531.667f), V(858.667f, 546.333f), V(836f, 557f));
            p.MoveTo(V(779f, 649f));
            p.BezierCurveTo(V(751.667f, 647.667f), V(737.333f, 637.667f), V(736f, 619f));
            p.BezierCurveTo(V(753.333f, 615f), V(767.667f, 625f), V(779f, 649f));
            p.MoveTo(V(781f, 704f));
            p.BezierCurveTo(V(806.333f, 677.333f), V(827f, 671f), V(843f, 685f));
            p.BezierCurveTo(V(838.333f, 703f), V(817.667f, 709.333f), V(781f, 704f));
            p.MoveTo(V(197f, 617f));
            p.BezierCurveTo(V(176.333f, 608.333f), V(169f, 595.333f), V(175f, 578f));
            p.BezierCurveTo(V(194.333f, 582.667f), V(201.667f, 595.667f), V(197f, 617f));
            p.MoveTo(V(224f, 628f));
            p.BezierCurveTo(V(222.667f, 608.667f), V(230.333f, 597f), V(247f, 593f));
            p.BezierCurveTo(V(253f, 611f), V(245.333f, 622.667f), V(224f, 628f));
            p.MoveTo(V(677f, 682f));
            p.BezierCurveTo(V(659f, 676.667f), V(649.667f, 665.667f), V(649f, 649f));
            p.BezierCurveTo(V(667.667f, 649f), V(677f, 660f), V(677f, 682f));
            p.Fill();
            // Cut-paper shape 47.
            p.fillColor = new Color32(201, 100, 64, 255);
            p.BeginPath();
            p.MoveTo(V(787f, 539f));
            p.LineTo(V(774f, 515f));
            p.LineTo(V(793f, 510f));
            p.LineTo(V(797f, 493f));
            p.LineTo(V(814f, 510f));
            p.LineTo(V(812f, 533f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 48.
            p.fillColor = new Color32(201, 100, 64, 255);
            p.BeginPath();
            p.MoveTo(V(191f, 611f));
            p.LineTo(V(174f, 592f));
            p.LineTo(V(186f, 575f));
            p.LineTo(V(205f, 590f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 49.
            p.fillColor = new Color32(201, 100, 64, 255);
            p.BeginPath();
            p.MoveTo(V(683f, 647f));
            p.LineTo(V(676f, 630f));
            p.LineTo(V(689f, 620f));
            p.LineTo(V(701f, 639f));
            p.ClosePath();
            p.Fill();
            // Cut-paper shape 50.
            p.strokeColor = new Color32(214, 221, 168, 204);
            p.lineWidth = 2f * _scale;
            p.BeginPath();
            p.MoveTo(V(291f, 209f));
            p.LineTo(V(291f, 228f));
            p.MoveTo(V(282f, 219f));
            p.LineTo(V(300f, 219f));
            p.MoveTo(V(716f, 97f));
            p.LineTo(V(716f, 116f));
            p.MoveTo(V(707f, 107f));
            p.LineTo(V(725f, 107f));
            p.MoveTo(V(822f, 415f));
            p.LineTo(V(822f, 430f));
            p.MoveTo(V(815f, 423f));
            p.LineTo(V(829f, 423f));
            p.Stroke();
            // Cut-paper shape 51.
            p.strokeColor = new Color32(214, 221, 168, 204);
            p.lineWidth = 2f * _scale;
            p.BeginPath();
            p.MoveTo(V(265f, 357f));
            p.LineTo(V(270f, 348f));
            p.LineTo(V(275f, 357f));
            p.LineTo(V(270f, 366f));
            p.ClosePath();
            p.MoveTo(V(633f, 53f));
            p.LineTo(V(638f, 44f));
            p.LineTo(V(643f, 53f));
            p.LineTo(V(638f, 62f));
            p.ClosePath();
            p.MoveTo(V(829f, 282f));
            p.LineTo(V(833f, 275f));
            p.LineTo(V(837f, 282f));
            p.LineTo(V(833f, 289f));
            p.ClosePath();
            p.Stroke();
            if (_decorationOpacity > 0)
            {
                Moth(p, 790, 151, 1.05f, 0.56f * _decorationOpacity);
                Moth(p, 822, 124, 0.65f, 0.38f * _decorationOpacity);
                Moth(p, 772, 174, 0.42f, 0.26f * _decorationOpacity);
            }
        }
        private void Moth(Painter2D p, float x, float y, float size, float opacity)
        {
            p.fillColor = WithAlpha(new Color32(214, 225, 170, 255), opacity);
            p.BeginPath();
            p.MoveTo(V(x, y + 3 * size));
            p.LineTo(V(x - 15 * size, y - 9 * size));
            p.LineTo(V(x - 11 * size, y + 7 * size));
            p.LineTo(V(x - 3 * size, y + 5 * size));
            p.LineTo(V(x - 10 * size, y + 14 * size));
            p.LineTo(V(x, y + 7 * size));
            p.LineTo(V(x + 10 * size, y + 14 * size));
            p.LineTo(V(x + 3 * size, y + 5 * size));
            p.LineTo(V(x + 11 * size, y + 7 * size));
            p.LineTo(V(x + 15 * size, y - 9 * size));
            p.ClosePath();
            p.Fill();
        }
        private void Dot(Painter2D p, Color color, float x, float y, float radius)
        {
            p.fillColor = color;
            p.BeginPath();
            p.MoveTo(V(x + radius, y));
            for (var i = 1; i < 24; i++)
            {
                var angle = i * Mathf.PI * 2f / 24f;
                p.LineTo(V(x + Mathf.Cos(angle) * radius, y + Mathf.Sin(angle) * radius));
            }
            p.ClosePath();
            p.Fill();
        }
    }
}

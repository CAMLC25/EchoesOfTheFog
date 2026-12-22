using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    internal static class OddfolkPaintedAssets
    {
        private static Texture2D _button, _frame, _glyphs, _utility, _panel, _mistPanel, _duskPanel, _moth, _amber, _neutral, _divider;
        private static Sprite _mothSprite;
        private static readonly Sprite[] DividerSprites = new Sprite[3];
        private static readonly Dictionary<int, Sprite> Icons = new Dictionary<int, Sprite>();
        // Authored atlas bounds, including six source pixels of transparent safety margin.
        private static readonly Rect[] GlyphRects = {
            new Rect(56, 864, 299, 224), new Rect(409, 832, 178, 291),
            new Rect(666, 826, 216, 306), new Rect(968, 847, 209, 265),
            new Rect(61, 498, 254, 266), new Rect(387, 484, 218, 277),
            new Rect(676, 502, 209, 235), new Rect(955, 505, 225, 222),
            new Rect(44, 128, 297, 297), new Rect(357, 158, 267, 239),
            new Rect(648, 153, 253, 256), new Rect(929, 132, 286, 287)
        };
        private static readonly Rect[] UtilityRects = {
            new Rect(93, 751, 217, 198), new Rect(446, 741, 233, 218),
            new Rect(817, 738, 196, 235), new Rect(1187, 755, 183, 215),
            new Rect(111, 435, 173, 212), new Rect(478, 416, 175, 212),
            new Rect(846, 438, 148, 176), new Rect(1182, 437, 182, 176),
            new Rect(99, 109, 196, 203), new Rect(485, 110, 146, 193),
            new Rect(814, 100, 176, 228), new Rect(1157, 102, 221, 222)
        };
        internal static Texture2D Button => _button ? _button : (_button = Resources.Load<Texture2D>("OddfolkUI/Painted/PainterButton"));
        internal static Texture2D Frame => _frame ? _frame : (_frame = Resources.Load<Texture2D>("OddfolkUI/Painted/PainterFrame"));
        internal static Texture2D Panel => _panel ? _panel : (_panel = Resources.Load<Texture2D>("OddfolkUI/Painted/ApprovedPanel"));
        internal static Texture2D MistPanel => _mistPanel ? _mistPanel : (_mistPanel = Resources.Load<Texture2D>("OddfolkUI/Painted/ApprovedMistPanel"));
        internal static Texture2D DuskPanel => _duskPanel ? _duskPanel : (_duskPanel = Resources.Load<Texture2D>("OddfolkUI/Painted/ApprovedDuskPanel"));
        internal static Texture2D AmberButton => _amber ? _amber : (_amber = Resources.Load<Texture2D>("OddfolkUI/Painted/ApprovedAmberButton"));
        internal static Texture2D NeutralBrush => _neutral ? _neutral : (_neutral = Resources.Load<Texture2D>("OddfolkUI/Painted/ApprovedNeutralBrush"));

        internal static void RefreshIcons(VisualElement root)
        {
            var mist = root.ClassListContains("skin-moss") && !root.ClassListContains("high-contrast");
            foreach (var role in new[] { "glass-backdrop-tint", "hud-reading-group", "hud-context", "notice-card", "expedition-map-caption" })
                foreach (var surface in root.Query<VisualElement>(className: role).ToList())
                    if (OddfolkStyleTokens.Owns(root, surface))
                        surface.EnableInClassList("painted-mist-material", mist);
            if (!_divider) _divider = Resources.Load<Texture2D>("OddfolkUI/Painted/ApprovedDivider");
            if (_divider)
            {
                var rects = new[] { new Rect(29, 465, 730, 66), new Rect(766, 459, 58, 78), new Rect(829, 465, 727, 66) };
                var names = new[] { "divider-left", "divider-center", "divider-right" };
                for (var i = 0; i < 3; i++)
                {
                    if (!DividerSprites[i]) DividerSprites[i] = Sprite.Create(_divider, rects[i], new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                    foreach (var part in root.Query<VisualElement>(className: names[i]).ToList())
                        if (OddfolkStyleTokens.Owns(root, part))
                        {
                            part.style.backgroundImage = Background.FromSprite(DividerSprites[i]);
                            part.EnableInClassList("painted-mist-divider", mist);
                        }
                }
            }
            if (!_moth) _moth = Resources.Load<Texture2D>("OddfolkUI/Painted/ApprovedMoth");
            var customEmblem = OddfolkAppearanceProfile.EmblemForRoot(root);
            if (_moth || customEmblem)
            {
                if (!_mothSprite && _moth)
                    _mothSprite = Sprite.Create(_moth, new Rect(225, 192, 1051, 715), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                foreach (var emblem in root.Query<VisualElement>(className: "settings-lantern-emblem").ToList())
                    if (OddfolkStyleTokens.Owns(root, emblem))
                    {
                        emblem.style.backgroundImage = customEmblem
                            ? Background.FromTexture2D(customEmblem) : Background.FromSprite(_mothSprite);
                        emblem.EnableInClassList("painted-mist-emblem", mist && !customEmblem);
                    }
            }
            if (!_glyphs) _glyphs = Resources.Load<Texture2D>("OddfolkUI/Painted/PainterGlyphs");
            if (!_utility) _utility = Resources.Load<Texture2D>("OddfolkUI/Painted/ApprovedUtilityGlyphs");
            if (!_glyphs) return;
            foreach (var icon in root.Query<VisualElement>(className: "ui-icon").ToList())
            {
                if (!OddfolkStyleTokens.Owns(root, icon)) continue;
                var index = -1;
                if (icon.ClassListContains("notice-icon"))
                    index = icon.parent.ClassListContains("notice-error") ? 10 : icon.parent.ClassListContains("notice-warning") ? 9 : icon.parent.ClassListContains("notice-info") ? 11 : 8;
                else if (icon.ClassListContains("icon-volume-2")) index = 0;
                else if (icon.ClassListContains("icon-monitor")) index = 1;
                else if (icon.ClassListContains("icon-accessibility")) index = 2;
                else if (icon.ClassListContains("icon-music")) index = 3;
                else if (icon.ClassListContains("icon-sparkles")) index = 4;
                else if (icon.ClassListContains("icon-leaf")) index = 5;
                else if (icon.ClassListContains("icon-play") || icon.ClassListContains("icon-back")) index = 6;
                else if (icon.ClassListContains("icon-x")) index = 7;
                else if (icon.ClassListContains("icon-circle-check")) index = 8;
                else if (icon.ClassListContains("icon-triangle-alert")) index = 9;
                else if (icon.ClassListContains("icon-octagon-x")) index = 10;
                else if (icon.ClassListContains("icon-info")) index = 11;
                var utility = !icon.ClassListContains("notice-icon") && (index >= 0 && index < 8 || icon.ClassListContains("icon-info"));
                if (icon.ClassListContains("icon-rotate-ccw")) { index = 8; utility = true; }
                else if (icon.ClassListContains("icon-pause")) { index = 9; utility = true; }
                else if (icon.ClassListContains("icon-pouch")) { index = 10; utility = true; }
                if (index < 0) continue;
                utility &= _utility != null;
                var key = utility ? 100 + index : index;
                if (!Icons.TryGetValue(key, out var sprite))
                {
                    var source = utility ? UtilityRects[index] : GlyphRects[index];
                    var texture = utility ? _utility : _glyphs;
                    var scale = texture.width / (utility ? 1448f : 1254f);
                    var rect = new Rect(source.position * scale, source.size * scale);
                    sprite = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                    sprite.name = "Oddfolk painted glyph " + key;
                    Icons.Add(key, sprite);
                }
                icon.style.backgroundImage = Background.FromSprite(sprite);
                icon.AddToClassList("painted-icon");
                icon.EnableInClassList("painted-utility", utility);
            }
        }
    }
}

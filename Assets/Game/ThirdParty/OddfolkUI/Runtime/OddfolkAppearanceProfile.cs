using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UIElements;
using TextCoreFontAsset = UnityEngine.TextCore.Text.FontAsset;

namespace OddfolkUI
{
    /// <summary>Window decoration only. Native control states and accessibility remain independent.</summary>
    public enum OddfolkWindowFrameStyle { Original = 0, Brush = 1, DoubleLine = 2, None = 3, CustomTexture = 4 }
    public enum OddfolkDividerStyle { Original = 0, Brush = 1, Line = 2, None = 3, CustomTexture = 4 }

    /// <summary>Designer-owned assets, separate from player preferences. Create a copy outside Assets/Game/ThirdParty/OddfolkUI.</summary>
    [CreateAssetMenu(menuName = "Oddfolk UI/Appearance Profile", fileName = "My Oddfolk Appearance")]
    public sealed class OddfolkAppearanceProfile : ScriptableObject
    {
        [Header("Game identity (empty keeps the bundled identity)")]
        [TextArea(1, 3), Tooltip("Literal game title; line breaks are supported. The title stays the same when the interface language changes. Leave empty to use the localized catalog title.")]
        public string gameTitle;
        [Tooltip("Transparent, tightly cropped emblem for the menu and window headers. Original colors and aspect ratio are preserved. Null restores the bundled moth.")]
        public Texture2D gameEmblem;
        [Header("Illustrations (null keeps the bundled image)")]
        public Texture2D titleBackground;
        public Texture2D settingsBackground;
        public Texture2D hudBackground;
        [Header("Theme roles (build the stylesheet after editing)")]
        public OddfolkThemeColors lantern = OddfolkThemeColors.Lantern();
        public OddfolkThemeColors mist = OddfolkThemeColors.Mist();
        public OddfolkThemeColors dusk = OddfolkThemeColors.Dusk();
        [Header("Window frames (build the stylesheet after editing)")]
        [Tooltip("Original follows the bundled theme: painted gold for Lantern/Dusk, violet brush for Mist. Other styles use each theme's Frame color, including its alpha.")]
        public OddfolkWindowFrameStyle windowFrameStyle = OddfolkWindowFrameStyle.Original;
        [Tooltip("CustomTexture only. A white/neutral transparent frame with an empty center, tinted by the theme's Frame role. Keep your texture outside the kit.")]
        public Texture2D customWindowFrame;
        [Tooltip("CustomTexture only. Symmetric horizontal/vertical corner fractions of the source image, from 0.01 to 0.49.")]
        public Vector2 customFrameSlice = new Vector2(.14f, .14f);
        [Range(4, 64), Tooltip("CustomTexture only. Corner size in UI units; does not change content padding or window size.")]
        public float customFrameCornerSize = 24f;
        [Tooltip("CustomTexture only. Source-image fractions from the outer rectangle to the inner edge of the frame. Each must be smaller than its slice fraction.")]
        public Vector2 customFrameBodyInset = new Vector2(.055f, .055f);
        [Range(0, 64), Tooltip("CustomTexture only. Body corner radius in UI units; match the inside of your frame.")]
        public float customFrameBodyRadius = 10f;
        [Header("Horizontal dividers (build the stylesheet after editing)")]
        [Tooltip("Original follows the bundled theme: gold for Lantern/Dusk, violet for Mist. Brush, Line and CustomTexture use each theme's Divider color. None keeps spacing.")]
        public OddfolkDividerStyle dividerStyle = OddfolkDividerStyle.Original;
        [Tooltip("CustomTexture only. A tightly cropped horizontal transparent image with a centered ornament. Neutral/white pixels take the Divider color; white Divider preserves colored artwork.")]
        public Texture2D customDivider;
        [Header("Bundled font roles: Underdog / Golos Text only")]
        public TextCoreFontAsset displayFont;
        public TextCoreFontAsset bodyFont;
        public TextCoreFontAsset strongFont;
        [Header("Optional UI feedback; never changes global audio")]
        public OddfolkUISoundPalette soundPalette;
        [SerializeField, HideInInspector] private StyleSheet generatedStyle;
        [SerializeField, HideInInspector] private string generatedSignature;
        [SerializeField, HideInInspector] private string generatedScopeClass;
        private static readonly ConditionalWeakTable<VisualElement, OddfolkAppearanceProfile> Owners = new ConditionalWeakTable<VisualElement, OddfolkAppearanceProfile>();
        private static readonly string[] ThemeClasses = { "odd-design-lantern", "odd-design-mist", "odd-design-dusk" };
        public StyleSheet GeneratedStyle => generatedStyle;
        public string GeneratedSignature => generatedSignature;

        /// <summary>Attach after the kit's stylesheets. One design-profile owner per root.</summary>
        public void ApplyTo(VisualElement root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            if (Owners.TryGetValue(root, out var previous) && previous != this) previous.RemoveFrom(root);
            Owners.Remove(root);
            Owners.Add(root, this);
            root.AddToClassList("odd-profile");
            if (generatedStyle != null && !root.styleSheets.Contains(generatedStyle)) root.styleSheets.Add(generatedStyle);
            RefreshScope(root);
        }
        public void RemoveFrom(VisualElement root)
        {
            if (root == null) return;
            if (!Owners.TryGetValue(root, out var current) || current != this) return;
            MarkOwnedTree(root, root, -1, false);
            Owners.Remove(root);
            if (generatedStyle != null) root.styleSheets.Remove(generatedStyle);
            root.RemoveFromClassList("odd-profile");
        }
        /// <summary>Refresh after changing structure/classes; nested odd-root scopes remain independent.</summary>
        public void RefreshScope(VisualElement root)
        {
            if (root == null || !Owners.TryGetValue(root, out var owner) || owner != this) return;
            var theme = root.ClassListContains("skin-moss") ? 1 : root.ClassListContains("skin-dusk") ? 2 : 0;
            if (root.ClassListContains("high-contrast")) theme = -1; // Preserve the entire original local accessibility cascade.
            MarkOwnedTree(root, root, theme, true);
        }
        internal static void RefreshOwnedRoot(VisualElement root)
        {
            if (root != null && Owners.TryGetValue(root, out var profile)) profile.RefreshScope(root);
        }
        internal static Texture2D EmblemForRoot(VisualElement root)
            => root != null && Owners.TryGetValue(root, out var profile) ? profile.gameEmblem : null;
        private void MarkOwnedTree(VisualElement root, VisualElement element, int theme, bool enabled)
        {
            if (element != root && element.ClassListContains("odd-root")) return;
            if (!string.IsNullOrEmpty(generatedScopeClass)) element.EnableInClassList(generatedScopeClass, enabled);
            for (var i = 0; i < ThemeClasses.Length; i++) element.EnableInClassList(ThemeClasses[i], enabled && i == theme);
            for (var i = 0; i < element.hierarchy.childCount; i++) MarkOwnedTree(root, element.hierarchy[i], theme, enabled);
        }
    }

    /// <summary>Only changed roles emit overrides. Unchanged roles retain every authored per-scope default.</summary>
    [Serializable]
    public sealed class OddfolkThemeColors
    {
        public Color accent, accentHover, onAccent, text, muted, focus, panel, frame;
        [Tooltip("Multiplies the illustrated panel and frame artwork. White preserves its original pixels.")]
        public Color artworkTint = Color.white;
        [Tooltip("Color and opacity of Brush, Line and CustomTexture horizontal dividers. Independent of window frames and action colors.")]
        public Color divider = Color.white;
        [Tooltip("Opt in to a complete control-neutral palette. Off preserves every authored default in old profiles.")]
        public bool overrideControlNeutrals;
        public Color idleControl = new Color32(58, 48, 72, 255);
        public Color mutedTrack = new Color32(58, 48, 72, 255);
        public Color disabledControl = new Color32(57, 47, 70, 255);
        public Color disabledInk = new Color32(191, 176, 205, 255);
        public Color controlPaper = new Color32(255, 241, 223, 255);
        public Color thumbEdge = new Color32(38, 30, 44, 255);
        public Color quietHover = new Color32(110, 73, 74, 255);
        private static Color Hex(string value) { ColorUtility.TryParseHtmlString(value, out var color); return color; }
        public static OddfolkThemeColors Lantern() => new OddfolkThemeColors {
            accent = Hex("#EFBD83"), accentHover = Hex("#FFCF99"), onAccent = Hex("#2B2030"),
            text = Hex("#FFF0DD"), muted = Hex("#E2D2E6"), focus = Hex("#FFF0D8"),
            panel = new Color(37f / 255f, 31f / 255f, 48f / 255f, .90f),
            frame = new Color(204f / 255f, 166f / 255f, 135f / 255f, .24f)
        };
        public static OddfolkThemeColors Mist() => new OddfolkThemeColors {
            accent = Hex("#765A8B"), accentHover = Hex("#7B5E90"), onAccent = Hex("#FFF9F3"),
            text = Hex("#FFF0DD"), muted = Hex("#E2D2E6"), focus = Hex("#FFF0D8"),
            panel = new Color(183f / 255f, 173f / 255f, 195f / 255f, .94f),
            frame = new Color(104f / 255f, 79f / 255f, 122f / 255f, .28f)
        };
        public static OddfolkThemeColors Dusk() => new OddfolkThemeColors {
            accent = Hex("#C4AFE4"), accentHover = Hex("#DECBF4"), onAccent = Hex("#251B32"),
            text = Hex("#FFF0DD"), muted = Hex("#E2D2E6"), focus = Hex("#FFF0D8"),
            panel = new Color(32f / 255f, 25f / 255f, 49f / 255f, .90f),
            frame = new Color(178f / 255f, 151f / 255f, 207f / 255f, .26f)
        };
    }
}

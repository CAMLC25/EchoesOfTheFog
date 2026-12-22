using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using TextCoreFontAsset = UnityEngine.TextCore.Text.FontAsset;

namespace OddfolkUI.Editor
{
    [CustomEditor(typeof(OddfolkAppearanceProfile))]
    public sealed class OddfolkAppearanceProfileEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var profile = (OddfolkAppearanceProfile)target;
            EditorGUILayout.HelpBox("Design assets never save player preferences. Keep your profile, textures and generated stylesheet outside Assets/Game/ThirdParty/OddfolkUI. Build after changing colors, frames or fonts, then restart Play Mode. High Contrast keeps the kit's protected palette.", MessageType.Info);
            DrawDefaultInspector();
            if (!OddfolkAppearanceBuilder.IsUserPath(AssetDatabase.GetAssetPath(profile)))
                EditorGUILayout.HelpBox("This is the vendor default. Create your own copy with Tools > Oddfolk UI > Start Here / Setup.", MessageType.Warning);
            else
            {
                if (profile.GeneratedSignature != OddfolkAppearanceBuilder.Signature(profile))
                    EditorGUILayout.HelpBox("Appearance changed. The generated stylesheet is out of date.", MessageType.Warning);
                if (GUILayout.Button("Build / refresh profile stylesheet"))
                {
                    try { OddfolkAppearanceBuilder.Build(profile); }
                    catch (Exception error) { Debug.LogException(error); EditorUtility.DisplayDialog("Oddfolk appearance", error.Message, "OK"); }
                }
            }
            EditorGUILayout.ObjectField("Generated stylesheet", profile.GeneratedStyle, typeof(StyleSheet), false);
        }
    }

    /// <summary>Compiles Inspector values into the same USS tokens consumed by native controls and Painter2D.</summary>
    public static class OddfolkAppearanceBuilder
    {
        private const string Kit = "Assets/Game/ThirdParty/OddfolkUI/";
        private const string Fonts = Kit + "Resources/OddfolkUI/Fonts/";
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        public static bool IsUserPath(string path) => !string.IsNullOrEmpty(path)
            && path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)
            && !path.StartsWith(Kit, StringComparison.OrdinalIgnoreCase)
            && !path.Contains("/../") && !path.Contains("/./") && !path.Contains("\\");

        public static string Signature(OddfolkAppearanceProfile profile)
        {
            var raw = "odd-profile-v5|" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(profile)) + "|" + JsonUtility.ToJson(profile.lantern) + "|" + JsonUtility.ToJson(profile.mist)
                + "|" + JsonUtility.ToJson(profile.dusk) + "|" + AssetDatabase.GetAssetPath(profile.bodyFont)
                + "|" + AssetDatabase.GetAssetPath(profile.strongFont) + "|" + AssetDatabase.GetAssetPath(profile.displayFont)
                + "|" + profile.windowFrameStyle + "|" + AssetDatabase.GetAssetPath(profile.customWindowFrame)
                + "|" + profile.customFrameSlice.x.ToString("R", Invariant) + "|" + profile.customFrameSlice.y.ToString("R", Invariant)
                + "|" + profile.customFrameCornerSize.ToString("R", Invariant)
                + "|" + profile.customFrameBodyInset.x.ToString("R", Invariant) + "|" + profile.customFrameBodyInset.y.ToString("R", Invariant)
                + "|" + profile.customFrameBodyRadius.ToString("R", Invariant)
                + "|" + profile.dividerStyle + "|" + AssetDatabase.GetAssetPath(profile.customDivider);
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(raw))).Replace("-", "").ToLowerInvariant();
        }
        public static void Build(OddfolkAppearanceProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            var path = AssetDatabase.GetAssetPath(profile);
            if (!IsUserPath(path)) throw new InvalidOperationException("Save your profile under Assets, outside Assets/Game/ThirdParty/OddfolkUI, before building it.");
            var source = BuildSource(profile); // Validate everything before writing.
            var stylePath = Path.ChangeExtension(path, ".uss").Replace('\\', '/');
            if (File.Exists(stylePath) && (profile.GeneratedStyle == null || AssetDatabase.GetAssetPath(profile.GeneratedStyle) != stylePath))
                throw new InvalidOperationException("A different stylesheet already occupies " + stylePath + ". Rename your profile first; no file was overwritten.");
            File.WriteAllText(stylePath, source, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(stylePath, ImportAssetOptions.ForceSynchronousImport);
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(stylePath);
            if (style == null) throw new InvalidOperationException("Unity could not import the generated stylesheet. Check Console.");
            var serialized = new SerializedObject(profile);
            serialized.FindProperty("generatedStyle").objectReferenceValue = style;
            serialized.FindProperty("generatedSignature").stringValue = Signature(profile);
            serialized.FindProperty("generatedScopeClass").stringValue = ScopeClass(profile);
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
        }
        public static string BuildSource(OddfolkAppearanceProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            var result = new StringBuilder("/* Generated from your Oddfolk appearance profile. Edit the profile, then rebuild. */\n");
            var owner = "." + ScopeClass(profile);
            var frameTokens = FrameTokens(profile); // Validate before producing any output.
            var dividerTokens = DividerTokens(profile);
            Palette(result, owner + ".odd-design-lantern", profile.lantern, OddfolkThemeColors.Lantern(), frameTokens, dividerTokens);
            Palette(result, owner + ".odd-design-mist", profile.mist, OddfolkThemeColors.Mist(), frameTokens, dividerTokens);
            Palette(result, owner + ".odd-design-dusk", profile.dusk, OddfolkThemeColors.Dusk(), frameTokens, dividerTokens);
            // A later body selector can otherwise win over an unchanged heading selector.
            // Re-emit the complete ordered role set whenever any font role is customized.
            var customFonts = IsCustomFont(profile.bodyFont, "GolosText-Regular SDF.asset")
                || IsCustomFont(profile.strongFont, "GolosText-SemiBold SDF.asset") || IsCustomFont(profile.displayFont, "Underdog SDF.asset");
            Font(result, profile.bodyFont, "GolosText-Regular SDF.asset", "Golos Text", owner + ", " + owner + ".unity-text-element, " + owner + ".unity-base-text-field__input, " + owner + ".unity-base-popup-field__text, " + owner + ".unity-base-dropdown__label", customFonts);
            Font(result, profile.strongFont, "GolosText-SemiBold SDF.asset", "Golos Text", owner + ".button, " + owner + ".settings-tab, " + owner + ".unity-base-field__label, " + owner + ".expedition-hud-label, " + owner + ".expedition-slot-name, " + owner + ".expedition-map-name, " + owner + ".hud-location, " + owner + ".hud-objective-title, " + owner + ".notice-title", customFonts);
            Font(result, profile.displayFont, "Underdog SDF.asset", "Underdog", owner + ".title, " + owner + ".heading, " + owner + ".expedition-title, " + owner + ".expedition-speaker-name, " + owner + ".brand-stamp, " + owner + "#brandLabel", customFonts);
            return result.ToString();
        }
        private static string ScopeClass(OddfolkAppearanceProfile profile)
        {
            var guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(profile));
            return "odd-profile-" + (string.IsNullOrEmpty(guid) ? "preview" : guid);
        }
        private static bool IsCustomFont(TextCoreFontAsset font, string bundled) => font != null && AssetDatabase.GetAssetPath(font) != Fonts + bundled;
        private static void Font(StringBuilder output, TextCoreFontAsset font, string bundled, string family, string selectors, bool force)
        {
            if (font == null && force) font = AssetDatabase.LoadAssetAtPath<TextCoreFontAsset>(Fonts + bundled);
            if (font == null)
            {
                if (force) throw new InvalidOperationException("The bundled font role is missing: " + bundled);
                return;
            }
            var source = font.sourceFontFile;
            var sourcePath = source != null ? AssetDatabase.GetAssetPath(source) : string.Empty;
            // Keep the supplied, licensed families and true-weight roles; allow copied assets of those faces.
            var expected = family == "Underdog" ? "Underdog-Regular.ttf" : bundled.StartsWith("GolosText-SemiBold", StringComparison.Ordinal) ? "GolosText-SemiBold.ttf" : "GolosText-Regular.ttf";
            if (string.IsNullOrEmpty(sourcePath) || !sourcePath.EndsWith("/" + expected, StringComparison.Ordinal)
                || font.faceInfo.familyName != family || font.boldStyleWeight != 0 || font.italicStyleSlant != 0)
                throw new InvalidOperationException("The " + family + " role requires its bundled source-backed face (" + expected + ") without synthetic bold/italic.");
            var path = AssetDatabase.GetAssetPath(font);
            if (string.IsNullOrEmpty(path) || path.IndexOfAny(new[] { '"', '\n', '\r', '#', '?' }) >= 0)
                throw new InvalidOperationException("Save font assets to a normal project asset path first.");
            if (!force && path == Fonts + bundled) return; // Preserve exact default cascade and role-specific styles.
            output.Append(selectors).Append(" { -unity-font-definition: url(\"project://database/").Append(path)
                .Append("\"); -unity-font-style: normal; }\n");
        }
        private static bool Changed(Color left, Color right) => Mathf.Abs(left.r - right.r) > .00001f || Mathf.Abs(left.g - right.g) > .00001f || Mathf.Abs(left.b - right.b) > .00001f || Mathf.Abs(left.a - right.a) > .00001f;
        private static string ColorValue(Color value)
        {
            if (float.IsNaN(value.r) || float.IsInfinity(value.r) || float.IsNaN(value.g) || float.IsInfinity(value.g)
                || float.IsNaN(value.b) || float.IsInfinity(value.b) || float.IsNaN(value.a) || float.IsInfinity(value.a))
                throw new InvalidOperationException("Palette values must be finite colors.");
            return "rgba(" + Mathf.RoundToInt(Mathf.Clamp01(value.r) * 255f) + ", " + Mathf.RoundToInt(Mathf.Clamp01(value.g) * 255f)
                + ", " + Mathf.RoundToInt(Mathf.Clamp01(value.b) * 255f) + ", " + Mathf.Clamp01(value.a).ToString("0.#####", Invariant) + ")";
        }
        private static void Role(Dictionary<string, string> values, Color value, Color baseline, params string[] names)
        {
            var css = ColorValue(value);
            if (Changed(value, baseline)) foreach (var name in names) values[name] = css;
        }
        private static Dictionary<string, string> FrameTokens(OddfolkAppearanceProfile profile)
        {
            if (!Enum.IsDefined(typeof(OddfolkWindowFrameStyle), profile.windowFrameStyle))
                throw new InvalidOperationException("Choose a supported window frame style.");
            var tokens = new Dictionary<string, string>();
            if (profile.windowFrameStyle == OddfolkWindowFrameStyle.Original) return tokens;
            tokens["window-frame-style"] = ((int)profile.windowFrameStyle).ToString(Invariant);
            if (profile.windowFrameStyle != OddfolkWindowFrameStyle.CustomTexture) return tokens;
            var texture = profile.customWindowFrame;
            var path = AssetDatabase.GetAssetPath(texture);
            if (texture == null || string.IsNullOrEmpty(path)
                || !(path.StartsWith("Assets/", StringComparison.Ordinal) || path.StartsWith("Packages/", StringComparison.Ordinal))
                || path.IndexOfAny(new[] { '"', '\n', '\r', '#', '?', '\\' }) >= 0)
                throw new InvalidOperationException("CustomTexture requires a saved Texture2D at a normal project asset path.");
            var x = profile.customFrameSlice.x;
            var y = profile.customFrameSlice.y;
            var size = profile.customFrameCornerSize;
            if (!(x >= .01f && x <= .49f && y >= .01f && y <= .49f && size >= 4 && size <= 64))
                throw new InvalidOperationException("Frame slices must be 0.01–0.49 and the corner size 4–64 UI units.");
            var inset = profile.customFrameBodyInset;
            var radius = profile.customFrameBodyRadius;
            if (!(inset.x >= 0 && inset.x < x && inset.y >= 0 && inset.y < y && radius >= 0 && radius <= 64))
                throw new InvalidOperationException("Body insets must be non-negative and smaller than their frame slices; body radius must be 0–64 UI units.");
            tokens["window-frame-texture"] = "url(\"project://database/" + path + "\")";
            tokens["window-frame-slice-x"] = x.ToString("0.#####", Invariant);
            tokens["window-frame-slice-y"] = y.ToString("0.#####", Invariant);
            tokens["window-frame-corner"] = size.ToString("0.#####", Invariant);
            tokens["window-body-inset-x"] = inset.x.ToString("0.#####", Invariant);
            tokens["window-body-inset-y"] = inset.y.ToString("0.#####", Invariant);
            tokens["window-body-radius"] = radius.ToString("0.#####", Invariant);
            return tokens;
        }
        private static Dictionary<string, string> DividerTokens(OddfolkAppearanceProfile profile)
        {
            if (!Enum.IsDefined(typeof(OddfolkDividerStyle), profile.dividerStyle))
                throw new InvalidOperationException("Choose a supported divider style.");
            var tokens = new Dictionary<string, string>();
            if (profile.dividerStyle == OddfolkDividerStyle.Original) return tokens;
            tokens["divider-style"] = ((int)profile.dividerStyle).ToString(Invariant);
            if (profile.dividerStyle != OddfolkDividerStyle.CustomTexture) return tokens;
            var path = AssetDatabase.GetAssetPath(profile.customDivider);
            if (profile.customDivider == null || string.IsNullOrEmpty(path)
                || !(path.StartsWith("Assets/", StringComparison.Ordinal) || path.StartsWith("Packages/", StringComparison.Ordinal))
                || path.IndexOfAny(new[] { '"', '\n', '\r', '#', '?', '\\' }) >= 0)
                throw new InvalidOperationException("Custom divider requires a saved Texture2D at a normal project asset path.");
            tokens["divider-texture"] = "url(\"project://database/" + path + "\")";
            return tokens;
        }
        private static void Palette(StringBuilder output, string selector, OddfolkThemeColors value, OddfolkThemeColors baseline,
            Dictionary<string, string> frameTokens, Dictionary<string, string> dividerTokens)
        {
            if (value == null) throw new InvalidOperationException("Every theme needs its color roles.");
            var tokens = new Dictionary<string, string>(frameTokens);
            foreach (var token in dividerTokens) tokens[token.Key] = token.Value;
            if (dividerTokens.Count > 0) tokens["divider-color"] = ColorValue(value.divider);
            Role(tokens, value.accent, baseline.accent, "accent", "selected-face", "range-fill", "progress-fill", "jewel", "tool-selection", "card-selection-edge", "hud-light", "painted-utility-ink");
            Role(tokens, value.accentHover, baseline.accentHover, "accent-hover", "selected-hover");
            Role(tokens, value.onAccent, baseline.onAccent, "on-accent", "on-selected");
            Role(tokens, value.text, baseline.text, "text", "button-text", "card-ink", "notice-ink", "hud-text");
            Role(tokens, value.muted, baseline.muted, "muted", "hud-muted", "scene-scrim-muted");
            Role(tokens, value.focus, baseline.focus, "focus", "notice-focus", "hud-focus");
            Role(tokens, value.panel, baseline.panel, "surface-panel", "panel-face", "hud-surface", "scene-scrim-surface", "notice-surface");
            Role(tokens, value.frame, baseline.frame, "material-edge", "panel-edge", "shape-edge", "primary-edge", "selected-edge", "toggle-edge");
            Role(tokens, value.artworkTint, baseline.artworkTint, "panel-art-tint");
            if (value.overrideControlNeutrals)
            {
                tokens["toggle-off"] = ColorValue(value.idleControl);
                tokens["rail-muted"] = ColorValue(value.mutedTrack);
                tokens["button-disabled"] = ColorValue(value.disabledControl);
                tokens["button-disabled-text"] = ColorValue(value.disabledInk);
                tokens["control-paper"] = ColorValue(value.controlPaper);
                tokens["thumb-edge"] = ColorValue(value.thumbEdge);
                tokens["subtle-button-hover"] = ColorValue(value.quietHover);
                tokens["surface-hover"] = ColorValue(value.quietHover);
                tokens["button-hover"] = ColorValue(value.quietHover);
            }
            if (Changed(value.accent, baseline.accent) || Changed(value.accentHover, baseline.accentHover)) tokens["amber-art"] = "0";
            if (Changed(value.panel, baseline.panel)) tokens["panel-art-enabled"] = "0";
            if (Changed(value.frame, baseline.frame)) tokens["profile-frame"] = "1";
            if (frameTokens.Count > 0) tokens["window-frame-color"] = ColorValue(value.frame);
            if (tokens.Count == 0) return;
            // Marker classes belong only to this root's own tree; no ancestor wildcard crosses nested scopes.
            Rule(output, selector, tokens);
            if (dividerTokens.Count > 0)
                output.Append(selector).Append(".divider-left, ").Append(selector).Append(".divider-center, ")
                    .Append(selector).Append(".divider-right { visibility: hidden; }\n");
            if (Changed(value.panel, baseline.panel))
            {
                var surfaces = SurfaceRule(selector);
                output.Append(surfaces).Append(" { background-image: none; background-color: var(--of-panel-face); }\n");
            }
            if (Changed(value.artworkTint, baseline.artworkTint))
                output.Append(SurfaceRule(selector)).Append(" { -unity-background-image-tint-color: var(--of-panel-art-tint); }\n");
            if (frameTokens.Count > 0)
                // The neutral body + separate frame are painted by the shared runtime owner.
                // No layout border is introduced, so changing the style cannot move content.
                output.Append(SurfaceRule(selector)).Append(" { background-image: none; background-color: transparent; border-width: 0; }\n");
            else if (Changed(value.frame, baseline.frame))
                output.Append(SurfaceRule(selector)).Append(" { border-width: 1px; border-color: var(--of-panel-edge); }\n");
        }
        private static string SurfaceRule(string selector) => selector + ".glass-backdrop-tint, " + selector + ".hud-reading-group, "
            + selector + ".hud-context, " + selector + ".notice-card, " + selector + ".expedition-map-caption";
        private static void Rule(StringBuilder output, string selector, Dictionary<string, string> values)
        {
            output.Append(selector).Append(" {\n");
            foreach (var pair in values) output.Append("    --of-").Append(pair.Key).Append(": ").Append(pair.Value).Append(";\n");
            output.Append("}\n");
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.UIElements;
using TextCoreFontAsset = UnityEngine.TextCore.Text.FontAsset;
using FontAtlasMode = UnityEngine.TextCore.Text.AtlasPopulationMode;

namespace OddfolkUI.Editor
{
    /// <summary>Read-only imported-asset and cloned-tree checks. Does not replace Play Mode or build verification.</summary>
    public static class OddfolkImportValidator
    {
        private const string Root = "Assets/Game/ThirdParty/OddfolkUI";
        private const string ResourcesRoot = Root + "/Resources/OddfolkUI/";

        [MenuItem("Tools/Oddfolk UI/Validate Imported Kit", priority = 20)]
        public static void ValidateImportedKit()
        {
            var problems = CollectProblems();
            if (problems.Length == 0)
                Debug.Log("Oddfolk imported-asset checks passed in Unity " + Application.unityVersion +
                    ". Checked required assets, six-locale catalogs, actual localized character repertoire, bundled font sources/roles/settings, cloned UXML names/types, scoped texture settings and metadata GUIDs. " +
                    "This does not certify rendering, fonts in a player, physical input, audio, Play Mode tests or a build. Complete the standalone README.md gates.");
            else foreach (var problem in problems) Debug.LogError("Oddfolk import validation: " + problem);
        }

        /// <summary>Use with -batchmode -quit -executeMethod. Throws on an incomplete import; never alters a scene or preferences.</summary>
        public static void ValidateForBatch()
        {
            var problems = CollectProblems();
            if (problems.Length > 0) throw new BuildFailedException(string.Join("\n", problems));
            Debug.Log("Oddfolk import checks passed in Unity " + Application.unityVersion + "; runtime/build gates remain separate.");
        }

        public static string[] CollectProblems()
        {
            var problems = new List<string>();
            if (!AssetDatabase.IsValidFolder(Root))
            {
                problems.Add("Keep the complete kit at Assets/Game/ThirdParty/OddfolkUI. Authored texture stylesheet references use that path.");
                return problems.ToArray();
            }
            RequireAsset<StyleSheet>("Oddfolk.uss", problems);
            RequireAsset<StyleSheet>("OddfolkComponents.uss", problems);
            RequireAsset<StyleSheet>("OddfolkExpedition.uss", problems);
            RequireAsset<ThemeStyleSheet>("OddfolkTheme.tss", problems);
            RequireAsset<StyleSheet>("OddfolkTypography.uss", problems);
            var localizedCharacters = CheckLocalization(problems);
            CheckTypography(problems, localizedCharacters);
            var palette = AssetDatabase.LoadAssetAtPath<OddfolkUISoundPalette>(Root + "/Audio/Oddfolk Gentle UI.asset");
            if (palette == null) problems.Add("Bundled UI sound palette failed to import.");
            else foreach (OddfolkUISoundCue cue in Enum.GetValues(typeof(OddfolkUISoundCue)))
                if (palette.GetClip(cue) == null) problems.Add("Bundled UI sound clip is missing: " + cue);
            var tree = RequireAsset<VisualTreeAsset>("Oddfolk.uxml", problems);
            if (tree != null)
            {
                try
                {
                    var clone = tree.CloneTree();
                    var source = XDocument.Load(ResourcesRoot + "Oddfolk.uxml");
                    var names = new HashSet<string>();
                    foreach (var node in source.Descendants())
                    {
                        var name = (string)node.Attribute("name");
                        if (string.IsNullOrEmpty(name)) continue;
                        if (!names.Add(name)) problems.Add("Duplicate authored UXML name: " + name);
                        if (clone.Q(name) == null) problems.Add("Imported tree is missing authored element: " + name);
                    }
                    if (clone.Q<VisualElement>("oddRoot") == null || clone.Q<ScrollView>("gameScreen") == null
                        || clone.Q<Slider>("volumeSlider") == null || clone.Q<RadioButtonGroup>("languageGroup") == null
                        || clone.Q<ProgressBar>("lightProgress") == null || clone.Q<Button>("modalCancelButton") == null)
                        problems.Add("An expected controller-facing UXML type is missing or has changed.");
                }
                catch (Exception exception) { problems.Add("Could not inspect cloned UXML: " + exception.Message); }
            }
            foreach (var name in new[] { "LastLightPastelScene", "LanternTool", "OldKeyTool", "SeedPouchTool", "MineralSatinGrain" })
            {
                if (RequireAsset<Texture2D>(name + ".png", problems) == null) continue;
                var importer = AssetImporter.GetAtPath(ResourcesRoot + name + ".png") as TextureImporter;
                if (importer == null) { problems.Add("Texture importer not available: " + name); continue; }
                var tool = name != "MineralSatinGrain" && name != "LastLightPastelScene";
                if (importer.textureShape != TextureImporterShape.Texture2D || importer.mipmapEnabled || importer.npotScale != TextureImporterNPOTScale.None
                    || importer.textureCompression != TextureImporterCompression.Uncompressed
                    || importer.wrapMode != (name == "MineralSatinGrain" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp)
                    || importer.alphaSource != (tool ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None))
                    problems.Add("Texture settings do not match OddfolkMaterialImport: " + name);
            }
            foreach (var entry in OddfolkExpeditionTextures.Entries)
            {
                if (RequireAsset<Texture2D>(entry.Key, problems) == null) continue;
                var importer = AssetImporter.GetAtPath(ResourcesRoot + entry.Key) as TextureImporter;
                if (importer == null) { problems.Add("Texture importer not available: " + entry.Key); continue; }
                if (importer.textureType != TextureImporterType.Default || importer.textureShape != TextureImporterShape.Texture2D || importer.mipmapEnabled
                    || importer.npotScale != TextureImporterNPOTScale.None || importer.maxTextureSize != 4096
                    || importer.textureCompression != TextureImporterCompression.Uncompressed
                    || importer.wrapMode != TextureWrapMode.Clamp || importer.filterMode != FilterMode.Bilinear
                    || !importer.sRGBTexture || importer.alphaIsTransparency != entry.Value
                    || importer.alphaSource != (entry.Value ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None))
                    problems.Add("Expedition texture settings do not match the manifest: " + entry.Key);
            }
            CheckAppearance(problems);
            CheckMetadata(problems);
            return problems.ToArray();
        }

        private static string CheckLocalization(List<string> problems)
        {
            var characters = string.Join("", OddfolkLocales.DisplayNames());
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var name in new[] { "Core", "Expedition", "Samples" })
            {
                var asset = RequireAsset<TextAsset>("Localization/" + name + ".json", problems);
                if (asset == null) continue;
                try
                {
                    var catalog = JsonUtility.FromJson<OddfolkLocalizationCatalog>(asset.text);
                    if (catalog == null || catalog.entries == null) { problems.Add("Localization requires an entries array: " + name); continue; }
                    foreach (var entry in catalog.entries)
                    {
                        if (entry == null || string.IsNullOrWhiteSpace(entry.key) || !keys.Add(entry.key))
                        { problems.Add("Empty or duplicate localization key in " + name); continue; }
                        if (entry.values == null || entry.values.Length != OddfolkLocales.Count || entry.values.Any(string.IsNullOrWhiteSpace))
                        { problems.Add("All six translations are required: " + entry.key); continue; }
                        var expected = Regex.Matches(entry.values[0], @"\{\d+[^{}]*\}").Cast<Match>().Select(match => match.Value).OrderBy(value => value).ToArray();
                        foreach (var text in entry.values)
                        {
                            if (text != text.Normalize()) problems.Add("Localization must use NFC: " + entry.key);
                            var actual = Regex.Matches(text, @"\{\d+[^{}]*\}").Cast<Match>().Select(match => match.Value).OrderBy(value => value).ToArray();
                            if (!expected.SequenceEqual(actual)) problems.Add("Localization placeholder mismatch: " + entry.key);
                            characters += text;
                        }
                    }
                }
                catch (Exception exception) { problems.Add("Invalid localization catalog " + name + ": " + exception.Message); }
            }
            return characters;
        }

        private static void CheckTypography(List<string> problems, string localizedCharacters)
        {
            var sourceNames = new[] { "GolosText-Regular", "GolosText-SemiBold", "Underdog-Regular" };
            var assetNames = new[] { "GolosText-Regular SDF", "GolosText-SemiBold SDF", "Underdog SDF" };
            const string repertoire = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzАБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя0123456789.,:;!?()[]%/+-—–«»“”'×";
            var fonts = new TextCoreFontAsset[3];
            for (var i = 0; i < sourceNames.Length; i++)
            {
                var source = RequireAsset<Font>(sourceNames[i] + ".ttf", problems);
                var importer = AssetImporter.GetAtPath(ResourcesRoot + sourceNames[i] + ".ttf") as TrueTypeFontImporter;
                if (importer == null || !importer.includeFontData)
                    problems.Add("Font must embed source data, without a system-font dependency: " + sourceNames[i]);
                fonts[i] = RequireAsset<TextCoreFontAsset>("Fonts/" + assetNames[i] + ".asset", problems);
                var font = fonts[i];
                if (font != null && (font.atlasPopulationMode != FontAtlasMode.Dynamic || font.sourceFontFile != source))
                    problems.Add("TextCore asset must be Dynamic and source-backed: " + assetNames[i]);
                if (font != null && (font.boldStyleWeight != 0 || font.boldStyleSpacing != 0 || font.italicStyleSlant != 0))
                    problems.Add("Synthetic bold/italic is disabled in the typography contract: " + assetNames[i]);
                if (source != null)
                    foreach (var character in (repertoire + localizedCharacters).Where(value => !char.IsWhiteSpace(value)).Distinct())
                        if (!source.HasCharacter(character))
                            problems.Add(sourceNames[i] + " lacks required character U+" + ((int)character).ToString("X4"));
            }
            for (var face = 0; face < fonts.Length; face++)
            {
                var font = fonts[face];
                if (font == null) continue;
                if (font.fallbackFontAssetTable != null && font.fallbackFontAssetTable.Count != 0)
                    problems.Add("Bundled faces must not add per-face fallback links: " + font.name);
                var weights = font.fontWeightTable;
                if (weights == null || weights.Length <= 6)
                {
                    problems.Add("Font weight table is incomplete: " + font.name);
                    continue;
                }
                for (var weight = 0; weight < weights.Length; weight++)
                {
                    // Regular is the family root; the real SemiBold and display face are leaves.
                    // Self-links and reverse links would make Unity discard the native mapping.
                    var expected = face == 0 && weight == 6 ? fonts[1] : null;
                    if (weights[weight].regularTypeface != expected || weights[weight].italicTypeface != null)
                        problems.Add("Only Golos Regular -> genuine SemiBold (600) is allowed; keep all other weight links empty: "
                            + font.name + " at weight " + weight * 100);
                }
            }
            var settings = RequireAsset<PanelTextSettings>("Fonts/Oddfolk Text Settings.asset", problems);
            CheckTextSettings(settings, fonts[0], "shared resource", problems);
            foreach (var scene in new[] { "Demo", "Components", "Expedition" })
            {
                var folder = Root + "/Generated/" + scene + "/";
                var prepared = AssetDatabase.LoadAssetAtPath<PanelTextSettings>(folder + "Oddfolk Text Settings.asset");
                CheckTextSettings(prepared, fonts[0], scene, problems);
                var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(folder + "Oddfolk Panel Settings.asset");
                if (panel == null || panel.textSettings != prepared)
                    problems.Add("Prepared panel must reference its text settings: " + scene);
                if (AssetDatabase.LoadAssetAtPath<StyleSheet>(folder + "OddfolkFont.uss") == null)
                    problems.Add("Prepared typography stylesheet failed to import: " + scene);
            }
            foreach (var notice in new[] { "OFL-GolosText.txt", "OFL-Underdog.txt" })
                if (!File.Exists(ResourcesRoot + notice)) problems.Add("Missing exact font notice: " + notice);
        }

        private static void CheckTextSettings(PanelTextSettings settings, TextCoreFontAsset body, string label, List<string> problems)
        {
            if (settings == null) { problems.Add("Missing PanelTextSettings: " + label); return; }
            var serialized = new SerializedObject(settings);
            var defaultFont = serialized.FindProperty("m_DefaultFontAsset");
            if (body == null || defaultFont == null || defaultFont.objectReferenceValue != body
                || settings.fallbackFontAssets == null || settings.fallbackFontAssets.Count != 1
                || settings.fallbackFontAssets[0] != body)
                problems.Add("Default and only panel fallback must be bundled Golos Text Regular: " + label);
        }

        private static T RequireAsset<T>(string filename, List<string> problems) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(ResourcesRoot + filename);
            if (asset == null) problems.Add("Missing or unimported " + typeof(T).Name + ": " + filename);
            return asset;
        }
        private static void CheckAppearance(List<string> problems)
        {
            var profile = AssetDatabase.LoadAssetAtPath<OddfolkAppearanceProfile>(Root + "/Appearance/Oddfolk Default Appearance.asset");
            if (profile == null) { problems.Add("Bundled appearance profile is missing."); return; }
            if (profile.titleBackground == null || profile.settingsBackground == null || profile.hudBackground == null)
                problems.Add("Bundled appearance backgrounds are missing.");
            if (profile.bodyFont == null || profile.strongFont == null || profile.displayFont == null || profile.soundPalette == null)
                problems.Add("Bundled appearance font/sound references are incomplete.");
            if (profile.GeneratedStyle != null) problems.Add("Vendor default must retain the authored stylesheet cascade without generated overrides.");
        }

        private static void CheckMetadata(List<string> problems)
        {
            var paths = Directory.GetDirectories(Root, "*", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(Root, "*", SearchOption.AllDirectories).Where(path => !path.EndsWith(".meta", StringComparison.Ordinal)))
                .Concat(new[] { Root });
            var guids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in paths)
            {
                var metadata = path + ".meta";
                if (!File.Exists(metadata)) { problems.Add("Missing metadata: " + metadata); continue; }
                var match = Regex.Match(File.ReadAllText(metadata), @"(?m)^guid:\s*([0-9a-fA-F]{32})\s*$");
                if (!match.Success) problems.Add("Invalid GUID: " + metadata);
                else if (!guids.Add(match.Groups[1].Value)) problems.Add("Duplicate kit GUID: " + metadata);
            }
        }
    }
}

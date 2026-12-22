using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace OddfolkUI.Editor
{
    /// <summary>Recreates source-backed TextCore assets from the bundled, pinned TTFs.</summary>
    public static class OddfolkTypographyBuilder
    {
        private const string ResourcesRoot = "Assets/Game/ThirdParty/OddfolkUI/Resources/OddfolkUI/";
        private static readonly string[] SourceNames = { "GolosText-Regular", "GolosText-SemiBold", "Underdog-Regular" };
        private static readonly string[] AssetNames = { "GolosText-Regular SDF", "GolosText-SemiBold SDF", "Underdog SDF" };

        [MenuItem("Tools/Oddfolk UI/Rebuild Bundled Typography", priority = 19)]
        public static void RebuildBundledTypography()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Oddfolk typography", "Exit Play Mode before rebuilding font assets.", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("Rebuild bundled typography?",
                "Regenerate the three bundled TextCore assets from their local TTFs. Main font GUIDs are retained; atlas/material sub-assets are replaced. Custom atlas/material references may need reassignment. No source TTF or scene is replaced.", "Rebuild", "Cancel")) return;
            RebuildForBatch();
        }

        /// <summary>Explicit native regeneration gate; suitable for -executeMethod. Never downloads fonts.</summary>
        public static void RebuildForBatch()
        {
            EnsureAssets(ResourcesRoot, true);
            Debug.Log("Oddfolk bundled typography regenerated from local Golos Text 400/600 and Underdog 400. Run imported-kit, layout, Player and clean-import checks separately.");
        }

        internal static FontAsset[] EnsureAssets(string resourcesRoot, bool rebuild = false)
        {
            var fontFolder = resourcesRoot + "Fonts";
            if (!AssetDatabase.IsValidFolder(fontFolder))
            {
                if (!AssetDatabase.IsValidFolder(resourcesRoot.TrimEnd('/')))
                    throw new InvalidOperationException("Keep Oddfolk fonts under Resources/OddfolkUI.");
                AssetDatabase.CreateFolder(resourcesRoot.TrimEnd('/'), "Fonts");
            }
            // Validate all source files before changing any existing asset.
            var sources = new Font[SourceNames.Length];
            for (var i = 0; i < sources.Length; i++)
            {
                var path = resourcesRoot + SourceNames[i] + ".ttf";
                sources[i] = AssetDatabase.LoadAssetAtPath<Font>(path);
                var importer = AssetImporter.GetAtPath(path) as TrueTypeFontImporter;
                if (sources[i] == null || importer == null || !importer.includeFontData)
                    throw new InvalidOperationException("Missing source-backed font: " + path + ". Keep Include Font Data enabled; system-font substitution is not supported.");
            }
            var assets = new FontAsset[sources.Length];
            for (var i = 0; i < sources.Length; i++)
            {
                var path = fontFolder + "/" + AssetNames[i] + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<FontAsset>(path);
                if (existing == null && File.Exists(path))
                    throw new InvalidOperationException("Font asset exists but could not be imported: " + path + ". Check Unity's Console before regenerating it.");
                if (rebuild || existing == null)
                    existing = CreateOrReplaceAsset(sources[i], AssetNames[i], path, existing);
                if (existing.atlasPopulationMode != AtlasPopulationMode.Dynamic || existing.sourceFontFile != sources[i])
                    throw new InvalidOperationException("Font asset must be Dynamic and reference its bundled TTF: " + path);
                assets[i] = existing;
            }
            // Each face uses its own outlines by default; no synthetic bold or italic.
            foreach (var asset in assets)
            {
                asset.regularStyleWeight = 0;
                asset.boldStyleWeight = 0;
                asset.boldStyleSpacing = 0;
                asset.italicStyleSlant = 0;
                if (asset.material != null)
                {
                    asset.material.SetFloat("_WeightBold", 0);
                    EditorUtility.SetDirty(asset.material);
                }
                asset.fallbackFontAssetTable = new List<FontAsset>();
                Array.Clear(asset.fontWeightTable, 0, asset.fontWeightTable.Length);
                var serialized = new SerializedObject(asset);
                var clearOnBuild = serialized.FindProperty("m_ClearDynamicDataOnBuild");
                if (clearOnBuild != null) clearOnBuild.boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
            // A family root may resolve the genuine 600 face, but the leaf must not link
            // back or to itself: native TextCore rejects cyclic weight fallback graphs.
            // USS assigns SemiBold directly to emphasis roles and Underdog to headings.
            assets[0].fontWeightTable[6].regularTypeface = assets[1];
            EditorUtility.SetDirty(assets[0]);
            var settingsPath = fontFolder + "/Oddfolk Text Settings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<PanelTextSettings>(settingsPath);
            if (settings == null)
            {
                if (File.Exists(settingsPath)) throw new InvalidOperationException("Could not import " + settingsPath);
                settings = ScriptableObject.CreateInstance<PanelTextSettings>();
                settings.name = "Oddfolk Text Settings";
                AssetDatabase.CreateAsset(settings, settingsPath);
            }
            ConfigureTextSettings(settings, assets[0]);
            // Each main font owns its material/atlas sub-assets in the same file.
            // Never flush unsaved changes in another asset while normalizing typography.
            foreach (var asset in assets) AssetDatabase.SaveAssetIfDirty(asset);
            AssetDatabase.SaveAssetIfDirty(settings);
            return assets;
        }

        internal static void ConfigureTextSettings(PanelTextSettings settings, FontAsset body)
        {
            settings.fallbackFontAssets = new List<FontAsset> { body };
            // Unity 6000.5 serializes the default font as a protected TextSettings field.
            // Use the stable serialized property rather than an unavailable public setter.
            var serialized = new SerializedObject(settings);
            serialized.FindProperty("m_DefaultFontAsset").objectReferenceValue = body;
            serialized.FindProperty("m_DefaultFontAssetPath").stringValue = "OddfolkUI/Fonts/";
            serialized.FindProperty("m_MissingCharacterUnicode").intValue = '?';
            serialized.FindProperty("m_EnableEmojiSupport").boolValue = false;
            serialized.FindProperty("m_DisplayWarnings").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        private static FontAsset CreateOrReplaceAsset(Font source, string name, string path, FontAsset existing)
        {
            // ATG uses a Dynamic, source-backed face. This is not Dynamic OS.
            var generated = FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA,
                1024, 1024, AtlasPopulationMode.Dynamic, true);
            if (generated == null || generated.atlasPopulationMode != AtlasPopulationMode.Dynamic || generated.sourceFontFile != source)
            {
                if (generated != null) UnityEngine.Object.DestroyImmediate(generated);
                throw new InvalidOperationException("Could not generate bundled font " + name + ". Check Include Font Data and the Console.");
            }
            generated.name = name;
            var material = generated.material;
            var atlases = generated.atlasTextures;
            if (existing == null)
            {
                existing = generated;
                AssetDatabase.CreateAsset(existing, path);
            }
            else
            {
                // Keep the existing main object's local ID and .meta GUID.
                foreach (var child in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (child != existing && (child is Material || child is Texture2D))
                        UnityEngine.Object.DestroyImmediate(child, true);
                EditorUtility.CopySerialized(generated, existing);
                // FontAsset.OnDestroy owns and destroys its material/atlas array.
                // Transfer ownership before disposing the temporary main object.
                generated.atlasTextures = Array.Empty<Texture2D>();
                generated.material = null;
                UnityEngine.Object.DestroyImmediate(generated);
            }
            if (material != null) AssetDatabase.AddObjectToAsset(material, existing);
            foreach (var atlas in atlases)
                if (atlas != null) AssetDatabase.AddObjectToAsset(atlas, existing);
            // CopySerialized does not rebuild the retained object's nonserialized lookup caches.
            existing.ReadFontAssetDefinition();
            EditorUtility.SetDirty(existing);
            return existing;
        }
    }
}

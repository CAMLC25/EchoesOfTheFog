using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace OddfolkUI.Editor
{
    /// <summary>Creates a new demo scene and font/panel assets without replacing existing assets.</summary>
    public static class OddfolkSceneBuilder
    {
        [MenuItem("Tools/Oddfolk UI/Create Demo Scene", priority = 10)]
        public static void CreateDemoScene() => CreateScene(false);

        [MenuItem("Tools/Oddfolk UI/Create Component Showcase", priority = 11)]
        public static void CreateComponentShowcase() => CreateScene(true);

        [MenuItem("Tools/Oddfolk UI/Create Expedition Demo", priority = 12)]
        public static void CreateExpeditionDemo() => CreateScene(false, true);

        private static void CreateScene(bool showcase, bool expedition = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Oddfolk UI", "Exit Play Mode before generating a scene.", "OK");
                return;
            }
            var packageRoot = LocatePackageRoot();
            if (packageRoot == null) return;
            var resourceRoot = packageRoot + "/Resources/OddfolkUI/";
            var template = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(resourceRoot + "Oddfolk.uxml");
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(resourceRoot + "OddfolkTheme.tss");
            var typography = AssetDatabase.LoadAssetAtPath<StyleSheet>(resourceRoot + "OddfolkTypography.uss");
            if (template == null || theme == null || typography == null)
            {
                EditorUtility.DisplayDialog("Oddfolk UI: missing source", "Keep the complete OddfolkUI folder together. Oddfolk.uxml, OddfolkTheme.tss and OddfolkTypography.uss must be imported under Resources/OddfolkUI. Check the Console for import errors.", "OK");
                return;
            }
            // Scene-save paths can flush unrelated dirty assets in the pinned Editor.
            // Refuse before the dialog and recheck after its callbacks; never clear user dirty flags.
            if (!OddfolkEditorAssetSafety.RequireCleanPersistentAssets("creating a scene")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!OddfolkEditorAssetSafety.RequireCleanPersistentAssets("creating a scene")) return;

            // Every run gets a fresh sibling folder; no existing source/generated asset is overwritten.
            var generatedRoot = packageRoot + "/Generated";
            EnsureFolder(generatedRoot);
            var runFolder = AssetDatabase.GenerateUniqueAssetPath(generatedRoot + (expedition ? "/Expedition" : showcase ? "/Components" : "/Demo"));
            EnsureFolder(runFolder);
            // Shared source-backed assets keep independent scopes and native popups on the same typography.
            var fonts = OddfolkTypographyBuilder.EnsureAssets(resourceRoot);
            var textSettings = ScriptableObject.CreateInstance<PanelTextSettings>();
            textSettings.name = "Oddfolk Text Settings";
            OddfolkTypographyBuilder.ConfigureTextSettings(textSettings, fonts[0]);
            AssetDatabase.CreateAsset(textSettings, runFolder + "/Oddfolk Text Settings.asset");
            var panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            panelSettings.name = "Oddfolk Panel Settings";
            panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panelSettings.referenceResolution = new Vector2Int(1280, 800);
            panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panelSettings.match = 0.5f;
            panelSettings.themeStyleSheet = theme;
            panelSettings.textSettings = textSettings;
            AssetDatabase.CreateAsset(panelSettings, runFolder + "/Oddfolk Panel Settings.asset");

            // The shared USS binds the complete font pair, including native popup text.
            // The path is generated from actual imported assets, not hard-coded package assumptions.
            var fontStylePath = runFolder + "/OddfolkFont.uss";
            File.WriteAllText(fontStylePath, "@import url(\"project://database/" + resourceRoot + "OddfolkTypography.uss\");\n");
            AssetDatabase.ImportAsset(fontStylePath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.SaveAssetIfDirty(textSettings);
            AssetDatabase.SaveAssetIfDirty(panelSettings);
            if (!OddfolkEditorAssetSafety.RequireCleanPersistentAssets("creating a scene")) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene can unload assets. Resolve saved assets after that transition;
            // references held from generation can otherwise serialize as null.
            panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(runFolder + "/Oddfolk Panel Settings.asset");
            var fontStyle = AssetDatabase.LoadAssetAtPath<StyleSheet>(fontStylePath);
            template = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(resourceRoot + "Oddfolk.uxml");
            if (panelSettings == null || fontStyle == null || template == null)
                throw new InvalidOperationException("The generated panel, font stylesheet or UI template failed to reload.");
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(25, 28, 36, 255);
            camera.orthographic = true;
            cameraObject.transform.position = new Vector3(0, 0, -10);

            var uiObject = new GameObject("Oddfolk UI");
            uiObject.SetActive(false);
            var document = uiObject.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;
            if (!showcase && !expedition) document.visualTreeAsset = template;
            var fontLoader = uiObject.AddComponent<OddfolkFontStyle>();
            var serializedFontLoader = new SerializedObject(fontLoader);
            serializedFontLoader.FindProperty("fontStyle").objectReferenceValue = fontStyle;
            serializedFontLoader.ApplyModifiedPropertiesWithoutUndo();
            if (expedition) uiObject.AddComponent<OddfolkExpeditionDemo>();
            else if (showcase) uiObject.AddComponent<OddfolkComponentShowcase>();
            else
            {
                uiObject.AddComponent<OddfolkUIController>();
                uiObject.AddComponent<OddfolkDemoDriver>();
            }
            var sounds = uiObject.AddComponent<OddfolkUISounds>();
            sounds.Palette = AssetDatabase.LoadAssetAtPath<OddfolkUISoundPalette>(packageRoot + "/Audio/Oddfolk Gentle UI.asset");
            if (sounds.Palette == null) Debug.LogWarning("Oddfolk demo audio palette is missing. Assign your own palette on OddfolkUISounds; UI remains usable.");
            uiObject.SetActive(true);
            EditorUtility.SetDirty(document);
            EditorUtility.SetDirty(fontLoader);
            var scenePath = runFolder + (expedition ? "/Oddfolk Expedition.unity" : showcase ? "/Oddfolk Components.unity" : "/Oddfolk Demo.unity");
            // NewScene, imports and user Editor callbacks may have introduced new dirty assets.
            if (!OddfolkEditorAssetSafety.RequireCleanPersistentAssets("saving the generated scene")) return;
            if (!EditorSceneManager.SaveScene(scene, scenePath))
                throw new IOException("Unity could not save the generated scene: " + scenePath);
            Selection.activeGameObject = uiObject;
            Debug.Log("Oddfolk scene created at " + scenePath + ". Press Play, then complete the standalone README.md runtime checks before release. Build Settings were not changed.");
        }

        private static string LocatePackageRoot()
        {
            var matches = AssetDatabase.FindAssets("OddfolkSceneBuilder t:MonoScript")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith("/Editor/OddfolkSceneBuilder.cs", StringComparison.Ordinal))
                .ToArray();
            if (matches.Length != 1)
            {
                EditorUtility.DisplayDialog("Oddfolk UI", "Expected one OddfolkSceneBuilder.cs. Remove duplicate kit copies or reimport the package.", "OK");
                return null;
            }
            return matches[0].Substring(0, matches[0].Length - "/Editor/OddfolkSceneBuilder.cs".Length);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            var name = Path.GetFileName(path);
            if (string.IsNullOrEmpty(parent)) throw new InvalidOperationException("Invalid Unity asset folder: " + path);
            EnsureFolder(parent);
            var guid = AssetDatabase.CreateFolder(parent, name);
            if (string.IsNullOrEmpty(guid)) throw new IOException("Could not create Unity asset folder: " + path);
        }
    }
}

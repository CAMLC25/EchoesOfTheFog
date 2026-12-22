using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace OddfolkUI.Samples.Editor
{
    /// <summary>Creates minimal native scenes outside the vendor folder. Never edits Build Settings or existing user assets.</summary>
    public static class OddfolkAgentSampleBuilder
    {
        public const string OutputRoot = "Assets/OddfolkUserSamples/AgentScreens";
        [MenuItem("Tools/Oddfolk UI/Agent Samples/Open Quest Journal", priority = 30)]
        public static void OpenJournal() => Open(OddfolkAgentSampleScreen.Journal);
        [MenuItem("Tools/Oddfolk UI/Agent Samples/Open Shop", priority = 31)]
        public static void OpenShop() => Open(OddfolkAgentSampleScreen.Shop);
        [MenuItem("Tools/Oddfolk UI/Agent Samples/Open Abandon Confirmation", priority = 32)]
        public static void OpenAbandonConfirmation() => Open(OddfolkAgentSampleScreen.AbandonConfirmation);
        [MenuItem("Tools/Oddfolk UI/Agent Samples/Generate All", priority = 33)]
        public static void GenerateAll() => GenerateScreens(OutputRoot, new[]
        { OddfolkAgentSampleScreen.Journal, OddfolkAgentSampleScreen.Shop, OddfolkAgentSampleScreen.AbandonConfirmation });

        private static string ScenePath(string root, OddfolkAgentSampleScreen screen) => root + "/" + screen + "/Oddfolk " + screen + ".unity";
        private static string PanelPath(string root, OddfolkAgentSampleScreen screen) => root + "/" + screen + "/Oddfolk Sample Panel.asset";
        private static void Open(OddfolkAgentSampleScreen screen)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Warn("Exit Play Mode before opening an Agent Sample."); return; }
            // Even a scene-save dialog can flush unrelated assets on the pinned Editor.
            // The user must resolve asset changes explicitly, before any scene-saving path.
            if (!RequireCleanPersistentAssets()) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!GenerateScreens(OutputRoot, new[] { screen })) return;
            EditorSceneManager.OpenScene(ScenePath(OutputRoot, screen));
        }

        // The output-root argument keeps the complete menu code path testable in an isolated fixture folder.
        // Existing scenes are a read-only no-op; an occupied panel without its scene is deliberately not adopted.
        private static bool GenerateScreens(string outputRoot, OddfolkAgentSampleScreen[] screens)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Warn("Exit Play Mode before generating samples.");
            var pending = new List<OddfolkAgentSampleScreen>();
            foreach (var screen in screens)
            {
                var scenePath = ScenePath(outputRoot, screen);
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null) continue;
                if (!RequireVacant(scenePath) || !RequireVacant(PanelPath(outputRoot, screen)) || !CheckFolders(outputRoot + "/" + screen)) return false;
                pending.Add(screen);
            }
            if (pending.Count == 0) return true;
            // Unity refuses additive NewScene while any loaded scene has no saved path, including an empty scene.
            // Check before creating folders/assets; never save, discard, or replace the user's current scene here.
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var openScene = SceneManager.GetSceneAt(i);
                if (openScene.isLoaded && string.IsNullOrEmpty(openScene.path))
                    return Warn("Save or close every untitled scene before generating Agent Samples, then run the command again. No samples were generated.");
            }
            // SaveScene can implicitly flush every loaded dirty persistent asset in Unity 6000.5.8f1.
            // Refuse before folder creation rather than saving, clearing dirty flags, or rolling back user work.
            if (!RequireCleanPersistentAssets()) return false;
            var theme = Resources.Load<ThemeStyleSheet>("OddfolkUI/OddfolkTheme");
            var fonts = Resources.Load<PanelTextSettings>("OddfolkUI/Fonts/Oddfolk Text Settings");
            var typography = Resources.Load<StyleSheet>("OddfolkUI/OddfolkTypography");
            if (theme == null || fonts == null || typography == null)
                return Warn("Import the complete Oddfolk theme and bundled fonts before generating samples.");
            foreach (var screen in pending)
                if (!GenerateNewScene(outputRoot, screen, theme, fonts, typography)) return false;
            return true;
        }

        private static bool GenerateNewScene(string root, OddfolkAgentSampleScreen screen,
            ThemeStyleSheet theme, PanelTextSettings fonts, StyleSheet typography)
        {
            var scenePath = ScenePath(root, screen);
            var panelPath = PanelPath(root, screen);
            // Recheck immediately before each write in case an Editor callback occupied a target after preflight.
            if (!RequireVacant(scenePath) || !RequireVacant(panelPath) || !CheckFolders(root + "/" + screen)) return false;
            // Resource/import/editor callbacks can have dirtied an asset since the first preflight.
            if (!RequireCleanPersistentAssets()) return false;
            EnsureFolder(root + "/" + screen);
            // Additive generation keeps the user's current scene and build list intact.
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                if (!RequireVacant(panelPath) || !RequireCleanPersistentAssets()) return false;
                var panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; panel.referenceResolution = new Vector2Int(1280, 800);
                panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; panel.match = .5f;
                panel.themeStyleSheet = theme; panel.textSettings = fonts;
                AssetDatabase.CreateAsset(panel, panelPath);
                AssetDatabase.SaveAssetIfDirty(panel);
                var go = new GameObject("Oddfolk " + screen + " Sample"); go.SetActive(false); SceneManager.MoveGameObjectToScene(go, scene);
                go.AddComponent<UIDocument>().panelSettings = panel;
                var font = new SerializedObject(go.AddComponent<OddfolkFontStyle>());
                font.FindProperty("fontStyle").objectReferenceValue = typography; font.ApplyModifiedPropertiesWithoutUndo();
                var host = new SerializedObject(go.AddComponent<OddfolkAgentSampleHost>());
                host.FindProperty("startScreen").enumValueIndex = (int)screen; host.ApplyModifiedPropertiesWithoutUndo();
                var sounds = go.AddComponent<OddfolkUISounds>(); sounds.UseControllerVolume = false;
                foreach (var guid in AssetDatabase.FindAssets("Oddfolk Gentle UI t:OddfolkUISoundPalette"))
                { sounds.Palette = AssetDatabase.LoadAssetAtPath<OddfolkUISoundPalette>(AssetDatabase.GUIDToAssetPath(guid)); break; }
                var cameraObject = new GameObject("Sample Camera", typeof(Camera), typeof(AudioListener)); SceneManager.MoveGameObjectToScene(cameraObject, scene);
                var camera = cameraObject.GetComponent<Camera>(); camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color32(25, 28, 36, 255);
                camera.orthographic = true; cameraObject.transform.position = new Vector3(0, 0, -10);
                go.SetActive(true);
                if (!RequireVacant(scenePath) || !RequireCleanPersistentAssets()) return false;
                if (!EditorSceneManager.SaveScene(scene, scenePath)) throw new IOException("Could not save " + scenePath);
            }
            finally { EditorSceneManager.CloseScene(scene, true); if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous); }
            Debug.Log("Created " + scenePath + ". Runtime and visual acceptance still require Play Mode checks.");
            return true;
        }

        private static bool RequireCleanPersistentAssets()
        {
            // Scan all loaded types, including hidden native sub-assets. Import products can be
            // persistent and dirty without containing a saveable user edit (for example TTF atlases).
            // Never clean or save excluded objects; simply distinguish their source ownership.
            foreach (var asset in Resources.FindObjectsOfTypeAll<UnityEngine.Object>())
            {
                if (!IsDirtySaveableUserAsset(asset)) continue;
                var path = AssetDatabase.GetAssetPath(asset);
                var location = string.IsNullOrEmpty(path) ? asset.name + " (" + asset.GetType().Name + ")" : path;
                return Warn("Unsaved asset changes were found: " + location
                    + ". Save or discard those asset changes yourself before generating or opening Agent Samples, then retry."
                    + " The command will not save or revert them.");
            }
            return true;
        }

        // Classify by the source file, not the object's runtime type or just an Assets/ prefix.
        // An imported TTF's Texture/Material is an import product; a Texture/Material embedded in
        // a native .asset is user-owned serialized data, even when hidden or a sub-asset.
        private static bool IsDirtySaveableUserAsset(UnityEngine.Object asset)
        {
            if (asset == null || !EditorUtility.IsPersistent(asset) || !EditorUtility.IsDirty(asset)) return false;
            var path = AssetDatabase.GetAssetPath(asset);
            if (string.IsNullOrEmpty(path) || !(path.StartsWith("Assets/", StringComparison.Ordinal)
                || path.StartsWith("Packages/", StringComparison.Ordinal))) return false;
            // Importer settings are real edits to source metadata, not the generated import result.
            if (asset is AssetImporter) return true;
            var source = AssetDatabase.LoadMainAssetAtPath(path);
            if (source == null) return true; // Unknown project-backed state: refuse conservatively.
            // Prefabs are serialized user content but are not classified as native assets by Unity.
            return AssetDatabase.IsNativeAsset(source)
                || (PrefabUtility.IsPartOfPrefabAsset(source) && !PrefabUtility.IsPartOfModelPrefab(source));
        }

        private static bool Warn(string message) { Debug.LogWarning("Oddfolk Agent Samples: " + message); return false; }
        private static string AbsolutePath(string path) => Path.Combine(Path.GetDirectoryName(Application.dataPath), path);
        private static bool IsOccupied(string path)
        {
            var absolute = AbsolutePath(path);
            // Untyped lookup and physical checks cover different asset types, unimported files, directories,
            // and orphan metadata. A null typed lookup never grants permission to overwrite anything.
            return File.Exists(absolute) || Directory.Exists(absolute) || File.Exists(absolute + ".meta") || Directory.Exists(absolute + ".meta")
                || AssetDatabase.LoadMainAssetAtPath(path) != null || !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets));
        }
        private static bool RequireVacant(string path) => !IsOccupied(path)
            || Warn("The output path is already occupied: " + path + ". Existing files and metadata were left unchanged. Move your own file only if you want to free this path, then retry.");
        private static bool CheckFolders(string path)
        {
            while (!AssetDatabase.IsValidFolder(path))
            {
                if (!RequireVacant(path)) return false;
                path = Path.GetDirectoryName(path)?.Replace('\\', '/');
                if (string.IsNullOrEmpty(path)) return Warn("The sample output must be inside the project's Assets folder.");
            }
            return true;
        }
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            // CheckFolders has checked the whole chain before any write; retain the local guard too.
            if (IsOccupied(path)) throw new IOException("Cannot replace the occupied output folder " + path);
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/'); EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, Path.GetFileName(path)))) throw new IOException("Cannot create " + path);
        }
    }
}

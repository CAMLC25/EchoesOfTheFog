using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OddfolkUI.Editor
{
    /// <summary>Explicit local setup only. No launch-on-import, network, Build Settings, audio or preference writes.</summary>
    public sealed class OddfolkStartHere : EditorWindow
    {
        private const string Root = "Assets/Game/ThirdParty/OddfolkUI/";
        private const string DefaultProfile = Root + "Appearance/Oddfolk Default Appearance.asset";
        private OddfolkAppearanceProfile _profile;
        private Vector2 _scroll;
        private string[] _problems;
        private bool _checked;

        [MenuItem("Tools/Oddfolk UI/Start Here / Setup", priority = 0)]
        public static void ShowWindow()
        {
            var window = GetWindow<OddfolkStartHere>("Oddfolk · Start Here");
            window.minSize = new Vector2(390, 450);
            window.Show();
        }
        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            GUILayout.Label("Oddfolk UI · Start Here / Setup", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Use a sample copy for your game. Setup is local and explicit; it does not alter Build Settings or player preferences.", MessageType.Info);
            GUILayout.Label("1 · Check import", EditorStyles.boldLabel);
            if (GUILayout.Button("Validate imported kit"))
            {
                _problems = OddfolkImportValidator.CollectProblems();
                if (AssetDatabase.LoadAssetAtPath<OddfolkAppearanceProfile>(DefaultProfile) == null)
                    ArrayUtility.Add(ref _problems, "Default appearance profile is missing.");
                _checked = true;
            }
            if (_checked)
            {
                EditorGUILayout.HelpBox(_problems.Length == 0 ? "Imported-resource checks passed. Play Mode, build, visual and physical-input checks are still separate."
                    : string.Join("\n", _problems), _problems.Length == 0 ? MessageType.Info : MessageType.Error);
            }
            GUILayout.Label("2 · Open a prepared example", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Demo · menus, settings and HUD")) OddfolkSamples.OpenDemo();
                if (GUILayout.Button("Component Showcase · native controls")) OddfolkSamples.OpenComponents();
                if (GUILayout.Button("Expedition · inventory, map and dialogue")) OddfolkSamples.OpenExpedition();
                if (GUILayout.Button("Save editable copy of current scene…")) CopyScene();
            }
            GUILayout.Label("3 · Your background, colors and sounds", EditorStyles.boldLabel);
            if (GUILayout.Button("Create personal appearance profile…")) CreateProfile();
            _profile = (OddfolkAppearanceProfile)EditorGUILayout.ObjectField("Your profile", _profile, typeof(OddfolkAppearanceProfile), false);
            using (new EditorGUI.DisabledScope(_profile == null))
            {
                if (GUILayout.Button("Select profile in Inspector")) { Selection.activeObject = _profile; EditorGUIUtility.PingObject(_profile); }
                if (GUILayout.Button("Build profile stylesheet")) Run(() => OddfolkAppearanceBuilder.Build(_profile));
                if (GUILayout.Button("Copy sound palette beside profile")) Run(CopySounds);
                if (GUILayout.Button("Assign profile to selected UI host")) Run(AssignProfile);
            }
            EditorGUILayout.HelpBox("Select your copied scene's UI GameObject, then assign the profile. Edit its images and per-theme roles in Inspector; build after color/font changes. Restart Play Mode to reload. Keep High Contrast and long text in your review.", MessageType.None);
            GUILayout.Label("4 · Connect your game", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Disable OddfolkDemoDriver. Wire StartRequested / ContinueRequested / ReturnToTitleRequested / QuitRequested on OddfolkUIController. Call ShowGame only after your game confirms success. Turn off Manages Time Scale when your game owns pause; leave Manages Master Audio off when a mixer owns it.", MessageType.None);
            GUILayout.Label("Local buyer guides", EditorStyles.boldLabel);
            if (GUILayout.Button("English quick start")) OpenDocument("README.md");
            if (GUILayout.Button("Русское руководство")) OpenDocument("START-HERE-RU.md");
            if (GUILayout.Button("Appearance and integration reference")) OpenDocument("APPEARANCE.md");
            GUILayout.Label("Optional adapter examples", EditorStyles.boldLabel);
            if (GUILayout.Button("Quest Journal")) OpenAgent("Open Quest Journal");
            if (GUILayout.Button("Shop (demonstration data)")) OpenAgent("Open Shop");
            if (GUILayout.Button("Abandon Confirmation")) OpenAgent("Open Abandon Confirmation");
            EditorGUILayout.EndScrollView();
        }
        private static void Run(Action action)
        {
            try { action(); }
            catch (Exception error) { Debug.LogException(error); EditorUtility.DisplayDialog("Oddfolk setup", error.Message, "OK"); }
        }
        private static void OpenDocument(string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(Root + "Documentation/" + name);
            if (asset != null) AssetDatabase.OpenAsset(asset);
            else EditorUtility.DisplayDialog("Oddfolk setup", "Local document is missing: " + name, "OK");
        }
        private static void OpenAgent(string name)
        {
            if (!EditorApplication.ExecuteMenuItem("Tools/Oddfolk UI/Agent Samples/" + name))
                EditorUtility.DisplayDialog("Oddfolk setup", "Import the optional Samples/AgentScreens folder to use this source example.", "OK");
        }
        private static void EnsureUserFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/OddfolkUser")) AssetDatabase.CreateFolder("Assets", "OddfolkUser");
        }
        private void CreateProfile()
        {
            EnsureUserFolder();
            var path = EditorUtility.SaveFilePanelInProject("Your appearance profile", "My Oddfolk Appearance", "asset", "Keep your profile outside Assets/Game/ThirdParty/OddfolkUI.", "Assets/OddfolkUser");
            if (string.IsNullOrEmpty(path)) return;
            Run(() =>
            {
                if (!OddfolkAppearanceBuilder.IsUserPath(path)) throw new InvalidOperationException("Choose a folder outside Assets/Game/ThirdParty/OddfolkUI.");
                if (File.Exists(path)) throw new InvalidOperationException("Choose a new filename; existing user files are never overwritten.");
                if (!AssetDatabase.CopyAsset(DefaultProfile, path)) throw new InvalidOperationException("Could not copy the bundled appearance profile. Run import validation.");
                _profile = AssetDatabase.LoadAssetAtPath<OddfolkAppearanceProfile>(path);
                OddfolkAppearanceBuilder.Build(_profile);
                Selection.activeObject = _profile;
            });
        }
        private void CopySounds()
        {
            var profilePath = AssetDatabase.GetAssetPath(_profile);
            if (!OddfolkAppearanceBuilder.IsUserPath(profilePath)) throw new InvalidOperationException("Create your personal profile first.");
            var source = _profile.soundPalette != null ? AssetDatabase.GetAssetPath(_profile.soundPalette) : Root + "Audio/Oddfolk Gentle UI.asset";
            var destination = AssetDatabase.GenerateUniqueAssetPath(Path.GetDirectoryName(profilePath).Replace('\\', '/') + "/My Oddfolk Sounds.asset");
            if (!AssetDatabase.CopyAsset(source, destination)) throw new InvalidOperationException("Could not copy the sound palette.");
            Undo.RecordObject(_profile, "Assign Oddfolk sound palette");
            _profile.soundPalette = AssetDatabase.LoadAssetAtPath<OddfolkUISoundPalette>(destination);
            EditorUtility.SetDirty(_profile);
            AssetDatabase.SaveAssetIfDirty(_profile);
            Selection.activeObject = _profile.soundPalette;
        }
        private void AssignProfile()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode before assigning a designer profile.");
            var host = Selection.activeGameObject;
            if (host == null || EditorUtility.IsPersistent(host)) throw new InvalidOperationException("Select the UI GameObject in your copied scene.");
            if (!OddfolkAppearanceBuilder.IsUserPath(host.scene.path)) throw new InvalidOperationException("Save an editable scene outside Assets/Game/ThirdParty/OddfolkUI first.");
            var changed = false;
            foreach (var component in host.GetComponents<MonoBehaviour>())
            {
                if (component == null || component.GetType().Namespace == null || !component.GetType().Namespace.StartsWith("OddfolkUI", StringComparison.Ordinal)) continue;
                var serialized = new SerializedObject(component);
                var property = serialized.FindProperty("appearanceProfile");
                if (property == null || property.propertyType != SerializedPropertyType.ObjectReference) continue;
                Undo.RecordObject(component, "Assign Oddfolk appearance");
                property.objectReferenceValue = _profile;
                serialized.ApplyModifiedProperties();
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                changed = true;
            }
            if (!changed) throw new InvalidOperationException("Select a host with OddfolkUIController, OddfolkComponentShowcase, OddfolkExpeditionDemo or an adapter example.");
            EditorSceneManager.MarkSceneDirty(host.scene);
        }
        private static void CopyScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) return;
            if (!OddfolkEditorAssetSafety.RequireCleanPersistentAssets("copying a scene")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!OddfolkEditorAssetSafety.RequireCleanPersistentAssets("copying a scene")) return;
            EnsureUserFolder();
            var path = EditorUtility.SaveFilePanelInProject("Editable scene copy", "My Oddfolk Scene", "unity", "Keep your game scene outside Assets/Game/ThirdParty/OddfolkUI.", "Assets/OddfolkUser");
            if (string.IsNullOrEmpty(path)) return;
            Run(() =>
            {
                if (!OddfolkAppearanceBuilder.IsUserPath(path) || File.Exists(path)) throw new InvalidOperationException("Choose a new scene path outside Assets/Game/ThirdParty/OddfolkUI.");
                if (!OddfolkEditorAssetSafety.RequireCleanPersistentAssets("saving the scene copy")) return;
                if (!EditorSceneManager.SaveScene(scene, path, true)) throw new InvalidOperationException("Unity could not save the scene copy.");
                EditorSceneManager.OpenScene(path);
                var host = UnityEngine.Object.FindAnyObjectByType<OddfolkUIController>();
                if (host != null) Selection.activeGameObject = host.gameObject;
            });
        }
    }
}

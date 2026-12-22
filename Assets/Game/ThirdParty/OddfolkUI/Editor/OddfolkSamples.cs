using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OddfolkUI.Editor
{
    public static class OddfolkSamples
    {
        [MenuItem("Tools/Oddfolk UI/Open Demo", priority = 1)]
        public static void OpenDemo() => Open("Demo/Oddfolk Demo.unity");

        [MenuItem("Tools/Oddfolk UI/Open Component Showcase", priority = 2)]
        public static void OpenComponents() => Open("Components/Oddfolk Components.unity");

        [MenuItem("Tools/Oddfolk UI/Open Expedition", priority = 3)]
        public static void OpenExpedition() => Open("Expedition/Oddfolk Expedition.unity");

        private static void Open(string sample)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Oddfolk UI", "Exit Play Mode before opening another sample.", "OK");
                return;
            }
            var path = "Assets/Game/ThirdParty/OddfolkUI/Generated/" + sample;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
            {
                EditorUtility.DisplayDialog("Oddfolk UI", "The prepared sample is missing. Reimport the complete package, or use one of the Create commands in this menu.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(path);
            var host = Object.FindAnyObjectByType<OddfolkUIController>();
            if (host != null) Selection.activeGameObject = host.gameObject;
        }
    }
}

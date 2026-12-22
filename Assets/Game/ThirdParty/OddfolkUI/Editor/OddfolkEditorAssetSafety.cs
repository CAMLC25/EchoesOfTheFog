using System;
using UnityEditor;
using UnityEngine;

namespace OddfolkUI.Editor
{
    /// <summary>Protects unrelated persistent edits before scene-saving Editor commands.</summary>
    internal static class OddfolkEditorAssetSafety
    {
        internal static bool RequireCleanPersistentAssets(string operation)
        {
            foreach (var asset in Resources.FindObjectsOfTypeAll<UnityEngine.Object>())
            {
                if (!IsDirtySaveableUserAsset(asset)) continue;
                var path = AssetDatabase.GetAssetPath(asset);
                var location = string.IsNullOrEmpty(path) ? asset.name + " (" + asset.GetType().Name + ")" : path;
                Debug.LogWarning("Oddfolk UI: Unsaved asset changes were found: " + location
                    + ". Save or discard those asset changes yourself before " + operation
                    + ", then retry. The command will not save or revert those changes.");
                return false;
            }
            return true;
        }

        // Same source-ownership contract as Agent Samples: imported TTF products are
        // not saveable user edits; hidden native sub-assets and importer settings are.
        private static bool IsDirtySaveableUserAsset(UnityEngine.Object asset)
        {
            if (asset == null || !EditorUtility.IsPersistent(asset) || !EditorUtility.IsDirty(asset)) return false;
            var path = AssetDatabase.GetAssetPath(asset);
            if (string.IsNullOrEmpty(path) || !(path.StartsWith("Assets/", StringComparison.Ordinal)
                || path.StartsWith("Packages/", StringComparison.Ordinal))) return false;
            if (asset is AssetImporter) return true;
            var source = AssetDatabase.LoadMainAssetAtPath(path);
            if (source == null) return true;
            return AssetDatabase.IsNativeAsset(source)
                || (PrefabUtility.IsPartOfPrefabAsset(source) && !PrefabUtility.IsPartOfModelPrefab(source));
        }
    }
}

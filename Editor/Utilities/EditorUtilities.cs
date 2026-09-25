using UnityEditor;
using UnityEngine;

namespace MikesMagicToolbox.Utilities
{
    public static class EditorUtilities
    {
        public static void OpenFolder(string defaultAssetPath)
        {
            var currentSelection = Selection.objects;
            string[] assetGUIDs = AssetDatabase.FindAssets("", new[] { defaultAssetPath });

            if (assetGUIDs.Length == 0)
            {
                Debug.LogError($"No files found in the folder '{defaultAssetPath}'.");
                return;
            }

            // Get the path of the first file
            string firstAssetPath = AssetDatabase.GUIDToAssetPath(assetGUIDs[0]);

            // Load the asset
            var asset = AssetDatabase.LoadAssetAtPath<Object>(firstAssetPath);
            if (asset == null)
            {
                Debug.LogError($"Unable to load the asset at '{firstAssetPath}'.");
                return;
            }

            // Select and focus the asset
            Selection.activeObject = asset;
            EditorUtility.FocusProjectWindow();
            Selection.objects = currentSelection;
        }
    }
}
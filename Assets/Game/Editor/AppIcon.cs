using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace LiquidSort.Editor
{
    public static class AppIcon
    {
        private const string IconPath = "Assets/Game/Icon/app-icon.png";

        public static void Apply()
        {
            if (AssetImporter.GetAtPath(IconPath) is TextureImporter importer)
            {
                importer.textureShape = TextureImporterShape.Texture2D;
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null)
            {
                Debug.LogError("AppIcon: no " + IconPath);
                EditorApplication.Exit(1);
                return;
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
            Debug.Log("AppIcon: set from " + IconPath);
            EditorApplication.Exit(0);
        }
    }
}

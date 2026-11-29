using UnityEditor;

namespace LiquidSort.Foundation.Editor
{
    public sealed class ArtImportRules : AssetPostprocessor
    {
        public const string ArtFolder = "Assets/Resources/Art/";

        public const string BoundArtFolder = "Assets/Game/Content/Art/";
        public const float PixelsPerUnit = 512f;

        public static readonly string[] Phones = { "Android", "iPhone" };

        public override uint GetVersion()
        {
            return 2;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtFolder, System.StringComparison.Ordinal) && !assetPath.StartsWith(BoundArtFolder, System.StringComparison.Ordinal))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            foreach (var phone in Phones)
            {
                var settings = importer.GetPlatformTextureSettings(phone);
                settings.overridden = true;
                settings.format = TextureImporterFormat.ASTC_4x4;
                settings.maxTextureSize = importer.maxTextureSize;
                importer.SetPlatformTextureSettings(settings);
            }
        }
    }
}

using UnityEditor;
using UnityEngine;

namespace MaviKirmizi.EditorTools
{
    /// <summary>Import settings for the theme pictures, so a new file in Assets/Art works without touching the Inspector.</summary>
    internal sealed class ArtImport : AssetPostprocessor
    {
        public const string Folder = "Assets/Art/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.alphaIsTransparency = true;
            bool stands = !assetPath.EndsWith("Castle.png") && !assetPath.EndsWith("Background.png");
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)(stands ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
            importer.SetTextureSettings(settings);
            importer.filterMode = FilterMode.Trilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            // Units are drawn at about half their size; without mipmaps the edges flicker while they walk.
            importer.mipmapEnabled = true;
            // Block compression shows as dirt on the flat colours, and a theme needs only about 20 MB.
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}

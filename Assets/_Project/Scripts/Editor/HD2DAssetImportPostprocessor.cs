using UnityEditor;
using UnityEngine;

namespace SurvivalTerminal.Editor
{
    /// <summary>
    /// Enforces pixel-art HD-2D import settings (64 PPU world / 32 PPU icons, Point filter, Uncompressed,
    /// BottomCenter pivot, FullRect mesh) across Assets/_Project/Art/.
    /// </summary>
    public class HD2DAssetImportPostprocessor : AssetPostprocessor
    {
        private const string SpritesRoot = "Assets/_Project/Art/Sprites/";
        private const string Textures3DRoot = "Assets/_Project/Art/Textures3D/";

        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return;
            }

            if (assetPath.StartsWith(SpritesRoot))
            {
                ConfigureSpriteTexture((TextureImporter)assetImporter, assetPath);
            }
            else if (assetPath.StartsWith(Textures3DRoot))
            {
                Configure3DTexture((TextureImporter)assetImporter, assetPath);
            }
        }

        private static void ConfigureSpriteTexture(TextureImporter importer, string path)
        {
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;

            if (path.EndsWith("_Normal.png"))
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
                importer.alphaIsTransparency = false;
                return;
            }

            if (path.EndsWith("_Emission.png"))
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = false;
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            if (importer.spriteImportMode != SpriteImportMode.Multiple)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
            }
            bool isIcon = path.Contains("/Icons/");
            importer.spritePixelsPerUnit = isIcon ? 32f : 64f;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (isIcon)
            {
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = new Vector2(0.5f, 0.5f);
            }
            else
            {
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                settings.spritePivot = new Vector2(0.5f, 0f);
            }
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }

        private static void Configure3DTexture(TextureImporter importer, string path)
        {
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.npotScale = TextureImporterNPOTScale.None;

            if (path.EndsWith("_Normal.png"))
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
            }
            else
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
            }
        }
    }
}

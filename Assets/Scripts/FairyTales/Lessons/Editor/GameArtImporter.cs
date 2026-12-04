using UnityEditor;

namespace FairyTales.Lessons.EditorTools
{
    /// <summary>
    /// Import settings of the bundled games' art (Assets/Resources/Games/&lt;id&gt;/art/): single
    /// sprites, no mipmaps, compressed. A decoded PNG would take ~10× the memory of a compressed
    /// texture, and a find scene holds a dozen stickers (plan stage 2, «хранение арта»).
    /// Also the tiled stripes of the video placeholder plate.
    /// </summary>
    public class GameArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            var path = assetPath.Replace('\\', '/');
            var importer = (TextureImporter)assetImporter;
            if (path.Contains("/Lessons/Art/glyph_"))
            {
                // White icon glyphs, tinted by the buttons.
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                return;
            }
            if (path.EndsWith("/Art/video_stripes.png"))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.wrapMode = UnityEngine.TextureWrapMode.Repeat;
                importer.mipmapEnabled = false;
                var s = new TextureImporterSettings();
                importer.ReadTextureSettings(s);
                s.spriteMeshType = UnityEngine.SpriteMeshType.FullRect;
                importer.SetTextureSettings(s);
                return;
            }
            if (!path.Contains("/Resources/Games/") || !path.Contains("/art/")) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Compressed;
        }
    }
}

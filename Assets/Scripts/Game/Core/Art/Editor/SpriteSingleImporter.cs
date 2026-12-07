using UnityEditor;

namespace Game.Core
{
    public class SpriteSingleImporter : AssetPostprocessor
    {
        private const string ArtRoot = "Assets/_Art/";

        private void OnPreprocessTexture()
        {
            if (assetImporter.importSettingsMissing == false)
            {
                return;
            }
            if (assetPath.StartsWith(ArtRoot) == false)
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                return;
            }
            importer.spriteImportMode = SpriteImportMode.Single;
        }
    }
}

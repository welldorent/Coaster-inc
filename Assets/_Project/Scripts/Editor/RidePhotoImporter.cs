using UnityEditor;

namespace CoasterInc.EditorTools
{
    /// <summary>
    /// Réglages d'importation des photos du glossaire (Resources/Photos) : taille d'origine conservée (sans quoi Unity
    /// les étire à une puissance de 2), compression, pas de mipmaps.
    /// </summary>
    public class RidePhotoImporter : AssetPostprocessor
    {
        private const string FOLDER = "/Resources/Photos/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains(FOLDER)) return;
            var importer = (TextureImporter)assetImporter;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.crunchedCompression = true;
            importer.compressionQuality = 60;
        }
    }
}

using UnityEditor;
using UnityEngine;

public class ImporTeksturMenu : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/Menu/")) return;
        var im = (TextureImporter)assetImporter;
        im.textureType = TextureImporterType.Default;
        im.mipmapEnabled = false;
        im.npotScale = TextureImporterNPOTScale.None;
        im.wrapMode = TextureWrapMode.Clamp;
        im.textureCompression = TextureImporterCompression.Uncompressed;
        im.maxTextureSize = 2048;
    }
}
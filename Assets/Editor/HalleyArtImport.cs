using UnityEditor;
using UnityEngine;

/// <summary>
/// Import settings for the third-party art (see Assets/Art/External/LICENSES.md):
///   Resources/Halley/Fx      particle and trail sprites: alpha, mipmaps, clamped;
///                            ribbons (the *_rotated ones) keep 512 px, the rest 256
///   Art/External             source textures for level backgrounds and bars:
///                            repeat (they're seamless), readable by the level builder
/// </summary>
public class HalleyArtImport : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        var importer = (TextureImporter)assetImporter;
        string path = assetPath.Replace('\\', '/');

        if (path.StartsWith("Assets/Resources/Halley/Fx/"))
        {
            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.sRGBTexture = true;
            importer.maxTextureSize = path.Contains("_rotated") ? 512 : 256;
            importer.textureCompression = TextureImporterCompression.Compressed;
        }
        else if (path.StartsWith("Assets/Art/External/"))
        {
            importer.textureType = TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.isReadable = true;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}

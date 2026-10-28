using System;
using Abyss.Core;
using UnityEditor;
using UnityEngine;

namespace Abyss.EditorTools
{
    /// <summary>Applies deterministic import settings to generated project sprites.</summary>
    public sealed class AbyssAssetPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Constants.ProjectRoot + "/Sprites/", StringComparison.Ordinal)) return;
            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = assetPath.Contains("/Tutorials/") ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed; // clip frames are photos, not pixel art
            importer.filterMode = assetPath.Contains("/Icons/") ? FilterMode.Point : FilterMode.Bilinear;
            importer.spritePixelsPerUnit = assetPath.Contains("/Icons/") ? 64f : 100f;
            importer.npotScale = TextureImporterNPOTScale.None;
        }
    }
}

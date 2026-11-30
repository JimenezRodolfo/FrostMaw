using System;
using System.Collections.Generic;
using System.IO;
using Abyss.Core;
using Abyss.Systems;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    /// <summary>Connects generated inventory sprites to stable item IDs without changing gameplay data.</summary>
    public static class GeneratedIconBindings
    {
        /// <summary>Final icon directory; portraits and model assets are outside this binder.</summary>
        public const string Folder = Constants.ProjectRoot + "/Sprites/Icons";
        /// <summary>Whether generated icons are present in this project checkout.</summary>
        public static bool HasGeneratedIcons => Directory.Exists(Folder) && Directory.GetFiles(Folder, "icon_*.png").Length != 0;
        /// <summary>Assigns available generated icons, retaining placeholder fallback for older content.</summary>
        public static int BindAvailable()
        {
            if (!HasGeneratedIcons) return 0;
            Dictionary<string, Sprite> sprites = LoadSprites(); int bound = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDataSO", new[] { SOGenerators.ItemsPath.TrimEnd('/'), SOGenerators.ArmorPath.TrimEnd('/') }))
            {
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (!sprites.TryGetValue(item.ItemId, out Sprite sprite)) continue;
                bound++;
                if (item.Icon == sprite) continue;
                SerializedObject data = new SerializedObject(item); data.FindProperty("icon").objectReferenceValue = sprite;
                data.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(item);
            }
            return bound;
        }
        private static Dictionary<string, Sprite> LoadSprites()
        {
            Dictionary<string, Sprite> result = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid), name = Path.GetFileNameWithoutExtension(path);
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || !name.StartsWith("icon_", StringComparison.Ordinal)) continue;
                int separator = name.IndexOf('_', 5); if (separator < 0) continue;
                string id = name.Substring(separator + 1);
                if (result.ContainsKey(id)) throw new InvalidOperationException("Duplicate generated icon identity: " + id);
                result.Add(id, AssetDatabase.LoadAssetAtPath<Sprite>(path));
            }
            return result;
        }
        /// <summary>Checks catalog coverage, distinct sprites and exact pixel-art import settings.</summary>
        public static int Validate()
        {
            if (!HasGeneratedIcons) return 1;
            Dictionary<string, Sprite> sprites = LoadSprites(); HashSet<Sprite> used = new HashSet<Sprite>(); int errors = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDataSO", new[] { SOGenerators.ItemsPath.TrimEnd('/'), SOGenerators.ArmorPath.TrimEnd('/') }))
            {
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (!sprites.TryGetValue(item.ItemId, out Sprite sprite) || sprite == null || item.Icon != sprite || !used.Add(sprite)) { errors++; continue; }
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                if (sprite.rect.width != 64f || sprite.rect.height != 64f || sprite.texture.width != 64 || sprite.texture.height != 64 || importer == null
                    || importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single
                    || importer.filterMode != FilterMode.Point || importer.textureCompression != TextureImporterCompression.Uncompressed
                    || importer.mipmapEnabled || !importer.alphaIsTransparency || importer.npotScale != TextureImporterNPOTScale.None || importer.spritePixelsPerUnit != 64f) errors++;
            }
            if (used.Count != sprites.Count) errors++;
            return errors;
        }
    }
}

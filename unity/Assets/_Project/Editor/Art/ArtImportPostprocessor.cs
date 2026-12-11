using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DaoTriThuc.EditorTools.Art
{
    /// <summary>Applies the project import contract. Unity builds LODGroups from _LOD0, _LOD1, etc.</summary>
    public sealed class ArtImportPostprocessor : AssetPostprocessor
    {
        private readonly HashSet<string> warnedMaterials = new HashSet<string>(StringComparer.Ordinal);

        public override uint GetVersion() => 3;

        private void OnPreprocessModel()
        {
            var rules = ArtImportRules.ForPath(assetPath);
            if (rules == null)
                return;

            var importer = (ModelImporter)assetImporter;
            rules.Apply(importer);

            // Correct any existing remaps before Unity resolves renderer slots.
            foreach (var entry in importer.GetExternalObjectMap())
            {
                if (entry.Key.type == typeof(Material))
                    Remap(importer, entry.Key);
            }
        }

        private void OnPreprocessAnimation()
        {
            if (ArtImportRules.ForPath(assetPath)?.ImportAnimation == true)
                ArtImportRules.ApplyClips((ModelImporter)assetImporter);
        }

        private Material OnAssignMaterialModel(Material material, Renderer renderer)
        {
            if (ArtImportRules.ForPath(assetPath) == null)
                return null;

            return Remap((ModelImporter)assetImporter, new AssetImporter.SourceAssetIdentifier(material));
        }

        private Material Remap(ModelImporter importer, AssetImporter.SourceAssetIdentifier id)
        {
            string path = ArtMaterials.PathFor(id.name);
            if (path == null)
            {
                if (warnedMaterials.Add(id.name))
                    Debug.LogWarning($"Art import: '{assetPath}' uses unknown material '{id.name}'.");
                return null;
            }

            var shared = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (shared != null)
                importer.AddRemap(id, shared);

            return shared;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtImportRules.PalettePrefix, StringComparison.Ordinal)
                || Path.GetDirectoryName(assetPath)?.Replace('\\', '/') != ArtMaterials.TextureFolder)
                return;

            var importer = (TextureImporter)assetImporter;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }

        private static void OnPostprocessAllAssets(
            string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            bool paletteChanged = importedAssets.Concat(deletedAssets).Concat(movedAssets)
                .Concat(movedFromAssetPaths).Contains(ArtMaterials.PalettePath);
            bool hasModelImport = importedAssets.Any(path => ArtImportRules.ForPath(path) != null
                && AssetImporter.GetAtPath(path) is ModelImporter);

            if (paletteChanged || (hasModelImport && !ArtMaterials.AssetsExist()))
            {
                // Asset creation and recovery imports must run outside the import callbacks.
                EditorApplication.delayCall -= ArtMaterials.Ensure;
                EditorApplication.delayCall += ArtMaterials.Ensure;
            }
        }
    }
}

using System;
using UnityEditor;

namespace DaoTriThuc.EditorTools.Art
{
    public sealed class ArtImportRules
    {
        public const string ModelFolder = "Assets/_Project/Art/Models";
        public const string PalettePrefix = "Assets/_Project/Art/Textures/T_Palette_";
        private const string ModelPrefix = ModelFolder + "/";
        private static readonly ArtImportRules Character = new ArtImportRules(ModelImporterAnimationType.Generic);
        private static readonly ArtImportRules Static = new ArtImportRules(ModelImporterAnimationType.None);

        public ModelImporterAnimationType AnimationType { get; }
        public bool ImportAnimation => AnimationType == ModelImporterAnimationType.Generic;

        private ArtImportRules(ModelImporterAnimationType animationType)
        {
            AnimationType = animationType;
        }

        public static ArtImportRules ForPath(string path)
        {
            if (path == null || !path.StartsWith(ModelPrefix, StringComparison.Ordinal))
                return null;

            return path.StartsWith(ModelPrefix + "Characters/", StringComparison.Ordinal) ? Character : Static;
        }

        internal void Apply(ModelImporter importer)
        {
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = true;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.isReadable = false;
            importer.generateSecondaryUV = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importBlendShapes = false;
            importer.animationType = AnimationType;
            importer.importAnimation = ImportAnimation;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        }
    }
}

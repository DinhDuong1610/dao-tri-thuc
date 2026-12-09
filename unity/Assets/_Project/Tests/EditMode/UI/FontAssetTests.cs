using System.Collections.Generic;
using System.IO;
using DaoTriThuc.EditorTools.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace DaoTriThuc.Tests.EditMode.UI
{
    /// <summary>
    /// Verifies that all 9 Vietnamese UI Static TextCore FontAssets exist, use SDFAA with
    /// padding >= 8 and atlas >= 1024^2, have Clear Dynamic Data on Build enabled, contain all
    /// Vietnamese verification characters (UI_STYLE_GUIDE §3), and reference a Dynamic fallback.
    /// </summary>
    public sealed class FontAssetTests
    {
        [TestCaseSource(nameof(GetStaticFontAssetPaths))]
        public void StaticFontAsset_HasVietnameseCharactersAndValidSettings(string staticAssetPath)
        {
            FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<FontAsset>(staticAssetPath);
            Assert.That(
                fontAsset,
                Is.Not.Null,
                $"Missing FontAsset at '{staticAssetPath}'. Run 'Tools/Dao Tri Thuc/UI/Build Font Assets' or batchmode FontAssetBuilder.BuildAllBatchMode first.");

            Assert.That(fontAsset.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Static),
                $"Expected Static atlasPopulationMode for '{staticAssetPath}'.");
            Assert.That(fontAsset.atlasRenderMode, Is.EqualTo(GlyphRenderMode.SDFAA),
                $"Expected SDFAA render mode for '{staticAssetPath}'.");
            Assert.That(fontAsset.atlasPadding, Is.GreaterThanOrEqualTo(8),
                $"Expected atlasPadding >= 8 for '{staticAssetPath}'.");
            Assert.That(fontAsset.atlasWidth, Is.GreaterThanOrEqualTo(1024),
                $"Expected atlasWidth >= 1024 for '{staticAssetPath}'.");
            Assert.That(fontAsset.atlasHeight, Is.GreaterThanOrEqualTo(1024),
                $"Expected atlasHeight >= 1024 for '{staticAssetPath}'.");
            Assert.That(FontAssetBuilder.GetClearDynamicDataOnBuild(fontAsset), Is.True,
                $"Expected clearDynamicDataOnBuild == true for '{staticAssetPath}'.");

            bool hasAll = fontAsset.HasCharacters(
                FontAssetBuilder.VietnameseCheckString,
                out uint[] missing,
                false,
                false);
            string missingText = FontAssetBuilder.DescribeMissing(missing);
            Assert.That(
                hasAll,
                Is.True,
                $"Static FontAsset '{staticAssetPath}' is missing Vietnamese glyphs: '{missingText}'.");

            Assert.That(fontAsset.fallbackFontAssetTable, Is.Not.Null.And.Not.Empty,
                $"Expected a Dynamic fallback FontAsset in fallbackFontAssetTable for '{staticAssetPath}'.");

            FontAsset fallback = fontAsset.fallbackFontAssetTable[0];
            Assert.That(fallback, Is.Not.Null, $"Fallback FontAsset is null for '{staticAssetPath}'.");
            Assert.That(fallback.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Dynamic),
                $"Expected Dynamic fallback for '{staticAssetPath}'.");
            Assert.That(FontAssetBuilder.GetClearDynamicDataOnBuild(fallback), Is.True,
                $"Expected clearDynamicDataOnBuild == true on Dynamic fallback for '{staticAssetPath}'.");
        }

        private static IEnumerable<string> GetStaticFontAssetPaths()
        {
            foreach (string relativeTtf in FontAssetBuilder.FontRelativePaths)
            {
                string ttfPath = $"{FontAssetBuilder.FontsRoot}/{relativeTtf}";
                string dir = Path.GetDirectoryName(ttfPath)?.Replace('\\', '/') ?? FontAssetBuilder.FontsRoot;
                string stem = Path.GetFileNameWithoutExtension(ttfPath);
                yield return $"{dir}/{stem} SDF.asset";
            }
        }
    }
}

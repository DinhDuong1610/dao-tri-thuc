using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace DaoTriThuc.EditorTools.UI
{
    /// <summary>
    /// Builds Unity 6 TextCore SDFAA FontAssets (Static Vietnamese + Dynamic fallback)
    /// for all static TTFs under Assets/_Project/UI/Fonts and configures @2x UI Sprite importers.
    /// </summary>
    public static class FontAssetBuilder
    {
        public const string FontsRoot = "Assets/_Project/UI/Fonts";
        public const string SpritesRoot = "Assets/_Project/UI/Sprites";
        public const string IconsRoot = "Assets/_Project/UI/Icons";

        public const string ClearDynamicDataField = "m_ClearDynamicDataOnBuild";

        public const int SamplingPointSize = 64;
        public const int AtlasPadding = 9;
        public const int StaticAtlasSize = 2048;
        public const int FallbackAtlasSize = 1024;

        /// <summary>Vietnamese verification string from docs/ux/UI_STYLE_GUIDE.md §3.</summary>
        public const string VietnameseCheckString =
            "ẮẰẲẴẶắằẳẵặẤẦẨẪẬấầẩẫậỨỪỬỮỰứừửữựỐỒỔỖỘốồổỗộƠỚỜỞỠỢơớờởỡợĐđ ẾỀỂỄỆếềểễệ ỳỷỹỵ";

        public static readonly string[] FontRelativePaths =
        {
            "Baloo2/Baloo2-SemiBold.ttf",
            "Baloo2/Baloo2-Bold.ttf",
            "Baloo2/Baloo2-ExtraBold.ttf",
            "BeVietnamPro/BeVietnamPro-Regular.ttf",
            "BeVietnamPro/BeVietnamPro-Medium.ttf",
            "BeVietnamPro/BeVietnamPro-SemiBold.ttf",
            "BeVietnamPro/BeVietnamPro-Bold.ttf",
            "JetBrainsMono/JetBrainsMono-Regular.ttf",
            "JetBrainsMono/JetBrainsMono-Bold.ttf",
        };

        [MenuItem("Tools/Dao Tri Thuc/UI/Build Font Assets")]
        public static void BuildAll()
        {
            string charset = BuildStaticCharacterSet();
            int builtCount = 0;

            ConfigureUiTextureImporters();

            foreach (string relativeTtf in FontRelativePaths)
            {
                string ttfPath = $"{FontsRoot}/{relativeTtf}";
                Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
                if (sourceFont == null)
                {
                    throw new FileNotFoundException($"Source TTF not found in Unity AssetDatabase: {ttfPath}");
                }

                string dir = Path.GetDirectoryName(ttfPath)?.Replace('\\', '/') ?? FontsRoot;
                string stem = Path.GetFileNameWithoutExtension(ttfPath);
                string staticAssetPath = $"{dir}/{stem} SDF.asset";
                string fallbackAssetPath = $"{dir}/{stem} SDF Fallback.asset";

                FontAsset fallbackAsset = CreateAndSaveFallback(sourceFont, fallbackAssetPath);
                FontAsset staticAsset = CreateAndSaveStatic(sourceFont, staticAssetPath, charset, fallbackAsset);

                if (!staticAsset.HasCharacters(VietnameseCheckString, out uint[] missing, false, false))
                {
                    string missingStr = DescribeMissing(missing);
                    throw new InvalidOperationException(
                        $"Static FontAsset '{staticAssetPath}' is missing Vietnamese characters: '{missingStr}'.");
                }

                builtCount++;
                Debug.Log($"[FontAssetBuilder] Built '{staticAssetPath}' + fallback '{fallbackAssetPath}'.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[FontAssetBuilder] Successfully built {builtCount} Static + Dynamic FontAsset pairs.");
        }

        /// <summary>Entry point for Unity batchmode (-executeMethod).</summary>
        public static void BuildAllBatchMode()
        {
            try
            {
                BuildAll();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Ensures PNGs under UI/Sprites and UI/Icons are imported as crisp Single Sprites without mipmaps.
        /// </summary>
        [MenuItem("Tools/Dao Tri Thuc/UI/Configure UI Sprite Importers")]
        public static void ConfigureUiTextureImporters()
        {
            string[] roots = { SpritesRoot, IconsRoot };
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", roots);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }

                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }

                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    changed = true;
                }

                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    changed = true;
                }

                if (importer.filterMode != FilterMode.Bilinear)
                {
                    importer.filterMode = FilterMode.Bilinear;
                    changed = true;
                }

                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        public static string BuildStaticCharacterSet()
        {
            var sb = new StringBuilder(1024);
            AppendRange(sb, 0x0020, 0x007E); // Basic Latin
            AppendRange(sb, 0x00A0, 0x00FF); // Latin-1 Supplement
            AppendRange(sb, 0x0100, 0x017F); // Latin Extended-A
            AppendRange(sb, 0x0180, 0x024F); // Latin Extended-B
            AppendRange(sb, 0x1E00, 0x1EFF); // Latin Extended Additional (Vietnamese)
            AppendRange(sb, 0x0300, 0x0323); // Combining Diacritical Marks

            // Common UI punctuation & symbols used across screens
            sb.Append("…–—•·−→✓✕‖");
            return sb.ToString();
        }

        private static void AppendRange(StringBuilder sb, int startCodePoint, int endCodePoint)
        {
            for (int cp = startCodePoint; cp <= endCodePoint; cp++)
            {
                sb.Append((char)cp);
            }
        }

        private static FontAsset CreateAndSaveFallback(Font sourceFont, string assetPath)
        {
            DeleteIfExists(assetPath);

            FontAsset fallback = FontAsset.CreateFontAsset(
                sourceFont,
                SamplingPointSize,
                AtlasPadding,
                GlyphRenderMode.SDFAA,
                FallbackAtlasSize,
                FallbackAtlasSize,
                AtlasPopulationMode.Dynamic,
                true);

            if (fallback == null)
            {
                throw new InvalidOperationException($"Failed to create Dynamic fallback FontAsset for {sourceFont.name}.");
            }

            fallback.name = Path.GetFileNameWithoutExtension(assetPath);
            SaveFontAssetWithSubAssets(fallback, assetPath);
            SetClearDynamicDataOnBuild(fallback, true);
            return AssetDatabase.LoadAssetAtPath<FontAsset>(assetPath);
        }

        private static FontAsset CreateAndSaveStatic(
            Font sourceFont,
            string assetPath,
            string characters,
            FontAsset fallbackAsset)
        {
            DeleteIfExists(assetPath);

            // Start Dynamic so TryAddCharacters populates the atlas texture, then freeze as Static.
            FontAsset fontAsset = FontAsset.CreateFontAsset(
                sourceFont,
                SamplingPointSize,
                AtlasPadding,
                GlyphRenderMode.SDFAA,
                StaticAtlasSize,
                StaticAtlasSize,
                AtlasPopulationMode.Dynamic,
                false);

            if (fontAsset == null)
            {
                throw new InvalidOperationException($"Failed to create Static FontAsset for {sourceFont.name}.");
            }

            fontAsset.name = Path.GetFileNameWithoutExtension(assetPath);
            fontAsset.TryAddCharacters(characters, out string _);
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
            fontAsset.fallbackFontAssetTable = new List<FontAsset> { fallbackAsset };

            SaveFontAssetWithSubAssets(fontAsset, assetPath);
            SetClearDynamicDataOnBuild(fontAsset, true);
            return AssetDatabase.LoadAssetAtPath<FontAsset>(assetPath);
        }

        private static void SaveFontAssetWithSubAssets(FontAsset fontAsset, string assetPath)
        {
            AssetDatabase.CreateAsset(fontAsset, assetPath);

            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    Texture2D tex = fontAsset.atlasTextures[i];
                    if (tex != null)
                    {
                        tex.name = $"{fontAsset.name} Atlas {i}";
                        AssetDatabase.AddObjectToAsset(tex, fontAsset);
                    }
                }
            }

            if (fontAsset.material != null)
            {
                fontAsset.material.name = $"{fontAsset.name} Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
        }

        /// <summary>FontAsset.clearDynamicDataOnBuild is internal in Unity 6.0 TextCore; set the serialized field.</summary>
        public static void SetClearDynamicDataOnBuild(FontAsset fontAsset, bool value)
        {
            var serialized = new SerializedObject(fontAsset);
            SerializedProperty property = serialized.FindProperty(ClearDynamicDataField);
            if (property == null)
            {
                throw new InvalidOperationException($"Serialized field '{ClearDynamicDataField}' not found on FontAsset.");
            }

            property.boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(fontAsset);
        }

        public static bool GetClearDynamicDataOnBuild(FontAsset fontAsset)
        {
            SerializedProperty property = new SerializedObject(fontAsset).FindProperty(ClearDynamicDataField);
            return property != null && property.boolValue;
        }

        public static string DescribeMissing(uint[] missing)
        {
            if (missing == null || missing.Length == 0)
            {
                return "(unknown)";
            }

            var sb = new StringBuilder();
            foreach (uint codePoint in missing)
            {
                sb.Append(char.ConvertFromUtf32((int)codePoint));
            }

            return sb.ToString();
        }

        private static void DeleteIfExists(string assetPath)
        {
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }
        }
    }
}

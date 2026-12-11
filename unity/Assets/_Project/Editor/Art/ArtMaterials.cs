using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DaoTriThuc.EditorTools.Art
{
    public static class ArtMaterials
    {
        internal const string MainName = "M_Palette_Main";
        internal const string EmissiveName = "M_Palette_Main_Emissive";
        private const string EmissionKeyword = "_EMISSION";
        private const string Folder = "Assets/_Project/Art/Materials";
        internal const string TextureFolder = "Assets/_Project/Art/Textures";
        internal const string PalettePath = TextureFolder + "/T_Palette_Main.png";
        internal const string LitShader = "Universal Render Pipeline/Lit";

        internal static string PathFor(string materialName)
        {
            switch (materialName)
            {
                case MainName:
                case EmissiveName:
                    return Folder + "/" + materialName + ".mat";
                default:
                    return null;
            }
        }

        internal static bool AssetsExist() =>
            AssetDatabase.LoadAssetAtPath<Material>(PathFor(MainName)) != null
            && AssetDatabase.LoadAssetAtPath<Material>(PathFor(EmissiveName)) != null;

        public static void Ensure()
        {
            EnsureFolder(Folder);
            var shader = RequireShader(LitShader);
            var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePath);

            bool createdMain = EnsureMaterial(MainName, shader, palette, false);
            bool createdEmissive = EnsureMaterial(EmissiveName, shader, palette, true);

            if ((createdMain || createdEmissive) && AssetDatabase.IsValidFolder(ArtImportRules.ModelFolder))
            {
                // Models imported before the shared materials existed need a second pass.
                foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { ArtImportRules.ModelFolder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (ArtImportRules.ForPath(path) != null && AssetImporter.GetAtPath(path) is ModelImporter)
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                }
            }
        }

        private static bool EnsureMaterial(string name, Shader shader, Texture2D palette, bool emissive)
        {
            string path = PathFor(name);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = material == null;
            var flags = emissive ? MaterialGlobalIlluminationFlags.BakedEmissive
                : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (!created && material.shader == shader && material.GetTexture("_BaseMap") == palette
                && material.GetColor("_BaseColor") == Color.white && material.GetFloat("_Smoothness") == 0.1f
                && material.GetFloat("_Metallic") == 0f && material.enableInstancing
                && material.globalIlluminationFlags == flags
                && HasEmissionKeyword(material, emissive)
                && material.GetTexture("_EmissionMap") == (emissive ? palette : null)
                && material.GetColor("_EmissionColor") == (emissive ? Color.white : Color.black))
                return false;

            if (created)
                material = new Material(shader) { name = name };

            if (material.shader != shader)
                material.shader = shader;
            material.SetTexture("_BaseMap", palette);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.1f);
            material.SetFloat("_Metallic", 0f);
            material.enableInstancing = true;
            material.SetTexture("_EmissionMap", emissive ? palette : null);
            material.SetColor("_EmissionColor", emissive ? Color.white : Color.black);
            material.globalIlluminationFlags = flags;
            SetEmissionKeyword(material, emissive);

            if (created)
                AssetDatabase.CreateAsset(material, path);
            else
            {
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
            }
            return created;
        }

        private static bool HasEmissionKeyword(Material material, bool enabled)
        {
            using var serialized = new SerializedObject(material);
            var keyword = material.shader.keywordSpace.FindKeyword(EmissionKeyword);
            return (!keyword.isValid || material.IsKeywordEnabled(keyword) == enabled)
                && (KeywordIndex(serialized.FindProperty("m_ValidKeywords")) >= 0) == enabled
                && KeywordIndex(serialized.FindProperty("m_InvalidKeywords")) < 0;
        }

        private static void SetEmissionKeyword(Material material, bool enabled)
        {
            var keyword = material.shader.keywordSpace.FindKeyword(EmissionKeyword);
            if (keyword.isValid)
                material.SetKeyword(keyword, enabled);

            // Headless imports can lack a usable local keyword space. Persist the same
            // valid keyword Unity writes when importing URP/Lit with a graphics device.
            using var serialized = new SerializedObject(material);
            var valid = serialized.FindProperty("m_ValidKeywords");
            var invalid = serialized.FindProperty("m_InvalidKeywords");
            int index = KeywordIndex(valid);
            if (enabled && index < 0)
                valid.GetArrayElementAtIndex(valid.arraySize++).stringValue = EmissionKeyword;
            else if (!enabled && index >= 0)
                valid.DeleteArrayElementAtIndex(index);

            index = KeywordIndex(invalid);
            if (index >= 0)
                invalid.DeleteArrayElementAtIndex(index);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static int KeywordIndex(SerializedProperty keywords)
        {
            for (int i = 0; i < keywords.arraySize; i++)
                if (keywords.GetArrayElementAtIndex(i).stringValue == EmissionKeyword)
                    return i;
            return -1;
        }

        internal static Shader RequireShader(string name)
        {
            var shader = Shader.Find(name);
            return shader != null ? shader : throw new InvalidOperationException($"Shader unavailable: '{name}'.");
        }

        internal static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;

            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}

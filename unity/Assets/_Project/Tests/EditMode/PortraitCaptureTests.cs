using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using DaoTriThuc.EditorTools.Portrait;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DaoTriThuc.Tests.EditMode
{
    public sealed class PortraitCaptureTests
    {
        private const string Root = "Assets/_Project/UI/Sprites";
        private const string Styles = "Assets/_Project/UI/USS/components.uss";

        private static readonly string[] _paths =
        {
            Root + "/Portraits/PT_Robot_Archer_Lv1.png",
            Root + "/Portraits/PT_Robot_Archer_Lv2.png",
            Root + "/Portraits/PT_Robot_Archer_Lv3.png",
            Root + "/Portraits/PT_Robot_Cannon_Lv1.png",
            Root + "/Portraits/PT_Robot_Cannon_Lv2.png",
            Root + "/Portraits/PT_Robot_Cannon_Lv3.png",
            Root + "/Portraits/PT_Robot_Frost_Lv1.png",
            Root + "/Portraits/PT_Robot_Frost_Lv2.png",
            Root + "/Portraits/PT_Robot_Frost_Lv3.png",
            Root + "/Portraits/PT_Robot_Guard_Lv1.png",
            Root + "/Portraits/PT_Tower_Bolt_Lv1.png",
            Root + "/Portraits/PT_Tower_Bolt_Lv2.png",
            Root + "/Portraits/PT_Tower_Bolt_Lv3.png",
            Root + "/Portraits/PT_Tower_Cannon_Lv1.png",
            Root + "/Portraits/PT_Tower_Cannon_Lv2.png",
            Root + "/Portraits/PT_Tower_Cannon_Lv3.png",
            Root + "/Portraits/PT_Tower_Frost_Lv1.png",
            Root + "/Portraits/PT_Tower_Frost_Lv2.png",
            Root + "/Portraits/PT_Tower_Frost_Lv3.png",
            Root + "/Portraits/PT_Monster_Breaker.png",
            Root + "/Portraits/PT_Monster_Boss.png",
            Root + "/Portraits/PT_Monster_Flyer.png",
            Root + "/Portraits/PT_Monster_Normal.png",
            Root + "/Portraits/PT_Monster_Fast.png",
            Root + "/Portraits/PT_Monster_Tank.png",
            Root + "/Portraits/PT_Building_library.png",
            Root + "/Portraits/PT_Building_forge.png",
            Root + "/Portraits/PT_Building_windmill.png",
            Root + "/Portraits/PT_Building_fountain.png",
            Root + "/Portraits/PT_Building_dock_grand.png",
            Root + "/Portraits/PT_Building_statue.png",
            Root + "/Portraits/PT_Building_torch.png",
            Root + "/Portraits/PT_Building_fence_long.png",
            Root + "/Portraits/PT_Building_cart.png",
            Root + "/Portraits/PT_Building_class_flag.png",
            Root + "/Avatars/AV_Robot_Archer.png",
            Root + "/Avatars/AV_Robot_Cannon.png",
            Root + "/Avatars/AV_Robot_Frost.png"
        };

        [Test]
        public void CaptureCatalog_MatchesExpectedPaths()
        {
            CollectionAssert.AreEquivalent(_paths, PortraitCapture.OutputPaths);

            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var offset = -PortraitCapture.CreateCamera(scene).transform.forward;
                var horizontal = new Vector3(offset.x, 0f, offset.z);
                Assert.That(Vector3.SignedAngle(Vector3.forward, horizontal, Vector3.up), Is.EqualTo(30f).Within(0.01f));
                Assert.That(Vector3.Angle(horizontal, offset), Is.EqualTo(10f).Within(0.01f));
                Assert.That(offset.y, Is.Positive);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void PortraitStyles_MatchCatalogExactly()
        {
            var expected = _paths.Where(path => path.Contains("/Portraits/"))
                .Select(path => Path.GetFileNameWithoutExtension(path).ToLowerInvariant().Replace('_', '-'));
            var classes = Regex.Matches(File.ReadAllText(Styles), @"\.(pt-[\w-]+)\b")
                .Cast<Match>().Select(match => match.Groups[1].Value);
            CollectionAssert.AreEquivalent(expected, classes);
        }

        [TestCaseSource(nameof(_paths))]
        public void GeneratedPortrait_IsTransparentSpriteAndHasAStyle(string path)
        {
            Assert.That(File.Exists(path), Is.True, $"Generate portraits via tools/unity/capture-portraits.ps1. Missing {path}");
            Assert.That(File.Exists(path + ".meta"), Is.True, path);
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(image.LoadImage(File.ReadAllBytes(path)), Is.True, path);
                const int last = 255;
                Assert.That(image.width, Is.EqualTo(256), path);
                Assert.That(image.height, Is.EqualTo(256), path);
                foreach (var corner in new[] { (0, 0), (last, 0), (0, last), (last, last) })
                    Assert.That(image.GetPixel(corner.Item1, corner.Item2).a, Is.Zero, $"{path} {corner}");
                if (path.Contains("PT_Building_"))
                    Assert.That(image.GetPixels32().Count(pixel => pixel.a > 128), Is.GreaterThan(256), path);
                else
                    Assert.That(image.GetPixel(128, 128).a, Is.GreaterThan(0f), path);
            }
            finally
            {
                Object.DestroyImmediate(image);
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.That(importer, Is.Not.Null, path);
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite), path);
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single), path);
            Assert.That(importer.mipmapEnabled, Is.False, path);
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Bilinear), path);
            Assert.That(importer.alphaIsTransparency, Is.True, path);
            Assert.That(importer.alphaSource, Is.EqualTo(TextureImporterAlphaSource.FromInput), path);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Compressed), path);
            Assert.That(importer.maxTextureSize, Is.EqualTo(256), path);
            Assert.That(AssetDatabase.LoadAssetAtPath<Sprite>(path), Is.Not.Null, path);

            string cssClass = Path.GetFileNameWithoutExtension(path).ToLowerInvariant().Replace('_', '-');
            Assert.That(File.ReadAllText(Styles),
                Does.Contain($".{cssClass} {{ -unity-background-scale-mode: scale-to-fit; background-image: url(\"project://database/{path}\"); }}"));
        }

        [Test]
        public void CaptureAll_SecondRunPreservesFiles()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("Requires graphics. Run capture-portraits.ps1 with -Verify.");

            string[] files = _paths.Concat(_paths.Select(path => path + ".meta")).Append(Styles).ToArray();
            PortraitCapture.CaptureAll();
            using var sha = SHA256.Create();
            var original = files.Select(path => (Hash: sha.ComputeHash(File.ReadAllBytes(path)),
                Stamp: File.GetLastWriteTimeUtc(path))).ToArray();

            PortraitCapture.CaptureAll();

            for (int i = 0; i < files.Length; i++)
            {
                CollectionAssert.AreEqual(original[i].Hash, sha.ComputeHash(File.ReadAllBytes(files[i])), files[i]);
                Assert.That(File.GetLastWriteTimeUtc(files[i]), Is.EqualTo(original[i].Stamp), files[i]);
            }
        }
    }
}
